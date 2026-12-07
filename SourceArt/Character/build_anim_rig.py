"""
Adds an animator control rig on top of the UE-style game skeleton (same armature, CTRL_ bones).
  - IK/FK arms and legs (sliders on the armature: ik_arm_l/r, ik_leg_l/r)
  - CTRL_COG (whole body) -> CTRL_pelvis (hips) -> drives pelvis
  - CTRL_weapon drives ik_hand_gun; hands can follow the weapon (slider hands_follow_weapon_l/r)
  - ik_hand_* / ik_foot_* game bones follow the hands/feet automatically
  - custom shapes, colours, bone collections
Usage: python build_anim_rig.py -- <in.blend> <out.blend>
"""
import sys, math
import bpy, bmesh
from mathutils import Vector, Matrix

src, dst = sys.argv[-2], sys.argv[-1]
bpy.ops.wm.open_mainfile(filepath=src)
arm = bpy.data.objects["Armature"]
data = arm.data
bpy.context.view_layer.objects.active = arm
for o in bpy.context.view_layer.objects:
    o.select_set(o == arm)

# ---------------------------------------------------------------- widgets (control shapes)
wgt_coll = bpy.data.collections.new("WGT_ControlShapes")
bpy.context.scene.collection.children.link(wgt_coll)

def make_widget(name, kind):
    me = bpy.data.meshes.new(name)
    bm = bmesh.new()
    if kind == "circle":
        bmesh.ops.create_circle(bm, cap_ends=False, radius=1.0, segments=32)
        bmesh.ops.rotate(bm, verts=bm.verts, cent=(0, 0, 0), matrix=Matrix.Rotation(math.radians(90), 3, 'X'))  # ring around bone Y
    elif kind == "cube":
        bmesh.ops.create_cube(bm, size=1.0)
        # wireframe only: drop faces
        bmesh.ops.delete(bm, geom=list(bm.faces), context='FACES_ONLY')
    elif kind == "diamond":
        bmesh.ops.create_uvsphere(bm, u_segments=4, v_segments=2, radius=1.0)
        bmesh.ops.delete(bm, geom=list(bm.faces), context='FACES_ONLY')
    elif kind == "square":
        bmesh.ops.create_grid(bm, x_segments=1, y_segments=1, size=1.0)
        bmesh.ops.delete(bm, geom=list(bm.faces), context='FACES_ONLY')
    bm.to_mesh(me)
    bm.free()
    ob = bpy.data.objects.new(name, me)
    wgt_coll.objects.link(ob)
    return ob

W_CIRCLE = make_widget("WGT_circle", "circle")
W_CUBE = make_widget("WGT_cube", "cube")
W_DIAMOND = make_widget("WGT_diamond", "diamond")
W_SQUARE = make_widget("WGT_square", "square")
wgt_coll.hide_viewport = True
wgt_coll.hide_render = True

# ---------------------------------------------------------------- control bones
bpy.ops.object.mode_set(mode='EDIT')
eb = data.edit_bones

def dup_bone(src_name, new_name, parent):
    s = eb[src_name]
    b = eb.new(new_name)
    b.head, b.tail, b.roll = s.head.copy(), s.tail.copy(), s.roll
    b.parent = eb[parent] if parent else None
    b.use_deform = False
    return b

def new_bone(name, head, tail, parent, roll=0.0):
    b = eb.new(name)
    b.head, b.tail, b.roll = Vector(head), Vector(tail), roll
    b.parent = eb[parent] if parent else None
    b.use_deform = False
    return b

pel = eb["pelvis"]
new_bone("CTRL_COG", pel.head, pel.head + Vector((0, 0.25, 0)), "root")
dup_bone("pelvis", "CTRL_pelvis", "CTRL_COG")
dup_bone("ik_hand_gun", "CTRL_weapon", "root")

for s in ("l", "r"):
    dup_bone(f"hand_{s}", f"CTRL_arm_ik_{s}", "root")
    elbow = eb[f"lowerarm_{s}"].head.copy()
    new_bone(f"CTRL_arm_pole_{s}", elbow + Vector((0, 0.45, 0)), elbow + Vector((0, 0.55, 0)), "root")
    dup_bone(f"foot_{s}", f"CTRL_leg_ik_{s}", "root")
    knee = eb[f"calf_{s}"].head.copy()
    new_bone(f"CTRL_leg_pole_{s}", knee + Vector((0, -0.5, 0)), knee + Vector((0, -0.6, 0)), "root")

