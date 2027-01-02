using UnityEngine;
using System;
using System.Collections;
using System.Linq;
namespace ZeroPoint.ThirdPerson {
[System.Serializable]
public class ThirdPersonItem {
    public string label;
    public GameObject visual;
    public Animator animator;
    public AudioClip shot, reload, empty;
    public int capacity=30, ammo=30, reserve=90, rays=1;
    public float interval=.1f, range=50, spread=2, points=30, reloadTime=2, kick=1, tip=.7f;
    public bool automatic;
    [Tooltip("Metres per second. Set to zero for hitscan."),Min(0)] public float muzzleSpeed=420;
    [Min(0)] public float bulletGravity=9.81f;
    [Tooltip("Successive shots in a burst. X is lateral deflection, Y is rise.")]
    public Vector2[] recoilPattern;
    [Header("Sprint-to-Fire & Tac Sprint")]
    [Min(0)] public float sprintToFire=.21f;
    [Min(0)] public float tacSprintToFire=.31f;
    [Min(.1f)] public float tacSprintSpeedMultiplier=1f;
    [Min(.1f)] public float tacSprintDurationMultiplier=1f;
    [Header("Grip adjustments in model space")]
    public Vector3 localOffset, rotation;
    public Vector3 supportOffset, supportRotation;
    public Quaternion handToModel = Quaternion.identity;
}
[RequireComponent(typeof(AudioSource))]
public sealed class ThirdPersonCombat:MonoBehaviour {
    public ThirdPersonItem[] items;
    public Animator body;
    public Transform hand;
    public LayerMask targets=Physics.DefaultRaycastLayers;
    public bool autoReload=true;
    public bool isLocalPlayer=true;
    public bool authoritativeDamage=true;
    public bool suppressEffects;
    public uint ownerId;
    public Transform ownerRoot;
    public uint lastTick;
    public event Action<ThirdPersonShotEvent> OnShotFired;
    public event Action<ThirdPersonHitEvent> OnHit;
    uint rngState=1u;
    readonly RaycastHit[] hitBuffer=new RaycastHit[16];
    public static uint HashSeed(uint owner, uint tick, int shot){
        uint x=owner*747796405u + tick*2891336453u + (uint)shot*277803737u + 1u;
        x=(x^(x>>16))*2246822519u;
        x=(x^(x>>13))*3266489917u;
        return (x^(x>>16)) | 1u;
    }
    static float NextUnit(ref uint state){
        if(state==0)state=1u;
        state^=state<<13; state^=state>>17; state^=state<<5;
        return (state & 0x00FFFFFFu)/16777216f;
    }
    public static Vector2 DeterministicSpreadDisk(ref uint state){
        float r=Mathf.Sqrt(NextUnit(ref state));
        float a=NextUnit(ref state)*(Mathf.PI*2f);
        return new Vector2(Mathf.Cos(a)*r,Mathf.Sin(a)*r);
    }
    Transform SelfRoot => ownerRoot ? ownerRoot : (transform.parent ? transform.parent : transform);
    bool IsSelf(Collider c) => c && c.transform.IsChildOf(SelfRoot);
    bool RaycastSkipSelf(Vector3 origin, Vector3 dir, float dist, out RaycastHit closest){
        closest=default;
        int n=Physics.RaycastNonAlloc(origin,dir,hitBuffer,dist,targets,QueryTriggerInteraction.Ignore);
        float best=float.PositiveInfinity;
        bool found=false;
        for(int i=0;i<n;i++){
            var h=hitBuffer[i];
            if(IsSelf(h.collider) || h.distance>=best)continue;
            best=h.distance; closest=h; found=true;
        }
        return found;
    }
    bool SphereCastSkipSelf(Vector3 origin, float radius, Vector3 dir, float dist, out RaycastHit closest){
        closest=default;
        int n=Physics.SphereCastNonAlloc(origin,radius,dir,hitBuffer,dist,targets,QueryTriggerInteraction.Ignore);
        float best=float.PositiveInfinity;
        bool found=false;
        for(int i=0;i<n;i++){
            var h=hitBuffer[i];
            if(IsSelf(h.collider) || h.distance>=best)continue;
            best=h.distance; closest=h; found=true;
        }
        return found;
    }
    void ApplyHitDamage(RaycastHit hit, float damage, Vector3 direction){
        if(suppressEffects)return;
        OnHit?.Invoke(new ThirdPersonHitEvent{
            attackerId=ownerId, tick=lastTick, damage=damage,
            point=hit.point, normal=hit.normal, direction=direction, collider=hit.collider
        });
        if(!authoritativeDamage)return;
        var dmg=hit.collider.GetComponentInParent<IThirdPersonDamageable>();
        if(dmg!=null){
            dmg.ApplyDamage(damage,ownerId,hit.point,direction*push);
            marker=clock+.14f;
            return;
        }
        var target=hit.collider.GetComponentInParent<ThirdPersonTarget>();
        if(target){target.Apply(damage);marker=clock+.14f;}
        if(hit.rigidbody && !hit.rigidbody.isKinematic)
            hit.rigidbody.AddForceAtPosition(direction*push,hit.point,ForceMode.Impulse);
    }
    public float push=1.8f;
    public Material effects;
    public int current;
    public float Kick {get;private set;}
    public float SideKick {get;private set;}
    [Range(0,2)] public float swayAmount=.55f;
    [Range(0,1)] public float horizontalRecoil=.28f;
    Vector2 sway, swayVelocity;
    float stridePhase, motionWeight, roll;
    bool padHelp;
    int burst;
    float lastShot=-10, clock;
    public bool KnifeEquipped=>current==items.Length+1;
    public string Body=>KnifeEquipped?"Knife":current>=items.Length?"Unarmed":items[current].label=="Pistol"?"Pistol":"Rifle";
    string Weapon=>KnifeEquipped?"Knife":current>=items.Length?"Unarmed":items[current].label;
    public float SprintToFireDelay=>current>=items.Length?0:items[current].sprintToFire;
    public float TacSprintToFireDelay=>current>=items.Length?0:items[current].tacSprintToFire;
    public float TacSprintSpeedMultiplier=>current>=items.Length?1f:Mathf.Max(.1f,items[current].tacSprintSpeedMultiplier);
    public float TacSprintDurationMultiplier=>current>=items.Length?1f:Mathf.Max(.1f,items[current].tacSprintDurationMultiplier);
    public ThirdPersonCombatState CaptureState(){
        var s=new ThirdPersonCombatState{
            current=current,shots=shots,burst=burst,rngState=rngState,clock=clock,next=next,finish=finish,
            upperEnd=upperEnd,meleeEnd=meleeEnd,contactAt=contactAt,gestureUntil=gestureUntil,
            fireUntil=fireUntil,lastShot=lastShot,aimWeight=aimWeight,tacWeight=tacWeight,
            holdWeight=holdWeight,kick=Kick,sideKick=SideKick,stowed=stowed,drawPending=drawPending
        };
        if(items!=null){
            if(items.Length>0){ s.ammo0=items[0].ammo; s.reserve0=items[0].reserve; }
            if(items.Length>1){ s.ammo1=items[1].ammo; s.reserve1=items[1].reserve; }
            if(items.Length>2){ s.ammo2=items[2].ammo; s.reserve2=items[2].reserve; }
        }
        if(raised!=null){
            for(int i=0;i<raised.Length && i<32;i++)
                if(raised[i]) s.raisedMask |= 1u<<i;
        }
        return s;
    }
    public void RestoreState(in ThirdPersonCombatState s){
        current=Mathf.Clamp(s.current,0,items!=null?items.Length+1:0);
        if(items!=null){
            if(items.Length>0){ items[0].ammo=s.ammo0; items[0].reserve=s.reserve0; }
            if(items.Length>1){ items[1].ammo=s.ammo1; items[1].reserve=s.reserve1; }
            if(items.Length>2){ items[2].ammo=s.ammo2; items[2].reserve=s.reserve2; }
            for(int j=0;j<items.Length;j++)
                if(items[j].visual)items[j].visual.SetActive(j==current && !s.stowed);
        }
        if(raised!=null){
            for(int i=0;i<raised.Length && i<32;i++)
                raised[i]=(s.raisedMask & (1u<<i))!=0;
        }
        shots=s.shots;burst=s.burst;rngState=s.rngState==0?1u:s.rngState;clock=s.clock;next=s.next;finish=s.finish;
        upperEnd=s.upperEnd;meleeEnd=s.meleeEnd;contactAt=s.contactAt;gestureUntil=s.gestureUntil;
        fireUntil=s.fireUntil;lastShot=s.lastShot;aimWeight=s.aimWeight;tacWeight=s.tacWeight;
        holdWeight=s.holdWeight;Kick=s.kick;SideKick=s.sideKick;stowed=s.stowed;drawPending=s.drawPending;
        SyncKnife();
    }
    public bool Reloading=>finish>0;
    public bool UpperBusy=>Reloading || clock<upperEnd;
    public bool MeleeActive=>clock<meleeEnd;
    internal float MeleeElapsed => MeleeActive ? .88f - (meleeEnd-clock) : -1f;
    internal bool Inspecting => clock<gestureUntil && inspecting;
    bool inspecting;
    float meleeEnd, contactAt;

