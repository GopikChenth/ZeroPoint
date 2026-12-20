"""Run from the project root with Blender -b --factory-startup --disable-autoexec
"G:/COD Assets/Zero Point Review/Data/TPP.blend" -P SourceArt/Character/export_tpp_transitions.py
Outputs staged FBXs in Temp/TPP. Copy to ZP_Gameplay_TPP/Transitions after review.
"""
from pathlib import Path
import json
import math
import sys
import bpy
from mathutils import Quaternion, Vector

sys.dont_write_bytecode = True
library = Path('G:/COD Assets/Zero Point Review')
sys.path.insert(0, str(library/'Data'))
import motion

scene = bpy.context.scene
source = scene.objects['Review Rig']
rows = json.loads((library/'Data/TPP Gameplay.json').read_text())
raw = {r[0]: r for r in json.loads((library/'Data/TPP.json').read_text())}
output = Path('Temp/TPP').resolve()
output.mkdir(parents=True, exist_ok=True)
rig = source.copy()
rig.data = source.data.copy()
rig.animation_data_clear()
scene.collection.objects.link(rig)
rig.name = 'Armature'
bpy.context.view_layer.objects.active = rig
for p in rig.pose.bones:
    for c in list(p.constraints):
        p.constraints.remove(c)
bpy.ops.object.mode_set(mode='EDIT')
for b in list(rig.data.edit_bones):
    if b.name.startswith(('CTRL_', 'MCH_')):
        rig.data.edit_bones.remove(b)
bpy.ops.object.mode_set(mode='OBJECT')
bones = rig.pose.bones
for p in bones:
    p.rotation_mode = 'QUATERNION'
    p.matrix_basis.identity()
rest = {b.name: (b.parent.matrix_local.inverted() @ b.matrix_local if b.parent else b.matrix_local)
        for b in rig.data.bones}
arms = [k for k in rest if any(k.startswith(s) for s in
        ('clavicle','upperarm','lowerarm','hand','thumb','index','middle','ring','pinky'))]
fingers = [k for k in arms if '_0' in k]

def read_pose(obj):
    mats = {k: obj.pose.bones[k].matrix.copy() for k in rest}
    pose = {}
    for k, base in rest.items():
        parent = bones[k].parent
        local = mats[parent.name].inverted() @ mats[k] if parent else mats[k]
        relative = base.inverted() @ local
        pose[k] = relative.to_quaternion()
        if k in ('root','pelvis'):
            pose[k+'!'] = relative.translation
    return pose

def take(key):
    if isinstance(key, int) or key in raw:
        row = rows[key-1] if isinstance(key,int) else raw[key]
        motion.assign(scene, row, 'Source')
        obj, end = source, row[4]
    else:
        folder = 'Unity TPP Unarmed' if key.startswith('Loco_') else 'Unity TPP Gameplay Picks'
        path, = (library/folder).rglob('Anim_ZP_TPP_'+key+'_001.fbx')
        bpy.ops.import_scene.fbx(filepath=str(path), anim_offset=0, ignore_leaf_bones=False)
        obj = next(o for o in bpy.context.selected_objects if o.type=='ARMATURE')
        end = round(obj.animation_data.action.frame_range.y)
    poses = []
    for i in range(end+1):
        scene.frame_set(i)
        poses.append(read_pose(obj))
    if obj != source:
        bpy.data.objects.remove(obj, do_unlink=True)
    return poses

def smooth(t):
    t = min(max(t,0),1)
    return t*t*(3-2*t)

def mix(a,b,t,keys=None):
    p = a.copy()
    for k in keys or a:
        p[k] = a[k].lerp(b[k],t) if k.endswith('!') else a[k].slerp(b[k],t)
    return p

