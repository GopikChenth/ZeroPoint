"""
Convert a Mixamo character to a UE4-Mannequin-style skeleton for Unity:
  - metres, Z-up, armature scale 1
  - UE4 bone names (pelvis, spine_01..03, clavicle_l, upperarm_l, ...)
  - root bone at the origin
  - twist bones (upperarm/lowerarm/thigh/calf _twist_01) with split skin weights
  - non-deforming IK bones (ik_foot_*, ik_hand_root, ik_hand_gun, ik_hand_l/r)
  - removes Mixamo leaf "_End"/"4" bones
Usage: python convert_to_ue.py -- <in.fbx> <out.fbx>
"""
import sys
import bpy
from mathutils import Vector

src, dst = sys.argv[-2], sys.argv[-1]

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=src)

arm = next(o for o in bpy.data.objects if o.type == 'ARMATURE')
meshes = [o for o in bpy.data.objects if o.type == 'MESH']

# ---------------------------------------------------------------- 1. bake transforms (cm/Y-up -> m/Z-up, scale 1)
for m in meshes:
    mw = m.matrix_world.copy()
    m.parent = None
    m.matrix_world = mw
bpy.ops.object.select_all(action='DESELECT')
for o in [arm] + meshes:
    o.select_set(True)
bpy.context.view_layer.objects.active = arm
bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
for m in meshes:
    m.parent = arm
    m.matrix_parent_inverse.identity()
arm.name = "Armature"
arm.data.name = "Armature"

# ---------------------------------------------------------------- 2. rename to UE4 names
def side_names(mx, ue):
    return {f"mixamorig:Left{mx}": f"{ue}_l", f"mixamorig:Right{mx}": f"{ue}_r"}

rename = {
    "mixamorig:Hips": "pelvis",
    "mixamorig:Spine": "spine_01",
    "mixamorig:Spine1": "spine_02",
    "mixamorig:Spine2": "spine_03",
    "mixamorig:Neck": "neck_01",
    "mixamorig:Head": "head",
}
rename.update(side_names("Shoulder", "clavicle"))
rename.update(side_names("Arm", "upperarm"))
rename.update(side_names("ForeArm", "lowerarm"))
rename.update(side_names("Hand", "hand"))
rename.update(side_names("UpLeg", "thigh"))
rename.update(side_names("Leg", "calf"))
rename.update(side_names("Foot", "foot"))
rename.update(side_names("ToeBase", "ball"))
for mx, ue in [("Thumb", "thumb"), ("Index", "index"), ("Middle", "middle"), ("Ring", "ring"), ("Pinky", "pinky")]:
    for i in (1, 2, 3):
        rename.update(side_names(f"Hand{mx}{i}", f"{ue}_0{i}"))

leaf_bones = [b.name for b in arm.data.bones
              if b.name.endswith("_End") or (b.name[-1] == "4" and "Hand" in b.name)]

def merge_group_into_parent(mesh, child, parent):
    cg = mesh.vertex_groups.get(child)
    if not cg:
        return
    pg = mesh.vertex_groups.get(parent) or mesh.vertex_groups.new(name=parent)
    for v in mesh.data.vertices:
        for g in v.groups:
            if g.group == cg.index and g.weight > 0:
                pg.add([v.index], g.weight, 'ADD')
    mesh.vertex_groups.remove(cg)

bpy.ops.object.select_all(action='DESELECT')
arm.select_set(True)
bpy.context.view_layer.objects.active = arm
bpy.ops.object.mode_set(mode='EDIT')
eb = arm.data.edit_bones
leaf_parents = {n: eb[n].parent.name for n in leaf_bones}
for n in leaf_bones:
    eb.remove(eb[n])
bpy.ops.object.mode_set(mode='OBJECT')
for m in meshes:
    for n, p in leaf_parents.items():
        merge_group_into_parent(m, n, p)

for old, new in rename.items():
    b = arm.data.bones.get(old)
    if b:
        b.name = new
    for m in meshes:
        g = m.vertex_groups.get(old)
        if g:
            g.name = new

leftover = [b.name for b in arm.data.bones if b.name.startswith("mixamorig:")]
assert not leftover, f"Unrenamed bones: {leftover}"

# ---------------------------------------------------------------- 3. root, twist and IK bones
TWIST = {
    # name: (parent, start t, end t, which end of the parent the twist weights favour)
    "upperarm_twist_01": ("upperarm", 0.15, 0.55, "head"),
    "lowerarm_twist_01": ("lowerarm", 0.45, 1.00, "tail"),
    "thigh_twist_01":    ("thigh",    0.15, 0.55, "head"),
    "calf_twist_01":     ("calf",     0.45, 1.00, "tail"),
}

bpy.ops.object.mode_set(mode='EDIT')
eb = arm.data.edit_bones

root = eb.new("root")
root.head = Vector((0, 0, 0))
root.tail = Vector((0, 0.25, 0))
root.roll = 0
eb["pelvis"].parent = root
eb["pelvis"].use_connect = False