    bool[] raised;
    bool wasAiming, drawPending;
    float gestureUntil;
    void Gesture(string action,float seconds){
        inspecting=action=="Inspect";
        body.CrossFadeInFixedTime("Upper."+Weapon+"_"+action,.055f,1,0);
        upperEnd=clock+seconds;
        gestureUntil=upperEnd;
    }
    void WeaponAction(ThirdPersonInput input, Camera cam,bool prone,bool crouched){
        if((input.melee || (current>=items.Length && input.pressed)) && !MeleeActive && !Reloading && clock>=next){
            bool lowStrike=prone && current>=items.Length;
            upperEnd=meleeEnd=clock+(lowStrike?.90f:.88f);
            contactAt=clock+(lowStrike?.38f:.30f);
            next=clock+.20f;
            gestureUntil=fireUntil=0;
            if(lowStrike && KnifeEquipped)upperEnd=0; // The base layer owns the full prone strike.
            else body.CrossFadeInFixedTime(lowStrike?"Upper.Unarmed_ProneStrike":"Upper."+Weapon+"_Melee",.055f,1,0);
        }
        if(contactAt<=0 || clock<contactAt)return;
        contactAt=0;
        var origin=body.transform.position+Vector3.up*(prone?.33f:crouched?.82f:1.1f);
        if(SphereCastSkipSelf(origin,.24f,cam.transform.forward,1.18f,out var hit))
            ApplyHitDamage(hit,45,cam.transform.forward);
    }
    public int shots {get;private set;}
    float next,finish,marker,upperEnd,aimWeight,tacWeight,fireUntil,holdWeight;
    AudioSource audioOut;
    ArmChain rightArm, leftArm;

