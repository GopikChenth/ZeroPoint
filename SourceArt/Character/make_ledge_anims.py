"""
Zero_Point - build the ledge hang set on the control rig:
  Ledge_Grab   (frames 1-16, plays once)  catch the ledge, swing into the wall, feet brace
  Ledge_Hang   (frames 1-61, loops)       hang with the eyes just over the edge, forearms on top,
                                          feet braced on the wall, breathing and looking around
  Ledge_Climb  (frames 1-28, plays once)  pull up, push on straight arms, right knee onto the ledge,
                                          left leg through, stand

How it lines up with the game (PlayerMotor.Traversal.cs)
--------------------------------------------------------
While hanging, the motor holds the feet exactly ledgeHangHeight (1.5 m) below the ledge top and
capsule radius + 2 cm (0.37 m) from the wall face. Climbing from the hang uses the mantle path:
rise straight up to 5 cm above the top for 60 % of ledgeClimbDuration (0.9 s), then over the edge.
As in make_mantle_anim.py, the root bone never moves and every control is placed at
(world position for this reference ledge) - (where the motor's feet are on that frame), and Unity
keeps the whole pose. Because the hang height never changes, the hands always land on the edge.

Blender axes: forward = -Y, up = +Z, character's left = +X. 30 fps.
Run:  blender -b Zero_Point_Character_Animation.blend --python make_ledge_anims.py
      It (re)builds the three actions and saves the .blend. Export each with export_to_unity.py.
"""
import math
import os
import sys

import bpy
from mathutils import Quaternion, Vector

sys.path.insert(0, os.path.dirname(bpy.data.filepath) if bpy.data.filepath else os.path.dirname(__file__))
from make_mantle_anim import sample, sample_rot, mirror_rot, local_rot, rest3, rx, ry, rz  # noqa: E402

ARMATURE = "Armature"
HANG_H = 1.5            # PlayerMovementSettings.ledgeHangHeight: ledge top above the hanging feet
WALL_Y = -0.37          # wall face in front of the hanging feet (capsule radius + 0.02)
CLIMB_RISE = 0.6        # PlayerMotor.TickTraversal: rise for 60 % of the time, then over the edge


def V(*a):
    return Vector(a)


# ----------------------------------------------------------------------------- motor paths
def motor_still(f):
    return Vector((0, 0, 0))


def motor_climb(f, f_start=1, f_end=28):
    t = (f - f_start) / (f_end - f_start)
    mid = Vector((0.0, 0.0, HANG_H + 0.05))
    end = Vector((0.0, WALL_Y - (0.35 + 0.10), HANG_H + 0.02))
    if t < CLIMB_RISE:
        k = t / CLIMB_RISE
        k = 1.0 - (1.0 - k) * (1.0 - k)
        return Vector((0, 0, 0)).lerp(mid, k)
    k = (t - CLIMB_RISE) / (1.0 - CLIMB_RISE)
    k = k * k * (3.0 - 2.0 * k)
    return mid.lerp(end, k)


# ----------------------------------------------------------------------------- the hang pose
# World positions for the hanging feet at the origin: ledge top z = 1.5, wall face y = -0.37.
H0 = dict(
    hips=V(0, -0.06, 0.99), pitch=8, spine=3, neck=-6, shrug=8, curl=35,
    hand_l=V(0.28, -0.52, 1.55), hand_r=V(-0.28, -0.52, 1.55),   # palms flat on top, 15 cm in from the edge
    hand_l_rot=(0, 0, -95),
    foot_l=V(0.13, -0.16, 0.26), foot_r=V(-0.14, -0.15, 0.10),   # toes braced on the wall, staggered
    pitch_l=-10, pitch_r=-10,                                    # - = toes up into the wall
)
H0_R_ROT = mirror_rot([(0, H0["hand_l_rot"])])[0][1]