segment_info = {}
for side in ("l", "r"):
    for tw, (par, t0, t1, favour) in TWIST.items():
        p = eb[f"{par}_{side}"]
        b = eb.new(f"{tw}_{side}")
        vec = p.tail - p.head
        b.head = p.head + vec * t0
        b.tail = p.head + vec * t1
        b.align_roll(p.z_axis)          # same twist axis/roll as the parent
        b.parent = p
        b.use_connect = False
        b.use_deform = True
        segment_info[b.name] = (p.name, arm.matrix_world @ p.head, arm.matrix_world @ p.tail, favour)

def ik_bone(name, head, parent, length=0.15):
    b = eb.new(name)
    b.head = head
    b.tail = head + Vector((0, 0, length))
    b.parent = parent
    b.use_deform = False
    return b

ik_foot_root = ik_bone("ik_foot_root", Vector((0, 0, 0)), root, 0.2)
ik_bone("ik_foot_l", eb["foot_l"].head.copy(), ik_foot_root)
ik_bone("ik_foot_r", eb["foot_r"].head.copy(), ik_foot_root)
ik_hand_root = ik_bone("ik_hand_root", Vector((0, 0, 0)), root, 0.2)
ik_gun = ik_bone("ik_hand_gun", eb["hand_r"].head.copy(), ik_hand_root)
ik_bone("ik_hand_r", eb["hand_r"].head.copy(), ik_gun)
ik_bone("ik_hand_l", eb["hand_l"].head.copy(), ik_gun)

bpy.ops.object.mode_set(mode='OBJECT')

# ---------------------------------------------------------------- 4. split skin weights onto twist bones
def smoothstep(a, b, x):
    t = max(0.0, min(1.0, (x - a) / (b - a)))
    return t * t * (3 - 2 * t)

def twist_fraction(t, favour):
    # how much of the parent's weight moves to the twist bone
    if favour == "tail":   # forearm/calf: near the wrist/ankle
        return smoothstep(0.25, 0.85, t)
    return 1.0 - smoothstep(0.15, 0.75, t)  # upperarm/thigh: near the shoulder/hip

def param_along(co, head, tail):
    d = tail - head
    return (co - head).dot(d) / d.length_squared

def islands(mesh):
    parent = list(range(len(mesh.data.vertices)))
    def find(i):
        while parent[i] != i:
            parent[i] = parent[parent[i]]
            i = parent[i]
        return i
    for e in mesh.data.edges:
        a, b = find(e.vertices[0]), find(e.vertices[1])
        if a != b:
            parent[a] = b
    groups = {}
    for i in range(len(parent)):
        groups.setdefault(find(i), []).append(i)
    return list(groups.values())

def is_rigid(mesh):
    return all(sum(1 for g in v.groups if g.weight > 1e-4) <= 1 for v in mesh.data.vertices)

for m in meshes:
    rigid = is_rigid(m)
    isl = islands(m) if rigid else None
    for tw_name, (par_name, head, tail, favour) in segment_info.items():
        pg = m.vertex_groups.get(par_name)
        if not pg:
            continue
        tg = m.vertex_groups.get(tw_name) or m.vertex_groups.new(name=tw_name)
        if rigid:
            # Rigid robot joint pieces: move a whole piece if its centre sits in the twist zone.
            for piece in isl:
                ws = [next((g.weight for g in m.data.vertices[i].groups if g.group == pg.index), 0.0) for i in piece]
                if max(ws) < 0.5:
                    continue
                centre = m.matrix_world @ (sum((m.data.vertices[i].co for i in piece), Vector()) / len(piece))
                if twist_fraction(param_along(centre, head, tail), favour) > 0.5:
                    for i, w in zip(piece, ws):
                        if w > 0:
                            pg.remove([i])
                            tg.add([i], w, 'REPLACE')
        else:
            for v in m.data.vertices:
                w = next((g.weight for g in v.groups if g.group == pg.index), 0.0)
                if w <= 0:
                    continue
                f = twist_fraction(param_along(m.matrix_world @ v.co, head, tail), favour)
                if f <= 0:
                    continue
                pg.add([v.index], w * (1 - f), 'REPLACE')
                tg.add([v.index], w * f, 'REPLACE')

    # Unity uses up to 4 bones per vertex: clean, limit and normalise.
    bpy.ops.object.select_all(action='DESELECT')
    m.select_set(True)
    bpy.context.view_layer.objects.active = m
    bpy.ops.object.vertex_group_clean(group_select_mode='ALL', limit=0.001)
    bpy.ops.object.vertex_group_limit_total(group_select_mode='ALL', limit=4)
    bpy.ops.object.vertex_group_normalize_all(group_select_mode='ALL', lock_active=False)

# ---------------------------------------------------------------- 5. export for Unity
bpy.ops.object.select_all(action='DESELECT')
bpy.ops.export_scene.fbx(
    filepath=dst,
    use_selection=False,
    object_types={'ARMATURE', 'MESH'},
    apply_unit_scale=True,
    apply_scale_options='FBX_SCALE_ALL',
    axis_forward='-Z',
    axis_up='Y',
    use_mesh_modifiers=False,
    mesh_smooth_type='FACE',
    add_leaf_bones=False,
    primary_bone_axis='Y',
    secondary_bone_axis='X',
    use_armature_deform_only=False,
    armature_nodetype='NULL',
    bake_anim=False,
    path_mode='AUTO',
)
blend = dst.rsplit(".", 1)[0] + ".blend"
bpy.ops.wm.save_as_mainfile(filepath=blend)
print("WROTE", dst, blend)