    // Left wrist transforms in prop space, sampled from the character's neutral
    // hip-fire takes. The shotgun shares the rifle's two-handed animation.
    static readonly Vector3 RifleSupport = new Vector3(-.0588f,.0529f,.3172f);
    static readonly Vector3 PistolSupport = new Vector3(-.0698f,.0041f,.0535f);
    static readonly Quaternion RifleWrist = new Quaternion(.60543f,.50209f,.60936f,.10024f).normalized;
    static readonly Quaternion PistolWrist = new Quaternion(.64947f,.59397f,.33331f,.33807f).normalized;
    internal static Vector3 SupportPosition(ThirdPersonItem item) =>
        (item.label=="Pistol" ? PistolSupport : RifleSupport)+item.supportOffset;
    // Transform authored wrist poses into the native skeleton bind axes.
    internal static readonly Quaternion LeftBasis = new Quaternion(.642726f,-.093435f,.129571f,.749256f).normalized;
    internal static readonly Quaternion RightBasis = new Quaternion(.093485f,.642746f,-.749231f,.129583f).normalized;
    internal static Quaternion SupportRotation(ThirdPersonItem item) =>
        (item.label=="Pistol" ? PistolWrist : RifleWrist)*LeftBasis*Quaternion.Euler(item.supportRotation);

    bool BindArms(){
        if(!rightArm.IsValid || !leftArm.IsValid){
            rightArm=new ArmChain(MannyRig.Find(body.transform, "clavicle_r"),"r");
            leftArm=new ArmChain(MannyRig.Find(body.transform, "clavicle_l"),"l");
            neck=MannyRig.Find(body.transform, "neck_01");
            head=neck ? MannyRig.Find(neck, "head") : null;
            if(leftArm.IsValid && rightArm.IsValid){
                leftGrip=new GripFingers(leftArm.Wrist,"l");
                rightGrip=new GripFingers(rightArm.Wrist,"r");
            }
        }
        return rightArm.IsValid && leftArm.IsValid;
    }

    Transform neck,head;
    GripFingers leftGrip,rightGrip;
    // Local joint rotations sampled from the relaxed weapon holds. The crawl
    // uses open palms, so blend the fingers as well as the wrist into the grip.
    sealed class GripFingers {
        readonly Transform[] joints;
        public GripFingers(Transform wrist,string side){
            joints=MannyRig.FingerJoints(wrist,side).ToArray();
        }
        public void Close(Quaternion[] pose,float weight){
            if(pose==null || pose.Length!=joints.Length)return;
            for(int i=0;i<joints.Length;i++){
                var joint=joints[i];
                if(joint)joint.localRotation=Quaternion.Slerp(joint.localRotation,pose[i],weight);
            }
        }
    }
    [HideInInspector] public Quaternion[] supportLong, supportPistol, triggerLong;

