import bpy,math,numpy as np
from pathlib import Path
from mathutils import Matrix
out=Path(__file__).resolve().parent.parent
base=out.parent
master=out/'ZeroPoint_Locomotion.blend'
walk=base/'ZeroPoint_Phase1_v3_6/ZeroPoint_Locomotion.blend'
side=base/'ZeroPoint_Phase1_v3_7/Left.blend'
run=base/'ZeroPoint_Phase1_v4_1/ZeroPoint_Guard.blend'
natural=base/'ZeroPoint_Phase1_v3_2/ZeroPoint_Locomotion.blend'
a=bpy.data.objects['Armature']
sc=bpy.context.scene
a.animation_data.action=None
for ac in list(bpy.data.actions):
    if not ac.name.startswith('ZP_Walk_'):bpy.data.actions.remove(ac)
sources={ac.name:(walk,ac.name) for ac in bpy.data.actions}
for path,token in [(side,'SideStep'),(run,'TacSprint'),(natural,'ZP_Sprint_')]:
    with bpy.data.libraries.load(str(path),link=False) as (src,dst):
        dst.actions=[k for k in src.actions if token in k]
    for ac in dst.actions:sources[ac.name]=(path,ac.name)
assert len(sources)==14
for d in 'LR':
    k='ZP_Walk_'+d
    new=k+'_InPlace'
    bpy.data.actions[k].name=new
    sources[new]=sources.pop(k)
    k='ZP_SideStep_'+d+'_RM'
    new='ZP_Walk_'+d+'_RM'
    bpy.data.actions[k].name=new
    sources[new]=sources.pop(k)
notes=bpy.data.texts.new('Locomotion guide')
notes.write('ZERO POINT    /    60 FPS\n\nSelect Armature and choose an action in the Action Editor.\nSet the timeline end to the listed frame for continuous playback.\nThe last keyed frame repeats the first pose for in-place clips.\nRM walks travel 2.04 metres in three cycles and reset on replay.\nF forward    B backward    L left    R right\n\n')
for ac in bpy.data.actions:
    ac.use_fake_user=True
    a.animation_data.action=ac
    end=int(ac.frame_range[1])
    moving=ac.name.endswith('_RM')
    if not moving:
        root=a.pose.bones['root']
        root.location=(0,0,0)
        for f in (1,end):root.keyframe_insert('location',frame=f)
    ac['playback_end']=end if moving else end-1
    ac['root_motion']=moving
    notes.write(f"{ac.name:32}  1 - {ac['playback_end']}\n")
a.animation_data.action=bpy.data.actions['ZP_Sprint_F']
sc.frame_start=1
sc.frame_end=40
sc.use_preview_range=False
sc.frame_set(1)
bpy.ops.object.select_all(action='DESELECT')
a.select_set(True)
bpy.context.view_layer.objects.active=a
for ar in bpy.context.screen.areas:
    if ar.type=='DOPESHEET_EDITOR':
        ar.spaces.active.mode='ACTION'
    if ar.type=='VIEW_3D':
        sp=ar.spaces.active
        sp.overlay.show_overlays=False
        sp.region_3d.view_perspective='ORTHO'
        sp.region_3d.view_rotation=(Matrix.Rotation(math.radians(52),3,'Z')@Matrix.Rotation(math.radians(85),3,'X')).to_quaternion()
        sp.region_3d.view_location=(0,0,.88)
        sp.region_3d.view_distance=3.45
bpy.context.preferences.filepaths.save_version=1
bpy.ops.wm.save_as_mainfile(filepath=str(master),compress=True)
def read(path):
    bpy.ops.wm.open_mainfile(filepath=str(path),load_ui=False,use_scripts=False)
    obj=bpy.data.objects['Armature']
    data={}
    for name,(origin,old) in sources.items():
        if path!=master and path!=origin:continue
        ac=bpy.data.actions[name if path==master else old]
        obj.animation_data.action=ac
        frames=[]
        for f in range(1,int(ac.frame_range[1])+1):
            bpy.context.scene.frame_set(f)
            frames.append(np.array([b.matrix for b in obj.pose.bones if b.bone.use_deform]))
        data[name]=np.stack(frames)
    return data
refs={}
for path in (walk,side,run,natural):refs.update(read(path))
saved=read(master)
for name,x in saved.items():
    err=np.abs(x-refs[name]).max()
    print(name,len(x),err,flush=True)
    assert err<.00001
print('Verified',len(saved),'actions and',sum(len(x) for x in saved.values()),'frames')