# ----------------------------------------------------------------------------- clips
GRAB = dict(
    name="Ledge_Grab", frames=(1, 16), motor=motor_still,
    knee_out=[(1, 0.0), (6, 0.3), (9, 0.6), (16, 0.6)],
    hips=[(1, (0, -0.02, 1.02)), (4, (0, -0.06, 1.02)), (6, (0, -0.12, 0.97)), (9, (0, -0.15, 0.94)),
          (12, (0, -0.03, 1.00)), (16, H0["hips"])],
    pitch=[(1, 0), (6, 12), (9, 14), (12, 6), (16, H0["pitch"])],
    spine=[(1, 0), (6, 4), (16, H0["spine"])],
    neck=[(1, -15), (6, -8), (16, H0["neck"])],
    shrug=[(1, 15), (6, 10), (16, H0["shrug"])],
    hand_l=[(1, (0.30, -0.35, 1.80)), (4, (0.29, -0.50, 1.62)), (6, H0["hand_l"]), (16, H0["hand_l"])],
    hand_r=[(1, (-0.30, -0.33, 1.78)), (4, (-0.29, -0.50, 1.61)), (6, H0["hand_r"]), (16, H0["hand_r"])],
    hand_l_rot=[(1, (0, 0, -60)), (4, H0["hand_l_rot"]), (16, H0["hand_l_rot"])],
    hand_r_rot=mirror_rot([(1, (0, 0, -60)), (4, H0["hand_l_rot"]), (16, H0["hand_l_rot"])]),
    curl=[(1, 5), (4, 20), (6, 40), (9, H0["curl"]), (16, H0["curl"])],
    foot_l=[(1, (0.10, 0.02, 0.12)), (6, (0.10, -0.08, 0.20)), (9, (0.13, -0.16, 0.30)), (12, (0.13, -0.16, 0.24)),
            (16, H0["foot_l"])],
    foot_r=[(1, (-0.10, 0.04, 0.12)), (6, (-0.10, -0.05, 0.15)), (9, (-0.14, -0.15, 0.14)), (12, (-0.14, -0.15, 0.08)),
            (16, H0["foot_r"])],
    pitch_l=[(1, 35), (6, 20), (9, -5), (16, H0["pitch_l"])],
    pitch_r=[(1, 30), (6, 25), (9, -5), (16, H0["pitch_r"])],
)


def _loop(f, period=60.0, phase=0.0):
    return math.sin(2 * math.pi * ((f - 1) / period + phase))


HANG = dict(
    name="Ledge_Hang", frames=(1, 61), motor=motor_still,
    knee_out=lambda f: 0.6,
    hips=lambda f: H0["hips"] + V(0.012 * _loop(f, 60, 0.25), 0.008 * _loop(f, 30, 0.1), 0.010 * _loop(f, 30)),
    pitch=lambda f: H0["pitch"] + 1.5 * _loop(f, 30),
    spine=lambda f: H0["spine"] + 1.0 * _loop(f, 30, 0.1),          # breathing
    neck=lambda f: H0["neck"] + 2.0 * _loop(f, 60, 0.5),
    neck_yaw=lambda f: 10.0 * _loop(f, 60),                          # glance left and right
    shrug=lambda f: H0["shrug"] + 1.5 * _loop(f, 30, 0.1),
    hand_l=lambda f: H0["hand_l"], hand_r=lambda f: H0["hand_r"],
    hand_l_rot=[(1, H0["hand_l_rot"])], hand_r_rot=[(1, H0_R_ROT)],
    curl=lambda f: H0["curl"] + 2.0 * _loop(f, 60, 0.3),
    foot_l=lambda f: H0["foot_l"] + V(0, 0, 0.015 * _loop(f, 60, 0.6)),
    foot_r=lambda f: H0["foot_r"] + V(0, 0, 0.012 * _loop(f, 60, 0.2)),
    pitch_l=lambda f: H0["pitch_l"], pitch_r=lambda f: H0["pitch_r"],
)