    // The prone clips brace on the elbows with the wrists facing across
    // the chest. Build the weapon pose from the shoulders and aim ray first.
    void PoseProne(ThirdPersonItem item, Camera cam, Vector3 center, bool firing,
        ref Vector3 pos, ref Quaternion pose){
        bool pistol=item.label=="Pistol";
        var right=rightArm.Wrist.parent.parent;
        var left=leftArm.Wrist.parent.parent;
        var chest=(right.position+left.position)*.5f;
        var up=Vector3.up;
        var forward=Vector3.ProjectOnPlane(cam.transform.forward,up).normalized;
        var across=Vector3.Cross(up,forward);
        float aim=Mathf.SmoothStep(0,1,aimWeight);
        float weight=Mathf.SmoothStep(0,1,holdWeight);
        float kick=firing ? 0 : Mathf.Exp(-Mathf.Max(0,clock-lastShot)*19)*Mathf.Min(Kick,2);
        float reload=Reloading ? Mathf.Clamp01(1-(finish-clock)/item.reloadTime) : 0;
        float handle=Mathf.SmoothStep(0,1,reload*6)*Mathf.SmoothStep(0,1,(1-reload)*6);
        float inspect=Inspecting ? Mathf.SmoothStep(0,1,Mathf.Min(gestureUntil-clock,
            (pistol?6.667f:2.5f)-(gestureUntil-clock))*5) : 0;
        if(neck){
            var look=Quaternion.FromToRotation(body.transform.forward,cam.transform.forward);
            neck.rotation=Quaternion.RotateTowards(Quaternion.identity,look,weight*(35+14*aim))*neck.rotation;
        }
        var anchor=chest+across*Mathf.Lerp(.165f,.115f,aim)
            +up*(Mathf.Lerp(-.105f,-.047f,aim)+.024f*handle)
            +forward*(pistol?.385f:.229f);
        anchor-=forward*(.022f*kick+.055f*handle);
        anchor.y=Mathf.Max(anchor.y,transform.position.y+.215f);
        var correction=Quaternion.Euler(item.rotation);
        var offset=item.localOffset;
        var support=SupportPosition(item)+(pistol?Vector3.zero:Vector3.up*.026f);
        // Follow the magazine with the support hand and return to the fore-end.
        var reach=Vector3.Lerp(support,new Vector3(-.055f,-.08f,pistol?-.065f:.058f),handle);
        var pivot=anchor;
        var rotation=cam.transform.rotation;
        var level=Quaternion.LookRotation(forward,up);
        var ready=Quaternion.Euler(7,-5,0);
        // Close ground hits can be beside or behind the muzzle in shoulder view.
        // Fade out parallax there and keep the stock on the firing shoulder.
        // Looking around at rest must not steer the gun toward the floor.
        var headCenter=head ? head.position+up*.09f : chest;
        for(int pass=0;pass<4;pass++){
            var ray=center-pivot;
            float distance=Vector3.Dot(ray,forward);
            var direction=Vector3.Lerp(cam.transform.forward,ray.normalized,
                Mathf.SmoothStep(0,1,Mathf.InverseLerp(.35f,1.65f,distance)));
            float yaw=Mathf.Atan2(Vector3.Dot(direction,across),Vector3.Dot(direction,forward))*Mathf.Rad2Deg;
            float pitch=-Mathf.Asin(Mathf.Clamp(direction.normalized.y,-1,1))*Mathf.Rad2Deg;
            var sight=Quaternion.Euler(Mathf.Clamp(pitch,-55,pistol?55:26),Mathf.Clamp(yaw,-14,14),0);
            rotation=level*Quaternion.Slerp(ready,sight,aim)*Quaternion.Euler(
                -1.8f*kick-12*handle,15*inspect,-28*handle-32*inspect);
            rotation=ClearFloor(rotation,pivot.y-transform.position.y,item.tip)*correction;
            var grip=rotation*offset;
            var fore=rotation*reach;
            pivot=leftArm.ClampReach(pivot+fore)-fore;
            pivot=rightArm.ClampReach(pivot-grip)+grip;
            if(!pistol && head){
                // Keep the full stock line outside the head as the neck and
                // shoulders shift independently during the crawl.
                var side=rotation*Vector3.right;
                float gap=Vector3.Dot(pivot-headCenter,side);
                if(gap<.15f)pivot+=side*(.15f-gap);
            }
        }
        pose=Quaternion.Slerp(pose,rotation,weight);
        pos=Vector3.Lerp(pos,pivot,weight);
        // Bias the elbows down and out, even when the crawl changes leading arm.
        void Plant(ArmChain arm, float side, Vector3 target, Quaternion wrist){
            var elbow=arm.Wrist.parent;
            var pole=across*(side*.52f)-up+forward*.18f;
            var swing=Quaternion.FromToRotation(elbow.position-elbow.parent.position,pole);
            arm.Swing(Quaternion.Slerp(Quaternion.identity,swing,weight));
            arm.Place(target,wrist);
        }
        var supportTarget=Vector3.Lerp(leftArm.Wrist.position,pos+pose*reach,weight);
        var supportRotation=Quaternion.Slerp(leftArm.Wrist.rotation,pose*SupportRotation(item),weight);
        Plant(rightArm,1,pos-pose*offset,pose*Quaternion.Inverse(item.handToModel*correction));
        pos=hand.position+pose*offset;
        Plant(leftArm,-1,supportTarget,supportRotation);
        leftGrip.Close(pistol?supportPistol:supportLong,weight*(1-handle));
        if(!pistol)rightGrip.Close(triggerLong,weight);
    }