bpy.ops.object.mode_set(mode='POSE')
pb = arm.pose.bones

# ---------------------------------------------------------------- sliders on the armature object
def add_slider(name, default, desc):
    arm[name] = default
    ui = arm.id_properties_ui(name)
    ui.update(min=0.0, max=1.0, soft_min=0.0, soft_max=1.0, default=default, description=desc)

for s, side in (("l", "left"), ("r", "right")):
    add_slider(f"ik_arm_{s}", 1.0, f"1 = {side} arm follows its IK hand control, 0 = rotate arm bones (FK)")
    add_slider(f"ik_leg_{s}", 1.0, f"1 = {side} leg follows its IK foot control, 0 = rotate leg bones (FK)")
    add_slider(f"hands_follow_weapon_{s}", 0.0, f"1 = {side} hand IK control is carried by CTRL_weapon")

def drive(con, prop):
    fc = con.driver_add("influence")
    d = fc.driver
    d.type = 'AVERAGE'
    v = d.variables.new()
    v.name = "v"
    v.type = 'SINGLE_PROP'
    v.targets[0].id_type = 'OBJECT'
    v.targets[0].id = arm
    v.targets[0].data_path = f'["{prop}"]'
    for m in list(fc.modifiers):
        fc.modifiers.remove(m)

def copy_transforms(owner, target):
    c = pb[owner].constraints.new('COPY_TRANSFORMS')
    c.target, c.subtarget = arm, target
    return c

def child_of(owner, target):
    c = pb[owner].constraints.new('CHILD_OF')
    c.target, c.subtarget = arm, target
    bpy.context.view_layer.update()
    # keep the current rest offset
    c.inverse_matrix = (arm.matrix_world @ pb[target].matrix).inverted()
    return c

# body
copy_transforms("pelvis", "CTRL_pelvis")
copy_transforms("ik_hand_gun", "CTRL_weapon")

# limbs
def setup_ik(chain_end, target, pole, end_bone, end_ctrl, prop):
    ik = pb[chain_end].constraints.new('IK')
    ik.target, ik.subtarget = arm, target
    ik.pole_target, ik.pole_subtarget = arm, pole
    ik.chain_count = 2
    ik.use_stretch = False
    drive(ik, prop)
    rot = pb[end_bone].constraints.new('COPY_ROTATION')
    rot.target, rot.subtarget = arm, end_ctrl
    drive(rot, prop)
    return ik

iks = []
for s in ("l", "r"):
    iks.append((setup_ik(f"lowerarm_{s}", f"CTRL_arm_ik_{s}", f"CTRL_arm_pole_{s}", f"hand_{s}", f"CTRL_arm_ik_{s}", f"ik_arm_{s}"),
                [f"upperarm_{s}", f"lowerarm_{s}"]))
    iks.append((setup_ik(f"calf_{s}", f"CTRL_leg_ik_{s}", f"CTRL_leg_pole_{s}", f"foot_{s}", f"CTRL_leg_ik_{s}", f"ik_leg_{s}"),
                [f"thigh_{s}", f"calf_{s}"]))
    hold = child_of(f"CTRL_arm_ik_{s}", "CTRL_weapon")
    drive(hold, f"hands_follow_weapon_{s}")

# game IK bones follow the real hands/feet (Unreal convention)
for s in ("l", "r"):
    child_of(f"ik_hand_{s}", f"hand_{s}")
    child_of(f"ik_foot_{s}", f"foot_{s}")

# ---------------------------------------------------------------- pole angles that keep the rest pose exact
def chain_error(bones):
    bpy.context.view_layer.update()
    err = 0.0
    for n in bones:
        p = pb[n]
        rest = data.bones[n]
        err += (p.tail - rest.tail_local).length + (p.head - rest.head_local).length
        # include twist: angle between posed and rest orientation (radians, weighted like 10 cm)
        q1 = p.matrix.to_quaternion()
        q2 = rest.matrix_local.to_quaternion()
        err += q1.rotation_difference(q2).angle * 0.1
    return err

for ik, bones in iks:
    best = (1e9, 0.0)
    for deg in range(-180, 180, 2):
        ik.pole_angle = math.radians(deg)
        e = chain_error(bones)
        if e < best[0]:
            best = (e, deg)
    centre = best[1]
    for d10 in range(-20, 21):
        deg = centre + d10 * 0.1
        ik.pole_angle = math.radians(deg)
        e = chain_error(bones)
        if e < best[0]:
            best = (e, deg)
    ik.pole_angle = math.radians(best[1])
    print(f"pole {ik.subtarget} angle {best[1]:.1f} deg, rest error score {best[0]*1000:.4f}")

