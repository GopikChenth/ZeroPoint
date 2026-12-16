using UnityEngine;
using System.Collections;
using ArmChain = ZeroPoint.Player.RifleHoldPose.ArmChain;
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
    public float push=1.8f;
    public Material effects;
    public int current;
    public float Kick {get;private set;}
    public string Body=>current>=items.Length?"Unarmed":items[current].label=="Pistol"?"Pistol":"Rifle";
    public bool Reloading=>finish>0;
    public bool UpperBusy=>Reloading || Time.time<upperEnd;
    public bool MeleeActive=>Time.time<meleeEnd;
    float meleeEnd, contactAt;

    void PistolAction(ThirdPersonInput input, Camera cam){
        if(input.melee && !MeleeActive && !Reloading && Time.time>=next){
            upperEnd=meleeEnd=Time.time+.88f;
            contactAt=Time.time+.30f;
            next=Time.time+.20f;
            aimWeight=fireUntil=0;
            body.CrossFadeInFixedTime("Upper.Pistol_Melee",.055f,1,0);
        }
        if(contactAt<=0 || Time.time<contactAt)return;
        contactAt=0;
        var origin=transform.position+Vector3.up*1.1f;
        if(Physics.SphereCast(origin,.24f,cam.transform.forward,out var hit,1.18f,targets,QueryTriggerInteraction.Ignore)){
            var target=hit.collider.GetComponentInParent<ThirdPersonTarget>();
            if(target){target.Apply(45);marker=Time.time+.14f;}
        }
    }
    public int shots {get;private set;}
    float next,finish,marker,upperEnd,aimWeight,fireUntil,holdWeight;
    AudioSource audioOut;
    ArmChain rightArm, leftArm;

    // Left wrist transforms in prop space, sampled from the character's neutral
    // hip-fire takes. The shotgun shares the rifle's two-handed animation.
    static readonly Vector3 RifleSupport = new Vector3(-.0588f,.0529f,.3172f);
    static readonly Vector3 PistolSupport = new Vector3(-.0698f,.0041f,.0535f);
    static readonly Quaternion RifleWrist = new Quaternion(.60543f,.50209f,.60936f,.10024f).normalized;
    static readonly Quaternion PistolWrist = new Quaternion(.64947f,.59397f,.33331f,.33807f).normalized;

    void PoseArms(ThirdPersonItem item, ref Vector3 position, Quaternion pose, Vector3 offset){
        if(!rightArm.IsValid || !leftArm.IsValid){
            const string chest="Armature/root/pelvis/spine_01/spine_02/spine_03/clavicle_";
            rightArm=new ArmChain(body.transform.Find(chest+"r"),"r");
            leftArm=new ArmChain(body.transform.Find(chest+"l"),"l");
            if(!rightArm.IsValid || !leftArm.IsValid)return;
        }
        bool pistol=item.label=="Pistol";
        Vector3 support = pose * ((pistol ? PistolSupport : RifleSupport)+item.supportOffset);
        Quaternion wrist = pose * (pistol ? PistolWrist : RifleWrist)*Quaternion.Euler(item.supportRotation);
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

    void Awake(){audioOut=GetComponent<AudioSource>();Equip(current);}
    public void Cycle(int direction){
        int count = items.Length;
        if(count == 0 || direction == 0) return;
        // Unarmed is a separate shortcut. Wheel input always selects a gun.
        int start = current == count && direction > 0 ? -1 : current;
        Equip((start + (direction > 0 ? 1 : -1) + count) % count);
    }
    bool stowed;
    public void SetStowed(bool value){
        if(stowed==value)return;
        stowed=value;
        if(current<items.Length)items[current].visual.SetActive(!value);
    }
    public void Equip(int id){
        if(id<0||id>items.Length || (current==id && finish>0))return;
        if(current!=id && audioOut)audioOut.Stop();
        current=id;finish=0;upperEnd=fireUntil=aimWeight=holdWeight=meleeEnd=contactAt=0;
        for(int j=0;j<items.Length;j++)items[j].visual.SetActive(j==id && !stowed);
    }
    void Sound(AudioClip clip){if(clip && audioOut)audioOut.PlayOneShot(clip,.45f);}
    void Play(ThirdPersonItem item,string action,float duration){
        if(item.animator)item.animator.Play("Base Layer."+action,0,0);
        if(body && body.layerCount>1){
            string name=item.label+"_"+action;
            if(name=="Shotgun_Fire")name="AM_Shotgun_Fire";
            body.CrossFadeInFixedTime("Upper."+name,.04f,1,0);
            upperEnd=Time.time+duration;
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

    public void Tick(ThirdPersonInput input,Camera cam,bool allowed,bool aiming){
        Kick=Mathf.MoveTowards(Kick,0,Time.deltaTime*9);
        if(!allowed){
            fireUntil=upperEnd=meleeEnd=contactAt=0;
            if(Reloading){finish=0;audioOut.Stop();}
        }
        if(allowed && current<items.Length && items[current].label=="Pistol")PistolAction(input,cam);
        if(body && body.layerCount>1)body.SetLayerWeight(1,allowed ? Mathf.MoveTowards(body.GetLayerWeight(1),Time.time<upperEnd?1:0,Time.deltaTime*13) : 0f);
        if(current>=items.Length)return;
        var item=items[current];
        var animated = hand.rotation * item.handToModel;
        var correction = Quaternion.Euler(item.rotation);
        Vector3 pos=hand.position+animated*correction*item.localOffset;
        Vector3 center=cam.transform.position+cam.transform.forward*item.range;
        if(Physics.Raycast(cam.transform.position,cam.transform.forward,out var look,item.range,targets,QueryTriggerInteraction.Ignore))center=look.point;
        var face=Quaternion.LookRotation((center-pos).sqrMagnitude>.001f?center-pos:cam.transform.forward);
        // The shot uses the camera target. The visible prop follows the hand
        // through locomotion, reloads and full-body actions.
        bool triggering = item.ammo>0 && (item.automatic ? input.fire : input.pressed);
        bool align = allowed && !MeleeActive && !Reloading && !input.reload && (aiming || triggering || Time.time < fireUntil);
        aimWeight = allowed && !Reloading ? Mathf.MoveTowards(aimWeight, align ? 1f : 0f, Time.deltaTime*12f) : 0f;
        // The support hand stays attached through hip locomotion and ADS transitions.
        // Give reloads, melee and full-body actions control over both arms.
        holdWeight=allowed && !MeleeActive && !Reloading
            ? Mathf.Max(aimWeight,Mathf.MoveTowards(holdWeight,1,Time.deltaTime*10)) : 0;
        // A near obstruction can put the reticle behind the hands. Never
        // twist the wrists backwards to satisfy that visual target.
        var targetPose = Quaternion.RotateTowards(animated,face,85f);
        var pose = Quaternion.Slerp(animated,targetPose,aimWeight)*correction;
        if(!allowed) pose = ClearFloor(pose, hand.position.y-transform.position.y, item.tip);
        var offset=pose*item.localOffset;
        pos=hand.position+offset;
        if(holdWeight>0 && body)
            PoseArms(item,ref pos,pose,offset);
        if((center-pos).sqrMagnitude>.001f)face=Quaternion.LookRotation(center-pos);
        item.visual.transform.SetPositionAndRotation(pos,pose);
        if(Reloading){
            if(Time.time<finish)return;
            int n=Mathf.Min(item.capacity-item.ammo,item.reserve);
            item.reserve-=n;item.ammo+=n;finish=0;
        }
        if(!allowed || MeleeActive)return;
        if((input.reload || (autoReload&&item.ammo==0)) && item.reserve>0 && item.ammo<item.capacity){
            finish=Time.time+item.reloadTime;Play(item,"Reload",item.reloadTime);Sound(item.reload);return;
        }
        if(!(item.automatic?input.fire:input.pressed)||Time.time<next)return;
        next=Time.time+item.interval;
        if(item.ammo<=0){Sound(item.empty);return;}
        fireUntil=Time.time+.16f;
        item.ammo--;shots++;Sound(item.shot);Play(item,"Fire",.19f);Kick=Mathf.Min(6,Kick+item.kick);
        Vector3 start=pos+pose*Vector3.forward*item.tip;
        for(int j=0;j<item.rays;j++){
            var disk=Random.insideUnitCircle*item.spread*(aiming?.32f:1);
            Vector3 dir=face*Quaternion.Euler(disk.y,disk.x,0)*Vector3.forward;
            Vector3 end=pos+dir*item.range;
            if(Physics.Raycast(pos,dir,out var hit,item.range,targets,QueryTriggerInteraction.Ignore)){
                end=hit.point;
                var target=hit.collider.GetComponentInParent<ThirdPersonTarget>();
                if(target){target.Apply(item.points);marker=Time.time+.14f;}
                if(hit.rigidbody && !hit.rigidbody.isKinematic)hit.rigidbody.AddForceAtPosition(dir*push,end,ForceMode.Impulse);
                StartCoroutine(Flash(end+hit.normal*.015f,.065f,.12f));
                if(hit.distance<item.tip)start=pos;
            }
            StartCoroutine(Trace(start,end));
        }
        StartCoroutine(Flash(start,.11f,.045f));
    }
    IEnumerator Trace(Vector3 from,Vector3 to){
        var obj=new GameObject("Trace");var line=obj.AddComponent<LineRenderer>();
        line.sharedMaterial=effects;line.startWidth=.012f;line.endWidth=.003f;
        line.positionCount=2;line.SetPosition(0,from);line.SetPosition(1,to);
        Destroy(obj,.06f);yield break;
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
        var w=Screen.width;var h=Screen.height;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if(!hideHelp)
#endif
        GUI.Box(new Rect(16,16,460,100),"1 Rifle    2 Pistol    3 Shotgun    X Unarmed    Wheel Cycle\nShift Sprint    Double Shift Tac sprint    C Crouch\nSprint + C Slide    Shift / C Cancel    Space Slide jump\nSpace Jump / Vault / Climb    Q Roll    V Swap shoulder\nHang: Space Climb    C / Back Drop    F Pistol melee");
        if(stowed || current>=items.Length)return;
        var item=items[current];
        GUI.Box(new Rect(w-252,h-66,236,44),item.label+"      "+item.ammo+" / "+item.reserve+"\n"+(Reloading?"Reloading":"R Reload    RMB Aim    LMB Fire"));
        GUI.Label(new Rect(w/2-4,h/2-11,26,24),Time.time<marker?"×":"+");
    }
}
}
