"""Run with Blender -b ZeroPoint_Unguarded_Final/ZeroPoint_Locomotion.blend -P export_unguarded.py."""
from pathlib import Path
import sys
import bpy

here = Path(__file__).resolve().parent
sys.path.insert(0, str(here))
from export_to_unity import export_action

dest = here.parents[1] / "Assets/_Project/Art/Character/Animations"
if "--" in sys.argv:
    dest = Path(sys.argv[sys.argv.index("--") + 1]).resolve()

clips = {}
for key, direction in zip("FBLR", ("Fwd", "Bwd", "Left", "Right")):
    side = key in "LR"
    clips[f"ZP_Walk_{key}" + ("_InPlace" if side else "")] = f"Anim_Walk_{direction}"
    clips[f"ZP_Sprint_{key}"] = f"Anim_Sprint_{direction}"
    clips[f"ZP_Guard_TacSprint_{key}"] = f"Anim_Sprint_Tactical_{direction}"
    if side:
        clips[f"ZP_Walk_{key}_RM"] = f"Anim_Walk_{direction}_RM"

missing = clips.keys() - set(bpy.data.actions.keys())
if missing:
    raise ValueError(f"Missing locomotion actions: {missing}")
for source, target in clips.items():
    action = bpy.data.actions[source]
    action.name = target
    try:
        export_action(action, str(dest))
    finally:
        action.name = source