    void PoseArms(ThirdPersonItem item, ref Vector3 position, Quaternion pose, Vector3 offset){
        if(!BindArms())return;
        Vector3 support = pose * SupportPosition(item);
        Quaternion wrist = pose * SupportRotation(item);
        // The requested pose already includes the aim blend. Apply its delta
        // at both shoulders before solving reach, so aiming carries the hands
        // through an arc instead of twisting the prop around a fixed wrist.
        var grip=Quaternion.Inverse(item.handToModel*Quaternion.Euler(item.rotation));
        var handRotation=pose*grip;
        var swing=handRotation*Quaternion.Inverse(hand.rotation);
        rightArm.Swing(swing);
        leftArm.Swing(swing);
        position=hand.position+offset;
        Vector3 pivot=position;
        for(int pass=0;pass<3;pass++){
            pivot=leftArm.ClampReach(pivot+support)-support;
            pivot=rightArm.ClampReach(pivot-offset)+offset;
        }
        position=Vector3.Lerp(position,pivot,holdWeight);
        // Keep the authored elbow pose unless the other arm needs reach correction.
        if((position-offset-hand.position).sqrMagnitude>1e-10f)
            rightArm.Place(position-offset,handRotation);
        position=hand.position+offset;
        var target=Vector3.Lerp(leftArm.Wrist.position,position+support,holdWeight);
        leftArm.Place(target,Quaternion.Slerp(leftArm.Wrist.rotation,wrist,holdWeight));
    }

    void Awake(){
        audioOut=GetComponent<AudioSource>();
        if(audioOut) audioOut.spatialBlend=isLocalPlayer?0f:1f;
        raised=new bool[items.Length];
        if(body && !knifeProp)knifeProp=KnifeGrip.Attach(body.transform);
        Equip(current);
    }
    public void Cycle(int direction){
        int count = items.Length;
        if(count == 0 || direction == 0) return;
        // Unarmed is a separate shortcut. Wheel input always selects a gun.
        int start = current >= count ? (direction > 0 ? -1 : count) : current;
        Equip((start + (direction > 0 ? 1 : -1) + count) % count);
    }
    bool stowed;
    GameObject knifeProp;
    public GameObject KnifeProp => knifeProp;
    void SyncKnife(){
        if(KnifeEquipped && !knifeProp && body)
            knifeProp=KnifeGrip.Attach(body.transform);
        if(knifeProp)knifeProp.SetActive(KnifeEquipped && !stowed);
    }
    public void SetStowed(bool value){
        if(stowed==value)return;
        stowed=value;
        SyncKnife();
        if(current<items.Length)items[current].visual.SetActive(!value);
    }
    public void Equip(int id){
        if(id<0||id>items.Length+1 || (current==id && finish>0))return;
        if(current!=id && audioOut)audioOut.Stop();
        drawPending=id<items.Length && (current!=id || !raised[id]);
        gestureUntil=0;
        current=id;SyncKnife();finish=0;upperEnd=fireUntil=aimWeight=tacWeight=holdWeight=meleeEnd=contactAt=0;
        burst=0;sway=swayVelocity=Vector2.zero;
        Kick=SideKick=motionWeight=roll=0;
        if(body && body.isInitialized && body.layerCount>1)
            body.SetLayerWeight(1,0);
        for(int j=0;j<items.Length;j++)items[j].visual.SetActive(j==id && !stowed);
    }
    void Sound(AudioClip clip){if(!suppressEffects && clip && audioOut){audioOut.spatialBlend=isLocalPlayer?0f:1f;audioOut.PlayOneShot(clip,.45f);}}
    void Play(ThirdPersonItem item,string action,float duration,string take){
        if(item.animator)item.animator.Play("Base Layer."+action,0,0);
        if(body && body.layerCount>1){
            gestureUntil=0;
            string name=item.label+"_"+take;
            body.CrossFadeInFixedTime("Upper."+name,.04f,1,0);
            upperEnd=clock+duration;
        }
    }
    // The character's full-body actions were authored with empty hands. Keep the
    // front of the prop above the player's foot plane during the low poses.
    static Quaternion ClearFloor(Quaternion pose, float handHeight, float length){
        Vector3 forward = pose * Vector3.forward;
        float minY = Mathf.Clamp((.055f - handHeight) / Mathf.Max(.01f, length), -1f, 1f);
        if(forward.y >= minY) return pose;
        Vector3 flat = Vector3.ProjectOnPlane(forward, Vector3.up);
        if(flat.sqrMagnitude < .000001f) flat = pose * Vector3.up;
        Vector3 raised = flat.normalized * Mathf.Sqrt(1f - minY * minY) + Vector3.up * minY;
        return Quaternion.FromToRotation(forward, raised) * pose;
    }

