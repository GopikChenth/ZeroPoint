"""
Zero_Point - build the first-person arms model from the full character.

Run headless from this folder:
    blender -b Mixamo_RIG_UE.blend --python make_fp_arms.py

What it does:
  1. Keeps only the geometry skinned to the arms (upper arm, forearm, hand, fingers and their twist bones)
     on both meshes, and caps the open shoulder ends.
  2. Removes the bones the arms don't need (legs, neck, head, foot IK). Bone names, positions and the
     root > pelvis > spine > clavicle chain stay identical to the full character, so arm animation made
     on the control rig fits both models.
  3. Adds a non-deforming `camera` bone at eye height: in Unity, line this bone up with the first-person camera.
  4. Writes FP_Arms.blend (here) and Assets/_Project/Art/Character/FP_Arms.fbx, plus two preview renders.

The source file Mixamo_RIG_UE.blend is never saved.
"""
import os
import math
import bpy
import bmesh
from mathutils import Vector

HERE = os.path.dirname(bpy.data.filepath)
OUT_BLEND = os.path.join(HERE, "FP_Arms.blend")
OUT_FBX = os.path.normpath(os.path.join(HERE, "..", "..", "Assets", "_Project", "Art", "Character", "FP_Arms.fbx"))
PREVIEW_FRONT = os.path.join(HERE, "fp_arms_preview_front.png")
PREVIEW_CAMERA = os.path.join(HERE, "fp_arms_preview_camera.png")

EYE_HEIGHT = 1.62        # PlayerMovementSettings.standEyeHeight
KEEP_THRESHOLD = 0.5     # a vertex belongs to the arm when more than half its weight is on arm bones

FINGERS = [f"{f}_{i:02d}" for f in ("thumb", "index", "middle", "ring", "pinky") for i in (1, 2, 3)]
ARM_PARTS = ["upperarm", "upperarm_twist_01", "lowerarm", "lowerarm_twist_01", "hand"] + FINGERS
ARM_BONES = {f"{p}_{s}" for p in ARM_PARTS for s in ("l", "r")}
SUPPORT_BONES = {"root", "pelvis", "spine_01", "spine_02", "spine_03", "clavicle_l", "clavicle_r",
                 "ik_hand_root", "ik_hand_gun", "ik_hand_l", "ik_hand_r"}
KEEP_BONES = ARM_BONES | SUPPORT_BONES

arm = bpy.data.objects["Armature"]
meshes = [o for o in bpy.data.objects if o.type == 'MESH']

# Which way the character faces, from heel to toe (used to place the camera bone and the preview cameras).
foot, ball = arm.data.bones["foot_l"], arm.data.bones["ball_l"]
forward = Vector((ball.head_local.x - foot.head_local.x, ball.head_local.y - foot.head_local.y, 0.0))
forward = Vector((0.0, math.copysign(1.0, forward.y), 0.0))
head_y = arm.data.bones["head"].head_local.y

# ---------------------------------------------------------------- 1. keep the arm geometry
report = []
for ob in meshes:
    me = ob.data
    names = {g.index: g.name for g in ob.vertex_groups}
    keep = []
    for v in me.vertices:
        total = sum(g.weight for g in v.groups)
        on_arm = sum(g.weight for g in v.groups if names[g.group] in ARM_BONES)
        keep.append(total > 0.0 and on_arm / total > KEEP_THRESHOLD)

    bm = bmesh.new()
    bm.from_mesh(me)
    bm.verts.ensure_lookup_table()
    # Drop every face that touches a non-arm vertex, then the vertices left loose.
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if not all(keep[v.index] for v in f.verts)], context='FACES')
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS')
    # Cap the open shoulder ends so nothing is see-through from the camera.
    holes = [e for e in bm.edges if e.is_boundary]
    filled = bmesh.ops.holes_fill(bm, edges=holes, sides=0)["faces"] if holes else []
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(me)
    bm.free()
    me.update()
    report.append((ob.name, len(me.vertices), len(me.polygons), len(holes), len(filled)))

# ---------------------------------------------------------------- 2. trim the skeleton
bpy.context.view_layer.objects.active = arm
bpy.ops.object.mode_set(mode='EDIT')
eb = arm.data.edit_bones
for b in [b for b in eb if b.name not in KEEP_BONES]:
    eb.remove(b)

# ---------------------------------------------------------------- 3. camera bone
cam_bone = eb.new("camera")
cam_bone.head = Vector((0.0, head_y, EYE_HEIGHT)) + forward * 0.08
cam_bone.tail = cam_bone.head + forward * 0.10          # points where the player looks
cam_bone.roll = 0.0
cam_bone.parent = eb["root"]
cam_bone.use_deform = False
cam_pos = cam_bone.head.copy()
bpy.ops.object.mode_set(mode='OBJECT')

# Vertex groups of removed bones go; the remaining weights are re-normalised to 1.
for ob in meshes:
    for g in [g for g in ob.vertex_groups if g.name not in KEEP_BONES]:
        ob.vertex_groups.remove(g)
    for v in ob.data.vertices:
        total = sum(g.weight for g in v.groups)
        if total > 0.0:
            for g in v.groups:
                g.weight /= total

rename = {"Alpha_Surface": "FP_Arms_Surface", "Alpha_Joints": "FP_Arms_Joints"}
for ob in meshes:
    ob.name = rename.get(ob.name, "FP_" + ob.name)
    ob.data.name = ob.name