def clear_floor(pose, include_hands):
    # Check the articulated pose after interpolation, including the toe tips.
    world = {}
    lift = 0
    for k,base in rest.items():
        parent = bones[k].parent
        delta = pose[k].to_matrix().to_4x4()
        if k+'!' in pose:
            delta.translation = pose[k+'!']
        mat = base @ delta
        world[k] = world[parent.name] @ mat if parent else mat
        floor = .088 if k.startswith('foot_') else .018 if k.startswith('ball_') else None
        if include_hands and k in arms:
            floor = .04 if k.startswith(('lowerarm','hand')) else .014
        if floor is not None:
            lift = max(lift,floor-world[k].translation.z)
    pose = pose.copy()
    pose['pelvis!'] = pose['pelvis!'] + rest['pelvis'].to_quaternion().inverted() @ Vector((0,0,lift))
    return pose

def save(name,frames,travel=False):
    if name.startswith(('Start_','Stop_','Reverse_')) or 'Crouch' in name:
        frames = [clear_floor(p,'Crouch' in name) for p in frames]
    name = 'Anim_ZP_TPP_'+name+'_001'
    act = bpy.data.actions.new(name)
    slot = act.slots.new('OBJECT',rig.name)
    bag = act.layers.new('Motion').strips.new(type='KEYFRAME').channelbags.new(slot)
    for k in frames[0]:
        samples = [p[k].copy() for p in frames]
        if not travel and k.startswith('root'):
            samples = [Vector() if k.endswith('!') else Quaternion()]
        elif not k.endswith('!'):
            for a,b in zip(samples,samples[1:]):
                if a.dot(b)<0:
                    b.negate()
        path = 'pose.bones["'+k.rstrip('!')+'"].'+('location' if k.endswith('!') else 'rotation_quaternion')
        for index,values in enumerate(zip(*samples)):
            motion.key(bag,path,index,range(len(values)),values)
    ad = rig.animation_data_create()
    ad.action = act
    ad.action_slot = slot
    scene.render.fps = 30
    scene.frame_start,scene.frame_end = 0,len(frames)-1
    scene.frame_set(0)
    bpy.ops.object.select_all(action='DESELECT')
    rig.select_set(True)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.export_scene.fbx(filepath=str(output/(name+'.fbx')), use_selection=True,
        object_types={'ARMATURE'}, apply_scale_options='FBX_SCALE_ALL', add_leaf_bones=False,
        bake_anim_use_all_actions=False, bake_anim_use_nla_strips=False, bake_anim_simplify_factor=0)

# Relax the fingers using an open-handed walk while retaining the long weight shift.
walk = take('2ae992a4f904f989')
idle = [mix(p,walk[0],1,fingers) for p in take('6858bf6786154a19')[:241]]
idle[-1] = idle[0]
save('FreeIdle',idle)
resting = idle[0]
# 1399 has a lower palm plant than 1377, but the same horizontal travel.
vault = take(1399)
free = take('Vault_Unarmed_RM')
for i,p in enumerate(vault):
    counter = free[round(i*21/17)]
    vault[i] = mix(p,counter,1,[k for k in arms if k.endswith('_r')]+fingers)
vault[-1] = mix(vault[-1],free[-1],1,arms)
save('RailVault',vault,True)

# Reach from the jumping take, catch with both hands, then load the shoulders.
hang = take('39716b4a2812ed1e')
reach = take('4e90a79debc2cd65')
catch = []
for i in range(13):
    p = reach[i]
    p = mix(p,hang[0],smooth((i-1)/7),arms)
    p = mix(p,hang[0],smooth((i-4)/8))
    p['pelvis!'] = p['pelvis!'] + rest['pelvis'].to_quaternion().inverted() @ Vector((0,0,-.065*math.sin(math.pi*max(0,i-6)/6)))
    catch.append(p)
save('LedgeCatch',catch)

