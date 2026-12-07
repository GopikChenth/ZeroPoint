"""
Zero_Point - build the "Mantle" action on the control rig (fast two-handed climb onto a ledge,
modern military-shooter style: plant both hands, pull, push up, right knee onto the ledge,
left leg swings through, stand).

How it lines up with the game
-----------------------------
In Unity the motor moves the player's feet along a fixed path (PlayerMotor.Traversal.cs):
  first 60 % of the time: ease-out rise from the start to just above the ledge, in front of the wall
  last 40 %:              smooth move over the edge onto the top
The clip is played at a speed that makes it end with that move.
So the animation is authored *relative to the motor's feet*: the `root` bone never moves,
and every control is placed at (where it would be in the world) - (where the motor's feet are).
Unity imports Blender traversal clips with the whole pose baked (CharacterAnimationSetup.cs),
so this file's poses appear exactly as authored on top of the motor's movement.

Reference obstacle: ledge LEDGE_H m high, wall face WALL_Y m in front of the start position.
Blender axes: forward = -Y, up = +Z, character's left = +X. 30 fps, frames 1-25.

Run:  blender -b Zero_Point_Character_Animation.blend --python make_mantle_anim.py
      (or open it in Blender's Text Editor and Run Script). It replaces the "Mantle" action
      and saves the .blend. Then run export_to_unity.py with "Mantle" active.
"""
import math
import bpy
from mathutils import Euler, Matrix, Quaternion, Vector

ARMATURE = "Armature"
ACTION = "Mantle"
LEDGE_H = 1.2       # reference ledge height (m), middle of the game's 0.45-1.6 m mantle range
WALL_Y = -0.40      # wall face, 0.40 m in front of the feet when Space is pressed
F_START, F_END = 1, 25
RISE = 0.6          # PlayerMotor.TickTraversal: rise for 60 % of the time, then over the edge
CAPSULE_R = 0.35


# ----------------------------------------------------------------------------- motor path
def motor_feet(f):
    """Where PlayerMotor puts the feet at frame f (world, Blender axes) for the reference ledge."""
    t = (f - F_START) / (F_END - F_START)
    mid = Vector((0.0, WALL_Y + (CAPSULE_R + 0.02), LEDGE_H + 0.05))
    end = Vector((0.0, WALL_Y - (CAPSULE_R + 0.10), LEDGE_H + 0.02))
    if t < RISE:
        k = t / RISE
        k = 1.0 - (1.0 - k) * (1.0 - k)
        return Vector((0, 0, 0)).lerp(mid, k)
    k = (t - RISE) / (1.0 - RISE)
    k = k * k * (3.0 - 2.0 * k)
    return mid.lerp(end, k)


# ----------------------------------------------------------------------------- key tracks
def _val(v):
    return Vector(v) if isinstance(v, (tuple, list, Vector)) else v


def sample(keys, f):
    """Smooth (Hermite / Catmull-Rom) curve through (frame, value) keys. Repeated values hold still."""
    keys = [(k, _val(v)) for k, v in keys]
    if f <= keys[0][0]:
        return keys[0][1].copy() if isinstance(keys[0][1], Vector) else keys[0][1]
    if f >= keys[-1][0]:
        return keys[-1][1].copy() if isinstance(keys[-1][1], Vector) else keys[-1][1]
    i = max(j for j in range(len(keys) - 1) if keys[j][0] <= f)
    f1, p1 = keys[i]
    f2, p2 = keys[i + 1]
    f0, p0 = keys[i - 1] if i > 0 else (f1, p1)
    f3, p3 = keys[i + 2] if i + 2 < len(keys) else (f2, p2)
    span = f2 - f1
    t = (f - f1) / span

    def same(a, b):
        return (a - b).length < 1e-6 if isinstance(a, Vector) else abs(a - b) < 1e-6

    m1 = 0 * p1 if (same(p1, p2) or same(p1, p0) or f0 == f1) else (p2 - p0) * (span / (f2 - f0))
    m2 = 0 * p2 if (same(p1, p2) or same(p2, p3) or f3 == f2) else (p3 - p1) * (span / (f3 - f1))
    t2, t3 = t * t, t * t * t
    return (2 * t3 - 3 * t2 + 1) * p1 + (t3 - 2 * t2 + t) * m1 + (-2 * t3 + 3 * t2) * p2 + (t3 - t2) * m2


def sample_rot(keys, f):
    """Smoothstep slerp between (frame, Euler-degrees XYZ) keys -> world rotation quaternion."""
    qs = [(k, Euler([math.radians(a) for a in e], 'XYZ').to_quaternion()) for k, e in keys]
    if f <= qs[0][0]:
        return qs[0][1]
    if f >= qs[-1][0]:
        return qs[-1][1]
    i = max(j for j in range(len(qs) - 1) if qs[j][0] <= f)
    (f1, q1), (f2, q2) = qs[i], qs[i + 1]
    t = (f - f1) / (f2 - f1)
    t = t * t * (3 - 2 * t)
    return q1.slerp(q2, t)


