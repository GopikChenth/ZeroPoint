"""
Zero_Point - first-person arm animations.

Run headless from this folder, after make_fp_arms.py:
    blender -b FP_Arms.blend --python make_fp_arms_anims.py

Builds the actions listed in CLIPS on the arms skeleton, saves FP_Arms.blend and re-exports
Assets/_Project/Art/Character/FP_Arms.fbx with the animation baked in (model and clips in one file, so the
Generic clips always match the model's bone paths in Unity).

Poses are written as numbers, relative to the camera bone:
    hand   = where the wrist sits: (right of the camera, forward, up) in metres, for the LEFT arm (x is mirrored)
    aim    = which way the hand points
    palm   = which way the palm faces
    elbow  = which way the elbow is pushed out
    curl   = finger curl in degrees per joint
Directions use (out to the side, forward, up); "out" is away from the body's centre line, so one table
serves both arms.
"""
import os
import math
import bpy
from mathutils import Vector, Matrix

HERE = os.path.dirname(bpy.data.filepath)
OUT_FBX = os.path.normpath(os.path.join(HERE, "..", "..", "Assets", "_Project", "Art", "Character", "FP_Arms.fbx"))
PREVIEW = os.path.join(HERE, "fp_arms_preview_idle.png")
FPS = 30
VIEWMODEL_FOV = 60.0      # vertical, the same as the Viewmodel Camera in Unity

arm = bpy.data.objects["Armature"]
meshes = [o for o in bpy.data.objects if o.type == 'MESH']
bones = arm.data.bones
CAM = bones["camera"].head_local.copy()
FWD = (bones["camera"].tail_local - bones["camera"].head_local).normalized()
UP = Vector((0.0, 0.0, 1.0))
FINGERS = ("thumb", "index", "middle", "ring", "pinky")


def idle(t):
    """Relaxed empty hands low in the corners of the view. t runs 0..1 over the loop."""
    breath = math.sin(2.0 * math.pi * t)
    drift = math.sin(2.0 * math.pi * t + 1.1)
    return {
        "hand": (0.205 + 0.0015 * drift, 0.36, -0.25 + 0.004 * breath),
        "aim": (-0.30, 1.0, 0.38 + 0.02 * breath),
        "palm": (-1.0, 0.10, -0.45),
        "elbow": (0.75, -0.2, -1.0),
        "curl": (26.0, 32.0, 24.0),
        "thumb_curl": (8.0, 12.0, 10.0),
    }


# name -> (pose function, first frame, last frame). The last frame repeats the first, so the clip loops.
CLIPS = {
    "FP_Idle": (idle, 1, 61),
}

# ---------------------------------------------------------------- posing helpers

def vec(side_sign, v):
    """(out, forward, up) -> armature space. Left arm: out = +X; right arm: out = -X."""
    return Vector((v[0] * side_sign, 0.0, 0.0)) + FWD * v[1] + UP * v[2]


def frame_of(direction, secondary):
    """Orthonormal frame with its first axis along `direction` and its second as close to `secondary` as possible."""
    d = Vector(direction).normalized()
    s = Vector(secondary) - d * Vector(secondary).dot(d)
    if s.length < 1e-6:
        s = d.orthogonal()
    s.normalize()
    return Matrix((d, s, d.cross(s))).transposed()


REST = {}
for b in bones:
    rot = b.matrix_local.to_3x3()
    # The bone's own direction and its "underside" (the side that faces the floor in the T-pose: palm, inner arm).
    REST[b.name] = (rot, frame_of(rot.col[1], -UP))


def orient(name, direction, underside):
    """Point a bone along `direction` with its T-pose underside facing `underside` (both in armature space)."""
    pb = arm.pose.bones[name]
    rest_rot, rest_frame = REST[name]
    delta = frame_of(direction, underside) @ rest_frame.transposed()
    m = (delta @ rest_rot).to_4x4()
    m.translation = pb.matrix.translation
    pb.matrix = m
    bpy.context.view_layer.update()
    return delta


def pose_arm(side, p):
    sign = 1.0 if side == "l" else -1.0
    shoulder = arm.pose.bones[f"upperarm_{side}"].matrix.translation.copy()
    upper_len = (bones[f"lowerarm_{side}"].head_local - bones[f"upperarm_{side}"].head_local).length
    fore_len = (bones[f"hand_{side}"].head_local - bones[f"lowerarm_{side}"].head_local).length

    wrist = CAM + vec(sign, p["hand"])
    reach = wrist - shoulder
    dist = min(reach.length, (upper_len + fore_len) * 0.999)
    axis = reach.normalized()
    wrist = shoulder + axis * dist
    # Two-bone IK: the elbow sits on the circle where both bones reach, pushed toward the pole.
    along = (upper_len ** 2 - fore_len ** 2 + dist ** 2) / (2.0 * dist)
    height = math.sqrt(max(upper_len ** 2 - along ** 2, 0.0))
    pole = vec(sign, p["elbow"])
    pole = (pole - axis * pole.dot(axis)).normalized()
    elbow = shoulder + axis * along + pole * height

    aim = vec(sign, p["aim"]).normalized()
    palm = vec(sign, p["palm"])
    palm = (palm - aim * palm.dot(aim)).normalized()

    orient(f"upperarm_{side}", elbow - shoulder, pole)
    # The forearm carries part of the wrist's twist, like a real one.
    orient(f"lowerarm_{side}", wrist - elbow, palm + pole * 0.6)
    hand_delta = orient(f"hand_{side}", aim, palm)

    for finger in FINGERS:
        curls = p["thumb_curl"] if finger == "thumb" else p["curl"]
        total = 0.0
        for joint, curl in zip((1, 2, 3), curls):
            name = f"{finger}_{joint:02d}_{side}"
            rest_dir = hand_delta @ REST[name][0].col[1]          # where the finger points with a flat hand
            flat_under = hand_delta @ REST[name][1].col[1]
            total += math.radians(curl)
            direction = rest_dir * math.cos(total) + flat_under * math.sin(total)
            under = flat_under * math.cos(total) - rest_dir * math.sin(total)
            orient(name, direction, under)