# Exclude the final reset key on non-looping source actions.
down,up = take(1971)[:23],take(1376)[:22]
land = take(2050)[11:29]
for group,prefix in [('Unarmed',None),('Rifle','ARMike4'),('Pistol','PistolParis30')]:
    ready = take(prefix+'_StandIdle')[0] if prefix else resting
    crouch = take(prefix+'_CrouchIdle' if prefix else 'Loco_CrouchIdle_Unarmed_Adapted_InPlace')[0]
    prone = take(prefix+'_ProneIdle' if prefix else 'Loco_StandToProne_Fwd_Unarmed_Adapted_RM')[-1]
    for key,seq,a,b in [('CrouchToProne',down,crouch,prone),('ProneToCrouch',up,prone,crouch)]:
        frames = []
        for i,pose in enumerate(seq):
            t = i/(len(seq)-1)
            p = mix(pose,mix(a,b,smooth(t)),1,arms)
            p = mix(mix(a,p,smooth(t*4)),b,smooth((t-.72)/.28))
            if key=='CrouchToProne':
                # The descent slams through the ground after the knee plant.
                # Brace through the corresponding ascent poses during compression.
                brace = mix(up[round((1-t)*(len(up)-1))],mix(a,b,smooth(t)),1,arms)
                p = mix(p,brace,smooth((t-.28)/.27)*smooth((1-t)/.26))
            frames.append(p)
        save(group+'_'+key,frames)
    impact = []
    for i,pose in enumerate(land):
        t = i/(len(land)-1)
        p = mix(pose,ready,1 if prefix else .28,arms)
        # Deeper compression and a delayed return to neutral.
        p['spine_01'] = Quaternion((1,0,0),.19*math.sin(math.pi*t)) @ p['spine_01']
        impact.append(mix(p,ready,smooth((t-.57)/.43)))
    save(group+'_HardLand',impact)

# Feet-only overrides. Author a load, plant and push-off in each cardinal direction.
start = take(1994)[:9]
brake = take('79b7c5c0c8489c91')[:19]
directions = ['Fwd','R','Back','L']
loops = [take('Loco_Run_'+d+'_Unarmed_Blend_InPlace') for d in directions]
for j,d in enumerate(directions):
    run = loops[j]
    back = loops[(j+2)%4]
    launch,stop,pivot = [],[],[]
    for i in range(13):
        t = i/12
        load = math.sin(math.pi*t)
        p = mix(resting,run[i//2+1],smooth(t*1.2))
        q = mix(run[i//2+1],resting,smooth(t))
        p = mix(p,start[round(t*8)],load*(.8 if j==0 else .15))
        q = mix(q,brake[round(t*18)],load*(.65 if j==2 else .16))
        r = mix(run[i//2+1],back[i//2+9],smooth((t-.28)/.44))
        r = mix(r,brake[6],load*.29)
        for frame,amt in [(p,.025),(q,-.045),(r,-.075)]:
            angle = math.pi*j/2
            shift = Vector((-math.sin(angle)*amt,-math.cos(angle)*amt,0))*load
            frame['pelvis!'] += rest['pelvis'].to_quaternion().inverted() @ shift
        launch.append(p)
        stop.append(q)
        pivot.append(r)
    for name,seq in [('Start',launch),('Stop',stop),('Reverse',pivot)]:
        save(name+'_'+d,seq)
for side in ('Left','Right'):
    step = take('ARMike4_Turn90'+side+'_RM')
    # Two weight transfers without an idle pause. Capsule applies the world yaw.
    save('Pivot180'+side,step[:18]+step[5:])

# Transfer Akita manipulation relative to the neutral long-gun grip.
for action,index in [('Reload',4565),('ReloadEmpty',6476),('ReloadFast',9826),
                     ('ReloadEmptyFast',7949),('RaiseFirst',7369)]:
    seq = take(index)[:-1]
    ref = take('ARMike4_'+action+'_Upper')
    out = []
    for i,p in enumerate(seq):
        t = i/(len(seq)-1)
        base = ref[round(t*(len(ref)-1))]
        frame = base.copy()
        for k in arms:
            delta = seq[0][k].inverted() @ p[k]
            frame[k] = base[k].slerp(ref[0][k] @ delta, .63*smooth((1-t)*6))
        out.append(frame)
    save('Akita_'+action,out)


