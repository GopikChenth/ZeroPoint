"""
Zero_Point - export the current animation to Unity.

How to use (inside Blender):
  1. Animate with the CTRL_ controls. Name your action in the Action Editor (e.g. "Reload_Rifle").
  2. Open this script in the Text Editor and press Run Script (Alt+P).
  3. It bakes the animation onto the clean game skeleton (no control bones) and writes
     Assets/_Project/Art/Character/Animations/Anim_<ActionName>.fbx
  4. In Unity run Zero_Point > Setup Character Movement (All) (or ask Claude) to import it.

Set EXPORT_ALL = True to export every action in the file at once.
"""
import os
import re
import bpy

ARMATURE = "Armature"
EXPORT_DIR = "//../../Assets/_Project/Art/Character/Animations"  # relative to SourceArt/Character/<this>.blend
EXPORT_ALL = False


def clean_name(action_name):
    name = re.sub(r"[^A-Za-z0-9_]+", "_", action_name).strip("_") or "Animation"
    return name if name.startswith("Anim_") else "Anim_" + name


def export_action(action, out_dir):
    scene = bpy.context.scene
    src = bpy.data.objects[ARMATURE]
    prev_mode = src.mode
    if bpy.context.object and bpy.context.object.mode != 'OBJECT':
        bpy.ops.object.mode_set(mode='OBJECT')

    prev_action = src.animation_data.action
    src.animation_data.action = action
    start, end = (int(round(v)) for v in action.frame_range)

    # Work on a copy so the animator rig is never touched.
    dup = src.copy()
    dup.data = src.data.copy()
    scene.collection.objects.link(dup)
    src_name = src.name
    src.name = src_name + "_RIG_TMP"
    dup.name = ARMATURE  # Unity expects the same root name as the character

    for o in bpy.context.view_layer.objects:
        o.select_set(False)
    dup.select_set(True)
    bpy.context.view_layer.objects.active = dup
    bpy.ops.object.mode_set(mode='POSE')
    for p in dup.pose.bones:
        keep = not p.name.startswith(("CTRL_", "MCH_"))
        if hasattr(p, "select"):          # Blender 5+
            p.select = keep
        else:                             # Blender 4.x
            p.bone.select = keep

    bpy.ops.nla.bake(frame_start=start, frame_end=end, step=1, only_selected=True,
                     visual_keying=True, clear_constraints=True, clear_parents=False,
                     use_current_action=False, clean_curves=False, bake_types={'POSE'})
    baked = dup.animation_data.action

    if dup.animation_data:
        for d in list(dup.animation_data.drivers):
            dup.animation_data.drivers.remove(d)
    for p in dup.pose.bones:
        for c in list(p.constraints):
            p.constraints.remove(c)

    bpy.ops.object.mode_set(mode='EDIT')
    for eb in list(dup.data.edit_bones):
        if eb.name.startswith(("CTRL_", "MCH_")):
            dup.data.edit_bones.remove(eb)
    bpy.ops.object.mode_set(mode='OBJECT')

    os.makedirs(out_dir, exist_ok=True)
    path = os.path.join(out_dir, clean_name(action.name) + ".fbx")
    # The FBX exporter samples the *scene* frame range, so match it to this action while exporting.
    prev_range = (scene.frame_start, scene.frame_end)
    scene.frame_start, scene.frame_end = start, end
    bpy.ops.export_scene.fbx(
        filepath=path, use_selection=True, object_types={'ARMATURE'},
        apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL',
        axis_forward='-Z', axis_up='Y',
        add_leaf_bones=False, primary_bone_axis='Y', secondary_bone_axis='X',
        armature_nodetype='NULL', use_armature_deform_only=False,
        bake_anim=True, bake_anim_use_all_actions=False, bake_anim_use_nla_strips=False,
        bake_anim_force_startend_keying=True, bake_anim_step=1.0, bake_anim_simplify_factor=0.0,
    )

    # Clean up and restore.
    scene.frame_start, scene.frame_end = prev_range
    arm_data = dup.data
    bpy.data.objects.remove(dup, do_unlink=True)
    bpy.data.armatures.remove(arm_data)
    if baked and baked.users == 0:
        bpy.data.actions.remove(baked)
    src.name = src_name
    src.animation_data.action = prev_action
    for o in bpy.context.view_layer.objects:
        o.select_set(o == src)
    bpy.context.view_layer.objects.active = src
    if prev_mode == 'POSE':
        bpy.ops.object.mode_set(mode='POSE')
    print(f"[Zero_Point] Exported '{action.name}' (frames {start}-{end}) -> {path}")
    return path


def main():
    out_dir = bpy.path.abspath(EXPORT_DIR)
    src = bpy.data.objects[ARMATURE]
    if EXPORT_ALL:
        actions = [a for a in bpy.data.actions if a.users > 0 or a.use_fake_user]
    else:
        if not src.animation_data or not src.animation_data.action:
            raise RuntimeError("The Armature has no active action. Pick one in the Action Editor.")
        actions = [src.animation_data.action]
    for a in actions:
        export_action(a, out_dir)


if __name__ == "__main__":
    main()