POSED = [f"{part}_{s}" for s in ("l", "r") for part in
         ["upperarm", "lowerarm", "hand"] + [f"{f}_{j:02d}" for f in FINGERS for j in (1, 2, 3)]]


def build(name, pose_fn, first, last):
    old = bpy.data.actions.get(name)
    if old:
        bpy.data.actions.remove(old)
    if not arm.animation_data:
        arm.animation_data_create()
    action = bpy.data.actions.new(name)
    action.use_fake_user = True
    arm.animation_data.action = action

    previous = {}
    for f in range(first, last + 1):
        t = (f - first) / float(last - first)
        p = pose_fn(t)
        for side in ("l", "r"):
            pose_arm(side, p)
        for bone_name in POSED:
            pb = arm.pose.bones[bone_name]
            q = pb.rotation_quaternion.copy()
            if bone_name in previous and previous[bone_name].dot(q) < 0.0:   # keep neighbouring keys on the same side
                q.negate()
                pb.rotation_quaternion = q
            previous[bone_name] = q
            pb.keyframe_insert("rotation_quaternion", frame=f, group=bone_name)
    print(f"BUILT {name} frames {first}-{last}")
    return action


def render_preview(path, frame):
    scene = bpy.context.scene
    scene.frame_set(frame)
    cam_data = bpy.data.cameras.new("PreviewCam")
    cam_data.sensor_fit = 'VERTICAL'
    cam_data.sensor_height = 24.0
    cam_data.lens = 12.0 / math.tan(math.radians(VIEWMODEL_FOV) / 2.0)
    cam_data.clip_start = 0.01
    cam = bpy.data.objects.new("PreviewCam", cam_data)
    scene.collection.objects.link(cam)
    cam.location = CAM
    cam.rotation_euler = FWD.to_track_quat('-Z', 'Y').to_euler()
    scene.camera = cam
    scene.render.engine = 'BLENDER_WORKBENCH'
    scene.display.shading.show_shadows = False      # workbench shadows crash in background mode on this PC
    scene.display.shading.light = 'STUDIO'
    scene.display.shading.color_type = 'MATERIAL'
    scene.render.resolution_x, scene.render.resolution_y = 1280, 720
    scene.render.filepath = path
    bpy.ops.render.render(write_still=True)
    bpy.data.objects.remove(cam)
    bpy.data.cameras.remove(cam_data)


# ---------------------------------------------------------------- run
scene = bpy.context.scene
scene.render.fps = FPS
for pb in arm.pose.bones:
    pb.rotation_mode = 'QUATERNION'
    pb.rotation_quaternion = (1.0, 0.0, 0.0, 0.0)
    pb.location = (0.0, 0.0, 0.0)
bpy.context.view_layer.update()

actions = {name: build(name, *spec) for name, spec in CLIPS.items()}

# Checks on the first clip: wrists where the table says, and the loop closes.
first_name = next(iter(CLIPS))
fn, f0, f1 = CLIPS[first_name]
arm.animation_data.action = actions[first_name]
scene.frame_set(f0)
ok = True
for side, sign in (("l", 1.0), ("r", -1.0)):
    want = CAM + vec(sign, fn(0.0)["hand"])
    got = arm.pose.bones[f"hand_{side}"].matrix.translation
    err = (want - got).length
    print(f"CHECK wrist_{side} error {err * 1000:.2f} mm, position {tuple(round(c, 3) for c in got)}")
    ok &= err < 0.002
start_pose = {n: arm.pose.bones[n].matrix.copy() for n in POSED}
scene.frame_set(f1)
loop_err = max((arm.pose.bones[n].matrix.translation - start_pose[n].translation).length for n in POSED)
print(f"CHECK loop closes within {loop_err * 1000:.3f} mm")
ok &= loop_err < 0.0005

scene.frame_start, scene.frame_end = f0, f1          # the exporter samples the scene range
scene.frame_set(f0)
bpy.ops.wm.save_mainfile()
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
    bake_anim=True,
    bake_anim_use_all_actions=False,
    bake_anim_use_nla_strips=False,
    bake_anim_force_startend_keying=True,
    bake_anim_step=1.0,
    bake_anim_simplify_factor=0.0,
    path_mode='AUTO',
)
print("WROTE", OUT_FBX)

try:
    render_preview(PREVIEW, f0)
    print("WROTE", PREVIEW)
except Exception as e:
    print("PREVIEW_FAILED", e)

print("RESULT", "OK" if ok else "FAILED")