CLIMB = dict(
    name="Ledge_Climb", frames=(1, 28), motor=motor_climb,
    knee_out=[(1, 0.6), (6, 0.5), (13, 0.15), (16, 0.0), (28, 0.0)],
    hips=[(1, H0["hips"]), (4, (0, -0.09, 0.93)), (9, (0, -0.17, 1.33)), (13, (0, -0.25, 1.72)), (16, (0, -0.33, 1.78)),
          (20, (0, -0.50, 2.05)), (24, (0, -0.70, 2.30)), (28, (0, -0.82, HANG_H + 0.998))],
    pitch=[(1, H0["pitch"]), (4, 6), (9, 15), (13, 35), (16, 42), (20, 30), (24, 12), (28, 0)],
    spine=[(1, H0["spine"]), (9, 4), (13, 6), (16, 5), (20, 4), (24, 2), (28, 0)],
    neck=[(1, H0["neck"]), (4, -10), (9, -14), (13, -18), (16, -16), (20, -10), (24, -5), (28, 0)],
    shrug=[(1, H0["shrug"]), (9, 6), (13, 4), (20, 3), (28, 0)],
    hand_l=[(1, H0["hand_l"]), (16, H0["hand_l"]), (20, (0.28, -0.66, 1.92)), (24, (0.27, -0.80, 2.18)),
            (28, (0.25, -0.86, 2.35))],
    hand_r=[(1, H0["hand_r"]), (15, H0["hand_r"]), (19, (-0.28, -0.64, 1.90)), (24, (-0.27, -0.80, 2.18)),
            (28, (-0.25, -0.84, 2.35))],
    hand_l_rot=[(1, H0["hand_l_rot"]), (16, H0["hand_l_rot"]), (20, (0, 40, -60)), (28, (0, 85, 0))],
    hand_r_rot=mirror_rot([(1, H0["hand_l_rot"]), (15, H0["hand_l_rot"]), (19, (0, 40, -60)), (28, (0, 85, 0))]),
    curl=[(1, H0["curl"]), (15, H0["curl"]), (19, 12), (28, 8)],
    foot_r=[(1, H0["foot_r"]), (4, H0["foot_r"]), (9, (-0.10, -0.12, 0.78)), (13, (-0.10, -0.22, 1.28)),
            (14, (-0.10, -0.40, 1.70)), (15, (-0.10, -0.56, 1.68)), (16, (-0.10, -0.64, HANG_H + 0.105)),
            (22, (-0.10, -0.64, HANG_H + 0.105)), (26, (-0.10, -0.74, HANG_H + 0.105)), (28, (-0.10, -0.74, HANG_H + 0.105))],
    foot_l=[(1, H0["foot_l"]), (6, (0.13, -0.16, 0.30)), (9, (0.10, -0.14, 0.62)), (13, (0.10, -0.12, 0.95)),
            (16, (0.10, -0.20, 1.20)), (18, (0.10, -0.36, 1.66)), (20, (0.10, -0.52, 1.72)), (22, (0.10, -0.72, 1.68)),
            (24, (0.12, -0.88, HANG_H + 0.105)), (28, (0.12, -0.88, HANG_H + 0.105))],
    pitch_r=[(1, H0["pitch_r"]), (4, -10), (9, 25), (13, 30), (15, 10), (16, 0), (28, 0)],
    pitch_l=[(1, H0["pitch_l"]), (9, -5), (13, 20), (16, 35), (18, 20), (20, 5), (22, 0), (28, 0)],
)

CLIPS = [GRAB, HANG, CLIMB]


# ----------------------------------------------------------------------------- builder
def ev(track, f):
    return track(f) if callable(track) else sample(track, f)


def ev_rot(track, f):
    return sample_rot(track, f)