# ---------------------------------------------------------------- checks
ok = True
for ob in meshes:
    me = ob.data
    unweighted = sum(1 for v in me.vertices if not v.groups)
    worst = max((abs(sum(g.weight for g in v.groups) - 1.0) for v in me.vertices if v.groups), default=0.0)
    most = max((len(v.groups) for v in me.vertices), default=0)
    open_edges = 0
    bm = bmesh.new(); bm.from_mesh(me)
    open_edges = sum(1 for e in bm.edges if e.is_boundary)
    bm.free()
    xs = [v.co.x for v in me.vertices]; zs = [v.co.z for v in me.vertices]
    print(f"CHECK {ob.name}: verts {len(me.vertices)} polys {len(me.polygons)} unweighted {unweighted} "
          f"weight error {worst:.6f} max influences {most} open edges {open_edges} "
          f"x {min(xs):.3f}..{max(xs):.3f} z {min(zs):.3f}..{max(zs):.3f}")
    ok &= unweighted == 0 and worst < 1e-4 and len(me.vertices) > 0
for name, v, p, holes, filled in report:
    print(f"CUT {name}: {v} verts, {p} polys, {holes} open edges capped with {filled} faces")
print("BONES", len(arm.data.bones), sorted(b.name for b in arm.data.bones if b.name not in ARM_BONES))
print("CAMERA_BONE", tuple(round(c, 3) for c in cam_pos), "forward", tuple(forward))

# Pose test: bend the left elbow 60 degrees and make sure the hand geometry follows the bone.
def hand_centre():
    dg = bpy.context.evaluated_depsgraph_get()
    pts = []
    for ob in meshes:
        ev = ob.evaluated_get(dg)
        gi = ob.vertex_groups["hand_l"].index if "hand_l" in ob.vertex_groups else -1
        m = ev.to_mesh()
        pts += [ob.matrix_world @ v.co for v in m.vertices if any(g.group == gi and g.weight > 0.9 for g in v.groups)]
        ev.to_mesh_clear()
    return sum(pts, Vector()) / max(1, len(pts)), len(pts)

before, n = hand_centre()
pb = arm.pose.bones["lowerarm_l"]
pb.rotation_mode = 'XYZ'
pb.rotation_euler = (0.0, 0.0, math.radians(60))
bpy.context.view_layer.update()
after, _ = hand_centre()
pb.rotation_euler = (0.0, 0.0, 0.0)
bpy.context.view_layer.update()
moved = (after - before).length
print(f"POSE_TEST hand verts {n}, hand moved {moved:.3f} m when the elbow bent 60 degrees")
ok &= moved > 0.15

# ---------------------------------------------------------------- 4. save, export, preview
bpy.ops.wm.save_as_mainfile(filepath=OUT_BLEND)
bpy.ops.export_scene.fbx(
    filepath=OUT_FBX,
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
print("WROTE", OUT_BLEND)
print("WROTE", OUT_FBX)


def render(path, location, look_at, lens):
    scene = bpy.context.scene
    cam_data = bpy.data.cameras.new("PreviewCam")
    cam_data.lens = lens
    cam_data.clip_start = 0.01
    cam = bpy.data.objects.new("PreviewCam", cam_data)
    scene.collection.objects.link(cam)
    cam.location = location
    cam.rotation_euler = (Vector(look_at) - Vector(location)).to_track_quat('-Z', 'Y').to_euler()
    scene.camera = cam
    scene.render.engine = 'BLENDER_WORKBENCH'
    scene.display.shading.show_shadows = False      # workbench shadows crash in background mode on this PC
    scene.display.shading.light = 'STUDIO'
    scene.display.shading.color_type = 'MATERIAL'
    scene.render.resolution_x, scene.render.resolution_y = 1280, 720
    scene.render.filepath = path
    bpy.ops.render.render(write_still=True)
    bpy.data.objects.remove(cam)


try:
    render(PREVIEW_FRONT, Vector((0.0, 0.0, 1.45)) + forward * 2.4, (0.0, 0.0, 1.42), 35)
    # From the camera bone, with the arms brought forward the way a first-person pose would hold them.
    def aim(bone_name, direction):
        """Point a pose bone along a direction given in armature space."""
        pb = arm.pose.bones[bone_name]
        m = Vector(direction).normalized().to_track_quat('Y', 'Z').to_matrix().to_4x4()
        m.translation = pb.matrix.translation
        pb.matrix = m
        bpy.context.view_layer.update()
        # Keyed so the pose survives the render (an unkeyed pose can be dropped when the render re-evaluates the scene).
        pb.keyframe_insert("rotation_euler" if pb.rotation_mode != 'QUATERNION' else "rotation_quaternion", frame=1)
        pb.keyframe_insert("location", frame=1)

    down = Vector((0.0, 0.0, -1.0))
    for side, out in (("l", Vector((1.0, 0.0, 0.0))), ("r", Vector((-1.0, 0.0, 0.0)))):
        aim(f"upperarm_{side}", down * 0.55 + forward * 0.85 + out * 0.10)
        aim(f"lowerarm_{side}", forward * 1.0 - out * 0.30 - down * 0.25)
        aim(f"hand_{side}", forward * 1.0 - out * 0.30 - down * 0.25)
    render(PREVIEW_CAMERA, cam_pos, cam_pos + forward * 1.0 + Vector((0.0, 0.0, -0.45)), 16)
    print("WROTE", PREVIEW_FRONT)
    print("WROTE", PREVIEW_CAMERA)
except Exception as e:      # previews are a convenience; the model is already written
    print("PREVIEW_FAILED", e)

print("RESULT", "OK" if ok else "FAILED")
