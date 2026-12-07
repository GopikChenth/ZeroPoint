"""
Zero_Point - build the "Vault" action on the control rig: a fast one-handed side vault.
Left hand plants on top, the body leans onto that arm, both legs tuck and swing over to the right,
land on the right foot and run out (frames 1-21, plays once).

How it lines up with the game (PlayerMotor.Traversal.cs, BeginTraversal / TickTraversal)
----------------------------------------------------------------------------------------
The motor moves the feet along one quadratic Bezier arc, at constant time rate:
  start = where Space was pressed
  apex  = 15 cm (vaultClearance) above the middle of the obstacle
  end   = landing spot: obstacle depth + capsule radius + 0.3 m past the near face
The clip is played to finish exactly with that move (0.3-0.7 s depending on speed).
As in make_mantle_anim.py, the root bone stays still and every control is placed at
(world position for the reference wall) - (where the motor's feet are on that frame).

Reference obstacle: the 0.9 m test wall, 0.3 m deep, near face 0.6 m in front of the start.
Other heights (0.45-1.2 m) play the same poses, so the planted hand will float above or sink into
lower or higher walls a little (fix later with hand IK in Unity).

Blender axes: forward = -Y, up = +Z, character's left = +X. 30 fps.
Run:  blender -b Zero_Point_Character_Animation.blend --python make_vault_anim.py
      It rebuilds the action and saves the .blend. Export with export_to_unity.py.
"""
import os
import sys

import bpy
from mathutils import Vector

sys.path.insert(0, os.path.dirname(bpy.data.filepath) if bpy.data.filepath else os.path.dirname(__file__))
from make_ledge_anims import build_action  # noqa: E402

WALL_H = 0.9         # reference wall height
WALL_FACE = -0.60    # near face, 0.6 m in front of the start
WALL_DEPTH = 0.30
CLEARANCE = 0.15     # PlayerMovementSettings.vaultClearance
CAPSULE_R = 0.35
F_START, F_END = 1, 21

# The motor's depth probe steps in 0.1 m and stops at the first point that is no longer on top.
_PROBED_DEPTH = 0.40
_START = Vector((0.0, 0.0, 0.0))
_MID = Vector((0.0, WALL_FACE - _PROBED_DEPTH * 0.5, WALL_H + CLEARANCE))
_END = Vector((0.0, WALL_FACE - (_PROBED_DEPTH + CAPSULE_R + 0.3), 0.0))
_CONTROL = 2.0 * _MID - 0.5 * (_START + _END)


def motor_vault(f):
    """PlayerMotor.TickTraversal (vault): quadratic Bezier through the apex, t linear in time."""
    t = (f - F_START) / (F_END - F_START)
    u = 1.0 - t
    return u * u * _START + 2.0 * u * t * _CONTROL + t * t * _END


TOP_Z = WALL_H + 0.06   # wrist height with the palm flat on top

VAULT = dict(
    name="Vault", frames=(F_START, F_END), motor=motor_vault,
    hips=[(1, (0, 0.00, 0.98)), (4, (0, -0.28, 1.00)), (7, (-0.04, -0.55, 1.08)), (10, (-0.10, -0.80, 1.15)),
          (13, (-0.08, -1.02, 1.12)), (16, (-0.03, -1.35, 0.95)), (19, (0, -1.55, 0.94)), (21, (0, -1.72, 0.98))],
    pitch=[(1, 10), (4, 20), (7, 30), (10, 20), (13, 15), (16, 15), (19, 12), (21, 10)],
    roll=[(1, 0), (4, 5), (7, 22), (10, 35), (13, 22), (16, 5), (21, 0)],      # lean onto the planted left arm
    spine=[(1, 2), (7, 3), (16, 3), (21, 2)],
    neck=[(1, -8), (7, -14), (10, -16), (13, -12), (16, -8), (21, -6)],          # eyes stay forward
    shrug=[(1, 4), (6, 10), (11, 8), (15, 4), (21, 2)],
    # Left hand: reach, plant on the middle of the top (frames 6-11), push off, back to a running swing.
    hand_l=[(1, (0.22, -0.20, 1.00)), (4, (0.18, -0.55, 1.08)), (6, (0.12, -0.74, TOP_Z)), (11, (0.12, -0.74, TOP_Z)),
            (15, (0.25, -1.05, 1.10)), (18, (0.25, -1.45, 1.05)), (21, (0.22, -1.82, 1.00))],
    hand_l_rot=[(1, (0, 70, 0)), (4, (0, 0, -60)), (6, (0, 0, -80)), (11, (0, 0, -80)), (15, (0, 40, -40)), (21, (0, 70, 0))],
    # Right hand: free arm thrown up and out for balance.
    hand_r=[(1, (-0.22, 0.15, 0.95)), (4, (-0.30, -0.10, 1.20)), (7, (-0.40, -0.55, 1.45)), (10, (-0.45, -0.85, 1.45)),
            (13, (-0.40, -1.10, 1.30)), (16, (-0.30, -1.35, 1.10)), (19, (-0.25, -1.50, 0.95)), (21, (-0.22, -1.52, 0.95))],
    hand_r_rot=[(1, (0, -70, 0)), (7, (0, -20, 40)), (13, (0, -30, 30)), (21, (0, -70, 0))],
    curl=[(1, 15), (5, 15), (6, 25), (11, 25), (14, 15), (21, 15)],
    # Right foot: knee drives up, tucks to the right over the wall, lands first.
    foot_r=[(1, (-0.10, 0.22, 0.30)), (4, (-0.10, -0.30, 0.45)), (7, (-0.32, -0.55, 0.95)), (10, (-0.45, -0.82, 1.12)),
            (12, (-0.40, -1.05, 0.85)), (14, (-0.22, -1.30, 0.40)), (16, (-0.12, -1.42, 0.105)), (19, (-0.12, -1.42, 0.105)),
            (21, (-0.10, -1.45, 0.18))],
    # Left foot: take-off foot, follows the right leg over, swings through into the next stride.
    foot_l=[(1, (0.10, -0.10, 0.105)), (3, (0.10, -0.15, 0.12)), (5, (0.06, -0.30, 0.40)), (8, (-0.18, -0.62, 1.05)),
            (10, (-0.30, -0.80, 1.10)), (12, (-0.30, -1.00, 0.95)), (15, (-0.15, -1.25, 0.55)), (18, (0.08, -1.65, 0.25)),
            (21, (0.10, -1.88, 0.105))],
    pitch_r=[(1, 30), (4, 30), (7, 20), (10, 10), (14, -10), (16, 0), (21, 20)],
    pitch_l=[(1, 0), (3, 30), (5, 40), (8, 20), (12, 10), (15, 0), (18, -10), (21, 0)],
)

if __name__ == "__main__":
    bpy.context.scene.render.fps = 30
    build_action(VAULT)
    if bpy.app.background:
        bpy.ops.wm.save_mainfile()
        print("[Zero_Point] Saved", bpy.data.filepath)