    public void Tick(ThirdPersonInput input,Camera cam,bool allowed,bool aiming,bool prone=false,bool crouched=false,bool hanging=false,float speed=0,bool canFire=true,bool tacStance=false,float tacCant=32f,float tacSpread=.62f,float stepDt=-1f){
        if(input.gamepad)padHelp=true;
        else if(input.move!=Vector2.zero || input.look!=Vector2.zero || input.pressed || input.slot>=0 || input.melee)padHelp=false;
        lastTick=input.tick;
        float dt=stepDt>=0f ? stepDt : Time.deltaTime;
        clock+=dt;
        float recovery=Mathf.Exp(-dt*(clock-lastShot<.14f?3f:12f));
        Kick*=recovery;
        SideKick*=recovery;
        if(!allowed){
            fireUntil=upperEnd=meleeEnd=contactAt=gestureUntil=0;
            if(Reloading){finish=0;audioOut.Stop();}
        }
        bool aimPose = aiming || tacStance;
        if(allowed && !hanging && body && current<items.Length){
            bool pistol=Body=="Pistol";
            if(drawPending){
                Gesture(raised[current]?"Equip":"RaiseFirst",raised[current]?.45f:.85f);
                raised[current]=true;
                drawPending=false;
            }
            if(!MeleeActive && !Reloading && !input.fire && !input.reload){
                if(input.inspect)Gesture("Inspect",pistol?6.667f:2.5f);
                else if(wasAiming!=aimPose)Gesture(aimPose?"ADSIn":"ADSOut",.2333f);
            }
        }
        if(allowed && canFire && !hanging)WeaponAction(input,cam,prone,crouched);
        wasAiming=aimPose;
        bool proneGrip=prone && allowed && !hanging && current<items.Length && !MeleeActive;
        if(body && body.layerCount>1){
            float release=Reloading || MeleeActive ? .13f : .06f;
            float upper=Mathf.SmoothStep(0,1,(upperEnd-clock)/release);
            // Standing upper-body takes pitch the entire prone torso into the ground.
            body.SetLayerWeight(1,allowed && !proneGrip ? Mathf.MoveTowards(body.GetLayerWeight(1),upper,dt*14) : 0);
        }
        if(current>=items.Length)return;
        var item=items[current];
        if(Reloading && clock>=finish){
            int n=Mathf.Min(item.capacity-item.ammo,item.reserve);
            item.reserve-=n;item.ammo+=n;finish=0;
        }
        bool canAct=allowed && canFire && !MeleeActive && !Reloading && dt>0;
        bool reload=canAct && !hanging && (input.reload || (autoReload && item.ammo==0))
            && item.reserve>0 && item.ammo<item.capacity;
        bool trigger=canAct && !reload && clock>=next && (input.pressed || (item.automatic && input.fire));
        bool firing=trigger && item.ammo>0;
        var animated = hand.rotation * item.handToModel;
        var correction = Quaternion.Euler(item.rotation);
        Vector3 pos=hand.position+animated*correction*item.localOffset;
        Vector3 center=cam.transform.position+cam.transform.forward*item.range;
        if(RaycastSkipSelf(cam.transform.position,cam.transform.forward,item.range,out var look))center=look.point;
        var face=Quaternion.LookRotation((center-pos).sqrMagnitude>.001f?center-pos:cam.transform.forward);
        // The shot uses the camera target. The visible prop follows the hand
        // through locomotion, reloads and full-body actions.
        bool align = allowed && !hanging && !MeleeActive && !Reloading && !reload && (aimPose || firing || clock < fireUntil);
        float targetAim = align ? (tacStance ? .85f : 1f) : 0f;
        aimWeight = !allowed || hanging ? 0 : firing ? 1 : Mathf.MoveTowards(aimWeight,targetAim,dt*12f);
        tacWeight = allowed && !Reloading ? Mathf.MoveTowards(tacWeight, tacStance && align ? 1f : 0f, dt*12f) : 0f;
        // The support hand stays attached through hip locomotion and ADS transitions.
        // Give reloads, melee and full-body actions control over both arms.
        bool grip=proneGrip || (!MeleeActive && !Reloading && !reload && clock>=gestureUntil);
        holdWeight=!allowed || hanging ? 0 : firing ? 1 : Mathf.MoveTowards(holdWeight,grip?1:0,dt*12);
        // A near obstruction can put the reticle behind the hands. Never
        // twist the wrists backwards to satisfy that visual target.
        var targetPose = Quaternion.RotateTowards(animated,face,85f);
        var pose = Quaternion.Slerp(animated,targetPose,aimWeight)*correction;
        if(tacWeight>.001f){
            // Cant the weapon inward in camera space for mid-slide Tac-Stance.
            pose = Quaternion.AngleAxis(-tacCant*tacWeight, cam.transform.forward) * pose;
        }
        // Small visual lag follows the grip solve. Camera recoil already
        // affects the shot ray and must not be added to the muzzle twice.
        Vector2 lag=holdWeight>0 && dt>0 ? Vector2.ClampMagnitude(input.look/(dt*140f),1) : Vector2.zero;
        if(dt>0)sway=Vector2.SmoothDamp(sway,lag,ref swayVelocity,.085f,Mathf.Infinity,dt);
        stridePhase=Mathf.Repeat(stridePhase+dt*speed*3.2f,Mathf.PI*2);
        motionWeight=Mathf.MoveTowards(motionWeight,Mathf.Clamp01(speed/5),dt*6);
        roll=Mathf.MoveTowards(roll,input.move.x*motionWeight,dt*6);
        if(holdWeight>0 && !firing){
            float amount=swayAmount*holdWeight*(aiming?.3f:tacStance?.55f:1f);
            float bob=Mathf.Sin(stridePhase*2)*motionWeight*.7f+Mathf.Sin(clock*2.4f)*.23f;
            float drift=Mathf.Sin(stridePhase)*motionWeight*.8f;
            pose=cam.transform.rotation*Quaternion.Euler((sway.y+bob)*amount,(-sway.x+drift)*amount,
                    (-sway.x*.5f-roll*2)*amount)
                *Quaternion.Inverse(cam.transform.rotation)*pose;
        }
        if(!allowed) pose = ClearFloor(pose, hand.position.y-transform.position.y, item.tip);
        var offset=pose*item.localOffset;
        pos=hand.position+offset;
        bool solvedProne=proneGrip && body && BindArms();
        if(solvedProne){
            pose=animated*correction;
            pos=hand.position+pose*item.localOffset;
            PoseProne(item,cam,center,firing,ref pos,ref pose);
        } else if(holdWeight>0 && body)
            PoseArms(item,ref pos,pose,offset);
        // Swinging both arms shifts the origin at close range. Refine the
        // shot pose after the grip solve and keep the authored roll.
        if(firing && body && !solvedProne){
            for(int pass=0;pass<2;pass++){
                var line=center-pos;
                if(Vector3.Dot(line,cam.transform.forward)<=.05f)break;
                var corrected=Quaternion.RotateTowards(animated,Quaternion.LookRotation(line),85f)
                    *Quaternion.AngleAxis(-tacCant*tacWeight,Vector3.forward)*correction;
                if(Quaternion.Angle(pose,corrected)<.05f)break;
                pose=corrected;
                offset=pose*item.localOffset;
                if(hanging){
                    hand.rotation=pose*Quaternion.Inverse(item.handToModel*correction);
                    pos=hand.position+offset;
                } else PoseArms(item,ref pos,pose,offset);
            }
        }
        if((center-pos).sqrMagnitude>.001f)face=Quaternion.LookRotation(center-pos);
        item.visual.transform.SetPositionAndRotation(pos,pose);
        if(reload){
            fireUntil=0;
            finish=clock+item.reloadTime;Play(item,"Reload",item.reloadTime,"Reload"+(item.ammo==0?"Empty":"")+(input.sprint?"Fast":""));Sound(item.reload);return;
        }
        if(!trigger)return;
        next=clock+item.interval;
        if(item.ammo<=0){Sound(item.empty);return;}
        fireUntil=clock+.16f;
        item.ammo--;shots++;Sound(item.shot);
        // Keep the hanging arm on the wall. Only the weapon cycles during one-handed fire.
        if(!hanging)Play(item,"Fire",Weapon=="Shotgun"?.28f:.19f,aimPose?"ADSFire":"HipFire");
        else if(item.animator)item.animator.Play("Base Layer.Fire",0,0);
        if(clock-lastShot>Mathf.Max(.3f,item.interval*1.6f))burst=0;
        lastShot=clock;
        float impulse=item.kick*(prone?.62f:crouched?.82f:1f)*(aiming?.85f:tacStance?.90f:1f);
        var pattern=item.recoilPattern;
        if(pattern==null || pattern.Length==0)
            pattern=Weapon=="Shotgun"?ShotgunRecoil:Weapon=="Pistol"?PistolRecoil:RifleRecoil;
        Vector2 punch=pattern[burst++%pattern.Length]*impulse;
        Kick=Mathf.Clamp(Kick+punch.y,0,6);
        SideKick=Mathf.Clamp(SideKick+punch.x*horizontalRecoil,-2,2);
        Vector3 start=pos+pose*Vector3.forward*item.tip;
        float spreadScale=aiming?.32f:tacStance?tacSpread:1f;
        uint shotSeed=HashSeed(ownerId,lastTick,shots);
        rngState=shotSeed;
        if(!suppressEffects){
            OnShotFired?.Invoke(new ThirdPersonShotEvent{
                shooterId=ownerId, tick=lastTick, slot=current, seed=shotSeed,
                origin=pos, muzzle=start, aimDirection=face*Vector3.forward,
                aiming=aiming, tacStance=tacStance
            });
            for(int j=0;j<item.rays;j++){
                var disk=DeterministicSpreadDisk(ref rngState)*item.spread*spreadScale;
                Vector3 dir=face*Quaternion.Euler(disk.y,disk.x,0)*Vector3.forward;
                StartCoroutine(Bullet(pos,start,dir,item.range,item.points,item.muzzleSpeed,item.bulletGravity));
            }
            StartCoroutine(Flash(start,.11f,.045f));
        } else {
            // Advance deterministic PRNG identically during rollback replay.
            for(int j=0;j<item.rays;j++) DeterministicSpreadDisk(ref rngState);
        }
    }