def mirror(keys):
    return [(f, (-v[0], v[1], v[2])) for f, v in keys]


def mirror_rot(keys):
    return [(f, (e[0], -e[1], -e[2])) for f, e in keys]


# ----------------------------------------------------------------------------- the performance
# Everything below is in WORLD space for the reference ledge (feet start at the origin).
HIPS = [(1, (0, 0.00, 0.998)), (3, (0, -0.05, 0.93)), (6, (0, -0.10, 1.12)), (9, (0, -0.16, 1.38)),
        (12, (0, -0.27, 1.47)), (15, (0, -0.37, 1.55)), (18, (0, -0.50, 1.72)), (21, (0, -0.66, 1.98)),
        (25, (0, -0.85, 2.198))]
HIPS_PITCH = [(1, 8), (3, 18), (6, 28), (9, 38), (12, 46), (15, 44), (18, 32), (21, 14), (25, 0)]
SPINE_PITCH = [(1, 3), (3, 6), (6, 8), (9, 8), (12, 6), (15, 6), (18, 5), (21, 3), (25, 0)]   # per spine bone
NECK_PITCH = [(1, -4), (3, -10), (9, -18), (12, -20), (15, -18), (18, -12), (21, -6), (25, 0)]  # look ahead

# Hands (wrist position). Both plant on frame 3; the right lets go first.
HAND_L = [(1, (0.30, -0.12, 1.15)), (2, (0.27, -0.36, 1.42)), (3, (0.24, -0.50, 1.26)), (15, (0.24, -0.50, 1.26)),
          (18, (0.28, -0.66, 1.62)), (21, (0.27, -0.80, 1.86)), (25, (0.25, -0.88, 2.05))]
HAND_R = [(1, (-0.30, -0.10, 1.12)), (2, (-0.27, -0.36, 1.42)), (3, (-0.22, -0.50, 1.26)), (14, (-0.22, -0.50, 1.26)),
          (17, (-0.28, -0.64, 1.60)), (21, (-0.27, -0.80, 1.86)), (25, (-0.25, -0.86, 2.05))]
HAND_L_ROT = [(1, (0, 0, -60)), (3, (0, 0, -95)), (15, (0, 0, -95)), (18, (0, 40, -60)), (25, (0, 85, 0))]
HAND_R_ROT = mirror_rot([(1, (0, 0, -60)), (3, (0, 0, -95)), (14, (0, 0, -95)), (17, (0, 40, -60)), (25, (0, 85, 0))])
FINGER_CURL = [(1, 10), (3, 30), (14, 30), (17, 12), (25, 8)]
CLAVICLE_SHRUG = [(1, 4), (2, 12), (9, 8), (12, 4), (18, 4), (25, 0)]

# Feet (ankle position). Right knee comes up onto the ledge, left leg swings through.
FOOT_R = [(1, (-0.10, 0.03, 0.105)), (3, (-0.10, 0.00, 0.13)), (6, (-0.10, -0.12, 0.45)), (9, (-0.10, -0.22, 0.82)),
          (12, (-0.10, -0.24, 1.10)), (13, (-0.10, -0.40, 1.38)), (14, (-0.10, -0.60, 1.38)),
          (15, (-0.10, -0.78, 1.305)), (25, (-0.10, -0.78, 1.305))]
FOOT_L = [(1, (0.10, 0.03, 0.105)), (3, (0.10, 0.08, 0.22)), (6, (0.10, 0.02, 0.40)), (9, (0.10, -0.06, 0.66)),
          (12, (0.10, -0.12, 0.90)), (15, (0.10, -0.20, 1.08)), (17, (0.10, -0.36, 1.42)), (19, (0.10, -0.56, 1.45)),
          (21, (0.10, -0.78, 1.36)), (23, (0.12, -0.90, 1.305)), (25, (0.12, -0.90, 1.305))]
FOOT_R_PITCH = [(1, 0), (3, 25), (6, 35), (9, 30), (12, 20), (13, 10), (15, 0), (25, 0)]   # + = toes down
FOOT_L_PITCH = [(1, 0), (3, 30), (9, 40), (15, 30), (17, 15), (19, 5), (21, 0), (25, 0)]


# ----------------------------------------------------------------------------- rig helpers
def rest3(arm, name):
    return arm.data.bones[name].matrix_local.to_3x3()


def local_rot(arm, name, world_q):
    """A world-axis rotation expressed in the bone's rest frame (pose rotation)."""
    b = rest3(arm, name)
    return (b.inverted() @ world_q.to_matrix() @ b).to_quaternion()


def place(arm, name, world_pos, f, world_q=None):
    """Put a root-parented control at a motor-relative position (and world rotation) and key it."""
    pb = arm.pose.bones[name]
    head = arm.data.bones[name].head_local
    rel = Vector(world_pos) - motor_feet(f)
    pb.location = rest3(arm, name).inverted() @ (rel - head)
    pb.keyframe_insert("location", frame=f, group=name)
    if world_q is not None:
        pb.rotation_quaternion = local_rot(arm, name, world_q)
        pb.keyframe_insert("rotation_quaternion", frame=f, group=name)