# ---------------------------------------------------------------- collections, shapes, colours
cols = {}
for name, visible in (("Body", True), ("IK Controls", True), ("FK Controls", True), ("Fingers", True), ("Weapon", True), ("Game Bones (export)", False)):
    c = data.collections.new(name)
    c.is_visible = visible
    cols[name] = c

def style(bone, coll, shape=None, scale=(1, 1, 1), palette=None, use_bone_size=False, rot=(0, 0, 0)):
    b = data.bones[bone]
    p = pb[bone]
    for c in list(b.collections):
        c.unassign(b)
    cols[coll].assign(b)
    if shape:
        p.custom_shape = shape
        p.custom_shape_scale_xyz = scale
        p.custom_shape_rotation_euler = rot
        p.use_custom_shape_bone_size = use_bone_size
    if palette:
        b.color.palette = palette
        p.color.palette = palette

LEFT, RIGHT, MID, WEAPON = 'THEME04', 'THEME01', 'THEME09', 'THEME03'  # blue, red, yellow, green

# everything starts in Game Bones (hidden); then visible controls are moved out
for b in data.bones:
    cols["Game Bones (export)"].assign(b)

style("root", "Body", W_SQUARE, (0.6, 0.6, 0.6), MID)
style("CTRL_COG", "Body", W_CIRCLE, (0.35, 0.35, 0.35), MID, rot=(math.radians(90), 0, 0))
style("CTRL_pelvis", "Body", W_CIRCLE, (0.22, 0.22, 0.22), MID)
style("CTRL_weapon", "Weapon", W_DIAMOND, (0.08, 0.08, 0.08), WEAPON)
for n in ("spine_01", "spine_02", "spine_03", "neck_01", "head"):
    style(n, "FK Controls", W_CIRCLE, (1.2, 1.2, 1.2), MID, use_bone_size=True)
for s, pal in (("l", LEFT), ("r", RIGHT)):
    style(f"CTRL_arm_ik_{s}", "IK Controls", W_CUBE, (0.09, 0.09, 0.09), pal)
    style(f"CTRL_arm_pole_{s}", "IK Controls", W_DIAMOND, (0.04, 0.04, 0.04), pal)
    style(f"CTRL_leg_ik_{s}", "IK Controls", W_CUBE, (0.1, 0.1, 0.1), pal)
    style(f"CTRL_leg_pole_{s}", "IK Controls", W_DIAMOND, (0.05, 0.05, 0.05), pal)
    for n in (f"clavicle_{s}", f"upperarm_{s}", f"lowerarm_{s}", f"hand_{s}", f"thigh_{s}", f"calf_{s}", f"foot_{s}", f"ball_{s}"):
        style(n, "FK Controls", W_CIRCLE, (0.6, 0.6, 0.6), pal, use_bone_size=True)
    for f in ("thumb", "index", "middle", "ring", "pinky"):
        for i in (1, 2, 3):
            style(f"{f}_0{i}_{s}", "Fingers", W_CIRCLE, (0.5, 0.5, 0.5), pal, use_bone_size=True)

data.display_type = 'STICK'
arm.show_in_front = True
data.show_names = False

# lock the controls that shouldn't be scaled
for p in arm.pose.bones:
    if p.name.startswith("CTRL_"):
        p.lock_scale = (True, True, True)
for s in ("l", "r"):
    for n in (f"CTRL_arm_pole_{s}", f"CTRL_leg_pole_{s}"):
        pb[n].lock_rotation = (True, True, True)
        pb[n].lock_rotation_w = True

bpy.ops.object.mode_set(mode='OBJECT')

# ---------------------------------------------------------------- export script stored in the file
exporter = open(sys.argv[-3]).read() if len(sys.argv) > 4 and sys.argv[-3].endswith(".py") else None
if exporter:
    t = bpy.data.texts.new("export_to_unity.py")
    t.write(exporter)

# a starter action so the timeline is ready
arm.animation_data_create()
act = bpy.data.actions.new("NewAnimation")
act.use_fake_user = True
arm.animation_data.action = act
bpy.context.scene.frame_start = 1
bpy.context.scene.frame_end = 30
bpy.context.scene.render.fps = 30

bpy.ops.wm.save_as_mainfile(filepath=dst)
print("WROTE", dst)
