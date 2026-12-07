"""
Zero_Point - build the sprint loops on the control rig (original animations, made from scratch):
  Sprint            combat sprint: forward lean, long stride, fists pumping chest-high      (5.2 m/s)
  Sprint_Tactical   tactical sprint: deeper lean, faster cadence, arms driving to head height (6.6 m/s)

These are ground locomotion clips, so unlike the traversal clips they really travel: the hips move
forward at the clip's speed and Unity turns that into root motion (Locomotion mode: the clip decides
how fast you move). The speeds match what the game already does today:
  sprint   = the old sprint clip's 5.2 m/s
  tactical = 5.2 x (tacticalSprintSpeed 9.5 / sprintSpeed 7.5) = 6.6 m/s

The cycle is generated, not hand-keyed: each foot is planted while it is on the ground (it never
slides), swings forward in an arc in the air, and the arms, hips and shoulders move opposite to the
legs. Tweak the numbers in STYLES and re-run.

Blender axes: forward = -Y, up = +Z, character's left = +X. 30 fps.
Run:  blender -b Zero_Point_Character_Animation.blend --python make_sprint_anims.py
      It (re)builds both actions and saves the .blend. Export with export_to_unity.py.
"""
import math
import os
import sys

import bpy
from mathutils import Vector

sys.path.insert(0, os.path.dirname(bpy.data.filepath) if bpy.data.filepath else os.path.dirname(__file__))
from make_ledge_anims import build_action, motor_still  # noqa: E402

ANKLE_H = 0.105

STYLES = {
    "Sprint": dict(
        speed=5.2,            # m/s (root motion)
        frames=20,            # one full cycle = two steps (30 fps -> 0.67 s, 3 steps/s)
        stance=0.15,          # fraction of the cycle each foot is on the ground
        contact_ahead=0.22,   # foot lands this far in front of the hips
        swing_height=0.40,    # how high the heel kicks up behind
        hips_height=0.93, bob=0.035,
        lean=12.0, spine=3.0, # forward lean of the hips and extra per spine bone (degrees)
        hip_twist=6.0, shoulder_twist=10.0,
        hand_front=(0.17, -0.30, 0.44), hand_back=(0.25, 0.27, 0.02),   # relative to the hips
        fist=65.0,
    ),
    "Sprint_Tactical": dict(
        speed=6.6, frames=18, stance=0.14, contact_ahead=0.25, swing_height=0.50,
        hips_height=0.90, bob=0.04,
        lean=18.0, spine=4.0,
        hip_twist=7.0, shoulder_twist=12.0,
        hand_front=(0.15, -0.30, 0.60), hand_back=(0.25, 0.22, 0.12),
        fist=75.0,
    ),
}


def smooth(x):
    x = min(1.0, max(0.0, x))
    return x * x * (3.0 - 2.0 * x)


def make_spec(name, st):
    n = st["frames"]
    period = n / 30.0
    v = st["speed"]
    d = st["stance"]

    def t_of(f):                      # seconds since the cycle started
        return (f - 1) / 30.0

    def hips_y(t):                    # forward is -Y
        return -v * t

    def foot(side_offset, x):
        """Foot track for a leg whose contact starts at cycle phase side_offset."""
        def pos(f):
            t = t_of(f)
            p = (t / period - side_offset) % 1.0
            cycle_start = t - p * period             # time this foot last touched down
            land = hips_y(cycle_start) - st["contact_ahead"]
            if p < d:                                 # planted: stays where it landed
                k = p / d
                return Vector((x, land, ANKLE_H + 0.06 * smooth((k - 0.5) * 2.0)))  # heel rises before toe-off
            s = (p - d) / (1.0 - d)                   # swing: from lift-off to the next landing
            next_land = hips_y(cycle_start + period) - st["contact_ahead"]
            y = land + (next_land - land) * smooth(s)
            z = ANKLE_H + 0.06 + (st["swing_height"]) * math.sin(math.pi * (s ** 0.75)) - 0.06 * s
            return Vector((x, y, z))

        def pitch(f):                                 # + = toes down
            t = t_of(f)
            p = (t / period - side_offset) % 1.0
            if p < d:
                return 30.0 * smooth((p / d - 0.4) / 0.6)            # flat, then rolls onto the toes
            s = (p - d) / (1.0 - d)
            return 40.0 * (1.0 - smooth(s / 0.6)) + 8.0 * smooth((s - 0.6) / 0.4)  # toe pointed, then lands on the forefoot
        return pos, pitch

    foot_l, pitch_l = foot(0.0, 0.09)
    foot_r, pitch_r = foot(0.5, -0.09)

    def arm_phase(f):                 # +1 = left arm fully forward (when the right foot lands)
        return math.cos(2.0 * math.pi * (t_of(f) / period - 0.5))

    def hips(f):
        t = t_of(f)
        # Lowest when a foot is planted (twice per cycle), highest in the air.
        dip = math.cos(4.0 * math.pi * (t / period - d * 0.5))
        return Vector((0.0, hips_y(t), st["hips_height"] - st["bob"] * dip))

    def hand(side):
        sign = 1.0 if side == "l" else -1.0
        front = Vector((sign * st["hand_front"][0], st["hand_front"][1], st["hand_front"][2]))
        back = Vector((sign * st["hand_back"][0], st["hand_back"][1], st["hand_back"][2]))

        def pos(f):
            a = arm_phase(f) * sign
            w = smooth((a + 1.0) * 0.5)
            return hips(f) + back.lerp(front, w)
        return pos

    def hand_rot_keys(side):
        sign = 1.0 if side == "l" else -1.0
        keys = []
        for f in range(1, n + 2):
            w = smooth((arm_phase(f) * sign + 1.0) * 0.5)
            # Back: fist points down along the leg; front: fist up in front of the chest, knuckles forward.
            e_back, e_front = (0.0, 80.0, 0.0), (0.0, 20.0, -75.0)
            e = tuple(b + (fr - b) * w for b, fr in zip(e_back, e_front))
            keys.append((f, (e[0], sign * e[1], sign * e[2])))
        return keys

    lean = st["lean"]
    return dict(
        name=name, frames=(1, n + 1), motor=motor_still,
        hips=hips,
        pitch=lambda f: lean + 1.5 * math.cos(4.0 * math.pi * t_of(f) / period),
        spine=lambda f: st["spine"],
        neck=lambda f: -(lean + 3 * st["spine"]) * 0.7,               # eyes stay level
        yaw=lambda f: st["hip_twist"] * arm_phase(f),                  # right hip forward with the right leg
        spine_yaw=lambda f: -(st["hip_twist"] + st["shoulder_twist"]) * arm_phase(f),  # shoulders counter-rotate
        shrug=lambda f: 4.0,
        hand_l=hand("l"), hand_r=hand("r"),
        hand_l_rot=hand_rot_keys("l"), hand_r_rot=hand_rot_keys("r"),
        curl=lambda f: st["fist"],
        foot_l=foot_l, foot_r=foot_r, pitch_l=pitch_l, pitch_r=pitch_r,
    )


SPECS = [make_spec(name, st) for name, st in STYLES.items()]

if __name__ == "__main__":
    bpy.context.scene.render.fps = 30
    for spec in SPECS:
        build_action(spec)
    if bpy.app.background:
        bpy.ops.wm.save_mainfile()
        print("[Zero_Point] Saved", bpy.data.filepath)