    static readonly Vector2[] RifleRecoil={
        new(.2f,.9f),new(.45f,1),new(.7f,1.1f),new(.95f,1.15f),
        new(.4f,1.3f),new(-.65f,1.28f),new(-1.1f,1.24f),new(-1.35f,1.16f),
        new(-.75f,1.1f),new(.3f,1.15f),new(1.1f,1.22f),new(.85f,1.2f)
    };
    static readonly Vector2[] PistolRecoil={new(.36f,1),new(-.48f,1.18f),new(.68f,1.26f)};
    static readonly Vector2[] ShotgunRecoil={new(-.62f,1.3f),new(.8f,1.45f)};

    // Snapshot shot parameters. Holstering or reloading never redirects a shot in flight.
    IEnumerator Bullet(Vector3 origin,Vector3 muzzle,Vector3 dir,float range,float damage,float speed,float gravity){
        Vector3 velocity=dir*speed;
        Vector3 p=origin;
        float remaining=range;
        LineRenderer line=null;
        while(remaining>.0001f){
            Vector3 segment=dir*remaining;
            if(speed>0){
                yield return null;
                float dt=Time.deltaTime;
                if(dt<=0)continue;
                segment=Vector3.ClampMagnitude((velocity-Vector3.up*(.5f*gravity*dt))*dt,remaining);
                velocity.y-=gravity*dt;
            }
            float distance=segment.magnitude;
            if(distance<.000001f)break;
            Vector3 direction=segment/distance;
            bool impact=RaycastSkipSelf(p,direction,distance,out var hit);
            Vector3 end=impact?hit.point:p+segment;
            if(impact){
                ApplyHitDamage(hit,damage,direction);
                StartCoroutine(Flash(end+hit.normal*.015f,.065f,.12f));
            }
            bool pastBarrel=Vector3.Dot(end-muzzle,dir)>0;
            if(pastBarrel || impact){
                if(!line)line=Trace();
                line.SetPosition(0,Vector3.Dot(p-muzzle,dir)>0?p:pastBarrel?muzzle:origin);
                line.SetPosition(1,end);
            }
            if(impact || speed<=0)break;
            remaining-=distance;
            p=end;
        }
        if(line)Destroy(line.gameObject,.06f);
    }
    LineRenderer Trace(){
        var obj=new GameObject("Trace");var line=obj.AddComponent<LineRenderer>();
        obj.transform.SetParent(transform,false);
        line.sharedMaterial=effects;line.startWidth=.012f;line.endWidth=.003f;
        line.positionCount=2;
        return line;
    }
    IEnumerator Flash(Vector3 p,float diameter,float life){
        var o=GameObject.CreatePrimitive(PrimitiveType.Sphere);o.GetComponent<Collider>().enabled=false;
        o.transform.position=p;o.transform.localScale=Vector3.one*diameter;
        o.GetComponent<Renderer>().sharedMaterial=effects;Destroy(o,life);yield break;
    }
#if UNITY_EDITOR || DEVELOPMENT_BUILD
    [System.NonSerialized] public bool hideHelp;
#endif
    void OnGUI(){
        if(!isLocalPlayer)return;
        var w=Screen.width;var h=Screen.height;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if(!hideHelp)
#endif
        GUI.Box(new Rect(16,16,520,122),padHelp
            ? "LS Move / Jog    RS Look    L3 Sprint    Double L3 Tac sprint\nA Jump / Vault / Climb    B Crouch / Slide / Drop\nDown Prone / Dive    Left Unarmed    Up Inspect\nY Next    Right Previous    X Reload    R3 Melee\nLT Aim    RT Fire / Strike    LB Shoulder    RB Roll\nBack Release cursor    Start Resume"
            : "1 Rifle    2 Pistol    3 Shotgun    4 / X Unarmed    5 Knife    Wheel Cycle\nAlt Jog    Shift Sprint    Double Shift Tac sprint    C Crouch\nSprint + C Slide    Shift / C Cancel    Space Slide jump\nSpace Jump / Vault / Climb    Q Roll    V Shoulder    F3 View\nHang: Space Climb    C / Back Drop    F Melee    I Inspect\nCtrl / Z Prone    Sprint + Ctrl / Z Dive    A/D Shimmy");
        if(stowed)return;
        if(current>=items.Length){
            if(KnifeEquipped)GUI.Label(new Rect(w-150,h-56,140,30),"5   KNIFE");
            if(clock<marker)GUI.Label(new Rect(w/2-4,h/2-11,26,24),"×");
            return;
        }
        var item=items[current];
        GUI.Box(new Rect(w-252,h-66,236,44),item.label+"      "+item.ammo+" / "+item.reserve+"\n"+(Reloading?"Reloading":padHelp?"X Reload    LT Aim    RT Fire":"R Reload    RMB Aim    LMB Fire"));
        GUI.Label(new Rect(w/2-4,h/2-11,26,24),clock<marker?"×":"+");
    }
}
}