def build_action(spec):
    arm = bpy.data.objects[ARMATURE]
    f0, f1 = spec["frames"]
    motor = spec["motor"]

    old = bpy.data.actions.get(spec["name"])
    if old:
        bpy.data.actions.remove(old)
    if not arm.animation_data:
        arm.animation_data_create()
    action = bpy.data.actions.new(spec["name"])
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

    def place(name, world_pos, f, world_q=None):
        pb = arm.pose.bones[name]
        head = arm.data.bones[name].head_local
        rel = Vector(world_pos) - motor(f)
        pb.location = rest3(arm, name).inverted() @ (rel - head)
        pb.keyframe_insert("location", frame=f, group=name)
        if world_q is not None:
            pb.rotation_quaternion = local_rot(arm, name, world_q)
            pb.keyframe_insert("rotation_quaternion", frame=f, group=name)

    def rotate(name, world_q, f):
        pb = arm.pose.bones[name]
        pb.rotation_quaternion = local_rot(arm, name, world_q)
        pb.keyframe_insert("rotation_quaternion", frame=f, group=name)

    for f in range(f0, f1 + 1):
        root = arm.pose.bones["root"]
        root.location = (0, 0, 0)
        root.rotation_quaternion = (1, 0, 0, 0)
        root.keyframe_insert("location", frame=f, group="root")
        root.keyframe_insert("rotation_quaternion", frame=f, group="root")

        hips = Vector(ev(spec["hips"], f))
        # Body lean: pitch (+ = forward), optional roll (+ = lean to the character's left).
        roll = ev(spec["roll"], f) if "roll" in spec else 0.0
        # Optional twist (degrees around the vertical, + = turn left): hips "yaw", shoulders "spine_yaw"
        # (split over the three spine bones). Used by run cycles for hip/shoulder counter-rotation.
        yaw = ev(spec["yaw"], f) if "yaw" in spec else 0.0
        spine_yaw = ev(spec["spine_yaw"], f) if "spine_yaw" in spec else 0.0
        place("CTRL_COG", hips, f, rz(yaw) @ ry(roll) @ rx(ev(spec["pitch"], f)))
        for s in ("spine_01", "spine_02", "spine_03"):
            rotate(s, rz(spine_yaw / 3.0) @ rx(ev(spec["spine"], f)), f)
        neck = ev(spec["neck"], f)
        yaw = ev(spec["neck_yaw"], f) if "neck_yaw" in spec else 0.0
        rotate("neck_01", rz(yaw * 0.5) @ rx(neck), f)
        rotate("head", rz(yaw * 0.5) @ rx(neck * 0.6), f)
        shrug = ev(spec["shrug"], f)
        rotate("clavicle_l", ry(-shrug), f)
        rotate("clavicle_r", ry(shrug), f)

        # Pre-bend so Blender's legacy IK folds straight T-pose limbs the right way (see make_mantle_anim.py).
        rotate("lowerarm_l", rz(-30), f)
        rotate("lowerarm_r", rz(30), f)
        rotate("calf_l", rx(20), f)
        rotate("calf_r", rx(20), f)

        for side, sign in (("l", 1), ("r", -1)):
            hand = Vector(ev(spec["hand_" + side], f))
            place(f"CTRL_arm_ik_{side}", hand, f, ev_rot(spec[f"hand_{side}_rot"], f))
            # Elbows out to the side and back (forearms over the ledge).
            place(f"CTRL_arm_pole_{side}", (sign * 0.80, hips.y + 0.40, hand.z - 0.10), f)
            curl = ev(spec["curl"], f)
            for name in fingers[side]:
                rotate(name, ry(sign * curl), f)

            foot = Vector(ev(spec["foot_" + side], f))
            place(f"CTRL_leg_ik_{side}", foot, f, rx(ev(spec["pitch_" + side], f)))
            # Knees forward; "knee_out" (m) turns them out to the sides so they clear the wall when braced.
            out = ev(spec["knee_out"], f) if "knee_out" in spec else 0.0
            place(f"CTRL_leg_pole_{side}",
                  (foot.x * 1.3 + sign * out, min(hips.y, foot.y) - 0.6 + out * 0.5, (hips.z + foot.z) * 0.5), f)

    print(f"[Zero_Point] Built action '{spec['name']}' frames {f0}-{f1}")
    return action


if __name__ == "__main__":
    bpy.context.scene.render.fps = 30
    for spec in CLIPS:
        build_action(spec)
    if bpy.app.background:
        bpy.ops.wm.save_mainfile()
        print("[Zero_Point] Saved", bpy.data.filepath)