def rotate(arm, name, world_q, f):
    pb = arm.pose.bones[name]
    pb.rotation_quaternion = local_rot(arm, name, world_q)
    pb.keyframe_insert("rotation_quaternion", frame=f, group=name)


def rx(deg):
    return Quaternion((1, 0, 0), math.radians(deg))


def ry(deg):
    return Quaternion((0, 1, 0), math.radians(deg))


def rz(deg):
    return Quaternion((0, 0, 1), math.radians(deg))


def build():
    arm = bpy.data.objects[ARMATURE]
    scene = bpy.context.scene
    scene.render.fps = 30

    old = bpy.data.actions.get(ACTION)
    if old:
        bpy.data.actions.remove(old)
    if not arm.animation_data:
        arm.animation_data_create()
    action = bpy.data.actions.new(ACTION)
    action.use_fake_user = True
    arm.animation_data.action = action

    for pb in arm.pose.bones:
        pb.rotation_mode = 'QUATERNION'
        pb.location = (0, 0, 0)
        pb.rotation_quaternion = (1, 0, 0, 0)
        pb.scale = (1, 1, 1)
    for k in ("ik_arm_l", "ik_arm_r", "ik_leg_l", "ik_leg_r"):
        arm[k] = 1.0
    for k in ("hands_follow_weapon_l", "hands_follow_weapon_r"):
        arm[k] = 0.0

    fingers = {s: [b.name for b in arm.data.bones
                   if b.name.endswith("_" + s) and b.name.split("_")[0] in ("index", "middle", "ring", "pinky")]
               for s in ("l", "r")}

    for f in range(F_START, F_END + 1):
        root = arm.pose.bones["root"]
        root.location = (0, 0, 0)
        root.rotation_quaternion = (1, 0, 0, 0)
        root.keyframe_insert("location", frame=f, group="root")
        root.keyframe_insert("rotation_quaternion", frame=f, group="root")

        hips = sample(HIPS, f)
        place(arm, "CTRL_COG", hips, f, rx(sample(HIPS_PITCH, f)))
        for s in ("spine_01", "spine_02", "spine_03"):
            rotate(arm, s, rx(sample(SPINE_PITCH, f)), f)
        neck = sample(NECK_PITCH, f)
        rotate(arm, "neck_01", rx(neck), f)
        rotate(arm, "head", rx(neck * 0.6), f)

        shrug = sample(CLAVICLE_SHRUG, f)
        rotate(arm, "clavicle_l", ry(-shrug), f)
        rotate(arm, "clavicle_r", ry(shrug), f)

        # The rest pose (T-pose) has dead-straight arms and legs, and Blender's legacy IK solver can get
        # stuck on a straight chain. A small pre-bend toward the pole tells it which way to fold.
        rotate(arm, "lowerarm_l", rz(-30), f)
        rotate(arm, "lowerarm_r", rz(30), f)
        rotate(arm, "calf_l", rx(20), f)
        rotate(arm, "calf_r", rx(20), f)

        for side, hand_keys, rot_keys, sign in (("l", HAND_L, HAND_L_ROT, 1), ("r", HAND_R, HAND_R_ROT, -1)):
            hand = sample(hand_keys, f)
            place(arm, f"CTRL_arm_ik_{side}", hand, f, sample_rot(rot_keys, f))
            # Elbows point back and out (pushing down on the ledge).
            place(arm, f"CTRL_arm_pole_{side}", (sign * 0.75, hips.y + 0.45, hand.z + 0.25), f)
            curl = sample(FINGER_CURL, f)
            for name in fingers[side]:
                rotate(arm, name, ry(sign * curl), f)

        for side, foot_keys, pitch_keys in (("l", FOOT_L, FOOT_L_PITCH), ("r", FOOT_R, FOOT_R_PITCH)):
            foot = sample(foot_keys, f)
            place(arm, f"CTRL_leg_ik_{side}", foot, f, rx(sample(pitch_keys, f)))
            # Knees point forward.
            place(arm, f"CTRL_leg_pole_{side}",
                  (foot.x, min(hips.y, foot.y) - 0.6, (hips.z + foot.z) * 0.5), f)

    for fc in getattr(action, "fcurves", []):
        for kp in fc.keyframe_points:
            kp.interpolation = 'LINEAR'   # every frame is keyed; the smoothing is in the tracks above
    scene.frame_start, scene.frame_end = F_START, F_END
    scene.frame_set(F_START)
    print(f"[Zero_Point] Built action '{ACTION}' frames {F_START}-{F_END}")
    return action


if __name__ == "__main__":
    build()
    if bpy.app.background:
        bpy.ops.wm.save_mainfile()
        print("[Zero_Point] Saved", bpy.data.filepath)
