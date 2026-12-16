using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
namespace ZeroPoint.ThirdPerson {
public struct ThirdPersonInput {
    public Vector2 move, look;
    public bool melee, jump, crouch, sprint, dodge, slide, aim, swap, fire, pressed, reload, release, lockMouse;
    public int slot, cycle;
    public static ThirdPersonInput Read() {
        var v = new ThirdPersonInput { slot = -1 };
#if ENABLE_INPUT_SYSTEM
        var k=Keyboard.current; var m=Mouse.current;
        if(k==null || m==null) return v;
        v.move=new Vector2((k.dKey.isPressed?1:0)-(k.aKey.isPressed?1:0),(k.wKey.isPressed?1:0)-(k.sKey.isPressed?1:0));
        v.look=m.delta.ReadValue()*.13f;
        v.melee=k.fKey.wasPressedThisFrame;
        v.jump=k.spaceKey.wasPressedThisFrame; v.crouch=k.cKey.wasPressedThisFrame;
        v.sprint=k.leftShiftKey.isPressed; v.dodge=k.qKey.wasPressedThisFrame;
        v.slide=k.leftCtrlKey.wasPressedThisFrame; v.swap=k.vKey.wasPressedThisFrame;
        v.aim=m.rightButton.isPressed; v.fire=m.leftButton.isPressed; v.pressed=m.leftButton.wasPressedThisFrame;
        v.reload=k.rKey.wasPressedThisFrame; v.release=k.escapeKey.wasPressedThisFrame; v.lockMouse=v.pressed;
        float wheel=m.scroll.ReadValue().y;
        v.slot=k.digit1Key.wasPressedThisFrame?0:k.digit2Key.wasPressedThisFrame?1:k.digit3Key.wasPressedThisFrame?2:k.xKey.wasPressedThisFrame?3:-1;
#else
        v.move=new Vector2(Input.GetAxisRaw("Horizontal"),Input.GetAxisRaw("Vertical"));
        v.look=new Vector2(Input.GetAxisRaw("Mouse X"),Input.GetAxisRaw("Mouse Y"))*2;
        v.melee=Input.GetKeyDown(KeyCode.F);
        v.jump=Input.GetKeyDown(KeyCode.Space); v.crouch=Input.GetKeyDown(KeyCode.C);
        v.sprint=Input.GetKey(KeyCode.LeftShift); v.dodge=Input.GetKeyDown(KeyCode.Q);
        v.slide=Input.GetKeyDown(KeyCode.LeftControl); v.swap=Input.GetKeyDown(KeyCode.V);
        v.aim=Input.GetMouseButton(1);v.fire=Input.GetMouseButton(0);v.pressed=Input.GetMouseButtonDown(0);
        v.reload=Input.GetKeyDown(KeyCode.R);v.release=Input.GetKeyDown(KeyCode.Escape);v.lockMouse=v.pressed;
        float wheel=Input.mouseScrollDelta.y;
        v.slot=Input.GetKeyDown(KeyCode.Alpha1)?0:Input.GetKeyDown(KeyCode.Alpha2)?1:Input.GetKeyDown(KeyCode.Alpha3)?2:Input.GetKeyDown(KeyCode.X)?3:-1;
#endif
        v.cycle=wheel<0 ? 1 : wheel>0 ? -1 : 0;
        v.move=Vector2.ClampMagnitude(v.move,1);
        return v;
    }
}
[System.Serializable]
public class ThirdPersonSlideSettings {
    [Min(.5f), Tooltip("Travel speed in metres per second after easing out of the sprint.")]
    public float cruiseSpeed=5.8f;
    [Min(.25f), Tooltip("Seconds per full slide. Increase this for more distance.")]
    public float duration=1.15f;
    [Min(.01f), Tooltip("Seconds to blend incoming momentum into the slide.")]
    public float entryTime=.45f;
    [Min(.05f), Tooltip("Seconds to return to the requested movement speed. Longer is gentler.")]
    public float recoveryTime=.6f;
    [Range(0,720), Tooltip("Maximum heading change in degrees per second during a slide. Zero locks the starting direction.")]
    public float steeringRate=360f;
}

[System.Serializable]
public class ThirdPersonCameraSettings {
    public bool leftShoulder;
    [Range(.1f,3)] public float sensitivity=1;
    [Range(1,2)] public float height=1.56f;
    [Range(.5f,4)] public float distance=1.75f, sprintDistance=1.94f, aimDistance=1.05f;
    [Range(0,1)] public float shoulder=.58f, aimShoulder=.43f;
    [Range(30,100)] public float hipFov=62, sprintFov=66, aimFov=48;
    [Range(0,.65f)] public float slideDrop=.40f;
}

[RequireComponent(typeof(CharacterController))]
public sealed partial class ThirdPersonMotor:MonoBehaviour {
    public Camera view;
    public Animator body;
    public ThirdPersonCombat combat;
    public LayerMask environment=Physics.DefaultRaycastLayers;
    public float walk=3, run=7.3f, lowSpeed=1.65f, acceleration=20, tacticalSpeed=9.5f, jumpSpeed=4.4f, gravity=17.15f;
    public ThirdPersonSlideSettings slideSettings = new ThirdPersonSlideSettings();
    Vector3 recoveryVelocity;
    float slideEntrySpeed;
    float recoveryRemaining, recoveryDuration;
    float slideCruise, slideFraming, cameraHeightVelocity;
    bool Sliding => moveSpecial=="RunningSlide4UE5";
    ThirdPersonStrideTurn strideTurn;
    Vector2 strideAxis;
    float movementSpeed;

    void OnEnable(){
        var reader=GetComponent<ZeroPoint.Player.PlayerInputReader>();
        if(reader){
            slideSettings=reader.tpsSlide;
            cameraSettings=reader.tpsCamera;
        }
    }
    public bool OnSteepSlope { get; private set; }
    float slipSpeed;
    [Range(0,1)] public float airControl=.35f;
    public float TacticalCharge {get;private set;} = 1;
    public bool IsTacticalSprinting {get;private set;}
    public bool Traversing => moveSpecial=="Vault" || moveSpecial=="Mantle" || moveSpecial=="Grab" || moveSpecial=="Hang" || moveSpecial=="Climb";
    public bool CanPlantFeet => cc && cc.isGrounded && !OnSteepSlope && !InAction && vertical<=0;
    float elapsed,duration,crest,tapAge=1;
    bool sprintHeld,wasGait;
    Vector3 hangPoint;
    Collider ledge;
    bool catchDuringJump;
    float takeoffY, edgeGrace, jumpBuffer;

    void Jump(){
        jumpBuffer=edgeGrace=0;
        vertical=jumpSpeed;
        takeoffY=transform.position.y;
        catchDuringJump=true;
    }
    public ThirdPersonCameraSettings cameraSettings=new ThirdPersonCameraSettings();
    float aimBlend, sprintBlend, shoulderBlend=1, cameraReach=1;
    public bool IsSprinting { get; private set; }
    public bool captureCursor=true;
    CharacterController cc;
    float yaw,pitch=6,vertical,cooldown,side=1,camHeight=1.55f;
    bool crouched,aiming;
    Vector3 horizontal,travel,from,to;
    string moveSpecial="",playing="";
    ThirdPersonInput input;
    public string CurrentMotion => playing;
    public bool InAction => moveSpecial != "";
    void Start(){
        cc=GetComponent<CharacterController>(); yaw=transform.eulerAngles.y;
        if(captureCursor) Capture(true);
        if(body)body.applyRootMotion=false;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        InitTuning();
#endif
    }
    void Capture(bool on){ Cursor.lockState=on?CursorLockMode.Locked:CursorLockMode.None;Cursor.visible=!on; }
    void OnDisable(){
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if(tuningOpen)SetTuning(false);
#endif
        if(captureCursor)Capture(false);
    }
    void Update(){
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if(TuningInput()){
            Step(new ThirdPersonInput{slot=-1},Time.deltaTime);
            return;
        }
#endif
        input=ThirdPersonInput.Read();
        if(captureCursor && input.release)Capture(false);
        if(captureCursor && Cursor.lockState!=CursorLockMode.Locked){
            if(input.lockMouse)Capture(true);
            input=new ThirdPersonInput{slot=-1};
        }
        Step(input,Time.deltaTime);
    }
    public void Step(ThirdPersonInput i,float dt){
        input=i;
        if(!cc)cc=GetComponent<CharacterController>();
        if(i.swap)side=-side;
        if(combat){
            if(i.slot>=0) combat.Equip(i.slot);
            else if(i.cycle!=0) combat.Cycle(i.cycle);
        }
        yaw+=i.look.x*cameraSettings.sensitivity;
        pitch=Mathf.Clamp(pitch-i.look.y*cameraSettings.sensitivity,-55,70);
        Vector3 previousPosition = transform.position;
        dt = Mathf.Max(0,dt);
        cooldown = Mathf.Max(0,cooldown-dt);
        elapsed += dt;
        tapAge += dt;
        bool pressed = i.sprint && !sprintHeld;
        sprintHeld = i.sprint;
        var face = Quaternion.Euler(0,yaw,0);
        Vector3 wish = face * new Vector3(i.move.x,0,i.move.y);
        bool moving = wish.sqrMagnitude > .01f;
        // A CharacterController can return Below for a non-walkable face.
        // Only a surface supporting the lower sphere can trigger a slip.
        Vector3 slopeNormal = Vector3.up;
        OnSteepSlope = !Traversing && vertical<=0 && SteepSupport(out slopeNormal);
        bool grounded = cc.isGrounded && !OnSteepSlope;
        if(InAction || OnSteepSlope || crouched){
            jumpBuffer=edgeGrace=0;
        } else {
            edgeGrace=grounded ? .09f : Mathf.Max(0,edgeGrace-dt);
            jumpBuffer=i.jump ? .10f : Mathf.Max(0,jumpBuffer-dt);
        }
        if (OnSteepSlope && InAction) EndAction();
        if (!OnSteepSlope) slipSpeed=0;
        if (grounded || OnSteepSlope) catchDuringJump=false;
        bool consumed = false;

        // Avoid a whole extra tick when accumulated float time falls just short.
        if (InAction && elapsed + .00001f >= duration) {
            if (moveSpecial=="Grab") {
                cc.Move(hangPoint-transform.position);
                if ((transform.position-hangPoint).sqrMagnitude < .025f && ledge)
                    Begin("Hang",float.PositiveInfinity);
                else EndAction();
            } else {
                if (Traversing) cc.Move(to-transform.position);
                EndAction();
            }
        }

        if (moveSpecial=="RunningSlide4UE5" && elapsed>=.10f &&
            (i.crouch || pressed || i.jump || i.slide) && Clear(transform.position,1.82f)) {
            EndAction();
            crouched=false;
            consumed=true;
            TacticalCharge=1f;
            if (i.jump && grounded) Jump();
        }
        if (moveSpecial=="Hang") {
            if (!ledge || i.crouch || i.slide || Vector3.Dot(wish,travel)<-.5f) {
                EndAction();
                horizontal=-travel*1.5f;
                vertical=-1;
                consumed=true;
            } else if (i.jump && Clear(to,1.82f) && Clear(hangPoint+Vector3.up*1.55f,1.82f)) {
                from=transform.position;
                Begin("Climb",.9f);
            }
        }
        if (!InAction && !consumed) {
            bool slide = i.crouch && moving && i.sprint && !i.aim && !crouched;
            if (i.crouch && grounded && !slide) crouched=!crouched;
            if (!crouched && cc.height<1.7f && !Clear(transform.position,1.82f)) crouched=true;
            if (!OnSteepSlope) {
                if (cooldown<=0 && grounded && (i.dodge || slide || (i.slide && moving))) {
                    travel=moving ? wish.normalized : face*Vector3.forward;
                    slideEntrySpeed=horizontal.magnitude;
                    // A slide carries momentum. Pressing Ctrl at a walk must
                    // never launch the player at full sprint-slide speed.
                    slideCruise=Mathf.Min(slideSettings.cruiseSpeed,Mathf.Max(walk,slideEntrySpeed));
                    slideFraming=sprintBlend;
                    Begin(i.dodge ? "DiveRoll_"+Direction(i.move) : "RunningSlide4UE5",
                        i.dodge ? 1.25f : Mathf.Max(.25f,slideSettings.duration));
                } else if (jumpBuffer>0 && edgeGrace>0 && !crouched) {
                    if (!grounded || cooldown>0 || !moving || !Traverse(wish.normalized)) Jump();
                }
            }
            // A jump may start outside reach. Check again while approaching
            // the lip, without requiring a second Space press in midair.
            if (!grounded && !InAction && !crouched && !OnSteepSlope) {
                if (catchDuringJump && transform.position.y < takeoffY-.15f)
                    catchDuringJump=false;
                Vector3 approach=moving ? wish.normalized : face*Vector3.forward;
                if (catchDuringJump)
                    Traverse(approach, true, moving ? 1.05f : .65f);
                else if (i.jump && moving && cooldown<=0)
                    Traverse(approach);
            }
        }

        aiming = i.aim && !InAction;
        IsSprinting = moving && i.sprint && !aiming && !crouched && !InAction && grounded && vertical<=0;
        bool canTac = IsSprinting && i.move.y>.5f && !i.fire && !i.reload && (!combat || !combat.Reloading);
        if (pressed) {
            if (canTac && !consumed && tapAge<=.30f && TacticalCharge>.05f) {
                IsTacticalSprinting=true;
                tapAge=1;
            } else tapAge=0;
        }
        if (!canTac) IsTacticalSprinting=false;
        if (IsTacticalSprinting) {
            TacticalCharge=Mathf.Max(0,TacticalCharge-dt/3f);
            if (TacticalCharge<=0) IsTacticalSprinting=false;
        } else if (grounded && !InAction) TacticalCharge=Mathf.Min(1,TacticalCharge+dt/4f);

        float h = crouched || (InAction && !Traversing) ? 1.12f : 1.82f;
        if (!Mathf.Approximately(cc.height,h)) {
            cc.height=h;
            cc.center=Vector3.up*(h*.5f);
        }
        if (Traversing) {
            FollowPath();
            face=Quaternion.LookRotation(travel);
        } else if (OnSteepSlope) {
            Vector3 downhill = Vector3.ProjectOnPlane(Vector3.down, slopeNormal);
            slipSpeed = Mathf.Min(10f, slipSpeed + gravity * downhill.magnitude * dt);
            Vector3 tangent = Vector3.Cross(Vector3.up, slopeNormal).normalized;
            float across = Mathf.MoveTowards(Vector3.Dot(horizontal, tangent),
                Vector3.Dot(wish, tangent) * lowSpeed, acceleration * dt);
            Vector3 slip = downhill.normalized * slipSpeed + tangent * across;
            horizontal = Vector3.ProjectOnPlane(slip, Vector3.up);
            vertical = slip.y;
            cc.Move((slip - slopeNormal * .55f) * dt);
        } else {
            float speed = crouched ? lowSpeed : IsTacticalSprinting ? tacticalSpeed :
                IsSprinting || (!grounded && i.sprint && !aiming) ? run : walk;
            if (InAction) {
                if (Sliding) {
                    // Rotate on the ground plane. Interpolating velocity vectors
                    // would make turns lose speed and reversals stop completely.
                    if (moving && slideSettings.steeringRate>0) {
                        float delta=Vector3.SignedAngle(travel,wish,Vector3.up);
                        float limit=slideSettings.steeringRate*dt;
                        float turn=Mathf.Clamp(delta,-limit,limit);
                        travel=(Quaternion.AngleAxis(turn,Vector3.up)*travel).normalized;
                    }
                    float entry = Mathf.Clamp(slideSettings.entryTime,.01f,duration*.5f);
                    float t = Mathf.SmoothStep(0,1,(elapsed+.5f*dt)/entry);
                    horizontal = travel*Mathf.Lerp(slideEntrySpeed,slideCruise,t);
                } else horizontal=travel*Mathf.Lerp(6,1,elapsed/duration);
            } else if (!consumed) {
                Vector3 desired=wish*speed;
                if (recoveryRemaining>0 && grounded && moving && Vector3.Dot(wish,recoveryVelocity)>0) {
                    recoveryRemaining=Mathf.Max(0,recoveryRemaining-dt);
                    float u=Mathf.SmoothStep(0,1,1-recoveryRemaining/recoveryDuration);
                    // Smooth the speed only. Turning and braking stay responsive.
                    desired=wish.normalized*Mathf.Lerp(recoveryVelocity.magnitude,desired.magnitude,u);
                } else recoveryRemaining=0;
                horizontal=Vector3.MoveTowards(horizontal,desired,acceleration*(grounded?1:airControl)*dt);
            }
            // Ground adhesion is displacement only. Never carry the downward
            // correction into free fall or count it as landing velocity.
            var deltaMove=horizontal*dt;
            if(grounded && vertical<=0){
                vertical=0;
                deltaMove.y=-GroundDrop(deltaMove,dt);
            } else {
                // Integrate the average velocity over this frame so a lower
                // frame rate doesn't shave height off takeoff.
                deltaMove.y=(vertical-.5f*gravity*dt)*dt;
                vertical-=gravity*dt;
            }
            var flags=cc.Move(deltaMove);
            if ((flags&CollisionFlags.Above)!=0 && vertical>0) vertical=0;
            if(Sliding && !cc.isGrounded)EndAction();
        }
        FaceView(face,moving || horizontal.sqrMagnitude>.04f,dt);
        if (dt > 0) {
            // Measure capsule travel after collision response. A key held against
            // a wall should not play a full-speed run, and braking takes time.
            var local = transform.InverseTransformDirection((transform.position-previousPosition)/dt);
            Animate(new Vector2(local.x,local.z),dt);
        }
    }

    void Animate(Vector2 velocity,float dt){
        movementSpeed=velocity.magnitude;
        if(!body)return;
        string group=combat?combat.Body:"Unarmed";
        float speed=velocity.magnitude;
        bool moving=speed > (wasGait ? .18f : .35f);
        string clip=BodyAction(group,moving,dt);
        UpdateAimPose(group,moving,dt);
        if(clip==null){
            if(IsTacticalSprinting && moving) clip="Tactical";
            else if(moving)clip=group+(crouched?"_Crouch_Walk":"_Move");
            else clip=group+"_"+(crouched?"Crouch_Idle":group=="Unarmed"?"Idle_Ready":aiming?"Idle_ADS":"Idle_Hipfire");
        }
        bool gait=clip.EndsWith("_Walk") || clip.EndsWith("_Move") || clip=="Tactical";
        if(!strideTurn){
            strideTurn=body.GetComponent<ThirdPersonStrideTurn>();
            if(!strideTurn)strideTurn=body.gameObject.AddComponent<ThirdPersonStrideTurn>();
        }
        strideTurn.jumping=catchDuringJump && !InAction && !cc.isGrounded;
        if(Turning)strideTurn.SuppressTurnRoot();
        if(gait) {
            Vector2 dir=velocity.normalized;
            strideAxis=wasGait ? Vector2.Lerp(strideAxis,dir,1-Mathf.Exp(-dt/.065f)) : dir;
            if(strideAxis.sqrMagnitude<.001f)strideAxis=dir;
            // Diagonals use a turned forward/backward stride instead of
            // averaging opposing leg swings. Fade to strafe near the sides.
            Vector2 axis=strideAxis.normalized;
            float angle=Mathf.Atan2(axis.x*Mathf.Sign(axis.y),Mathf.Abs(axis.y))*Mathf.Rad2Deg;
            float turn=angle*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(45,90,Mathf.Abs(angle))));
            strideTurn.yaw=Mathf.MoveTowards(strideTurn.yaw,turn,dt*460);
            float radians=strideTurn.yaw*Mathf.Deg2Rad;
            float sin=Mathf.Sin(radians),cos=Mathf.Cos(radians);
            body.SetFloat("Strafe",axis.x*cos-axis.y*sin);
            body.SetFloat("Forward",axis.y*cos+axis.x*sin);
            body.SetFloat("JogBlend",Mathf.InverseLerp(walk,run,speed),wasGait ? .035f : 0,dt);
        } else strideTurn.yaw=Mathf.MoveTowards(strideTurn.yaw,0,dt*420);
        if(playing!=clip){
            float blend = InAction ? .075f : .10f;
            if (clip.Contains("_Jump_")) blend=.045f;
            if (clip=="RunningSlide4UE5") blend=.14f;
            else if (playing=="RunningSlide4UE5" && cc.isGrounded) blend=.16f;
            if(InAction && clip!="Hang") body.SetFloat("ActionRate",1f/duration);
            if(gait && wasGait){
                var source = body.IsInTransition(0) ? body.GetNextAnimatorStateInfo(0) : body.GetCurrentAnimatorStateInfo(0);
                float phase=Mathf.Repeat(source.normalizedTime,1);
                body.CrossFade("Base Layer."+clip,.13f,0,phase);
            } else {
                // The first part of Jump_Start anticipates takeoff on the ground.
                // Start at push-off because Space already launched the capsule.
                float offset=clip.EndsWith("_Jump_Start") ? .14f : 0;
                body.CrossFadeInFixedTime("Base Layer."+clip,blend,0,offset);
            }
            playing=clip;
        }
        wasGait=gait;
    }
    static string Direction(Vector2 v){
        if(Mathf.Abs(v.x)>Mathf.Abs(v.y))return v.x>0?"R":"L";
        return v.y<0?"B":"F";
    }
    void Begin(string name,float seconds){
        jumpBuffer=edgeGrace=0;
        recoveryRemaining=0;
        catchDuringJump=false;
        moveSpecial=name;
        duration=seconds;
        elapsed=0;
    }
    void EndAction(){
        if(moveSpecial=="RunningSlide4UE5"){
            recoveryVelocity=horizontal;
            recoveryRemaining=recoveryDuration=Mathf.Max(.05f,slideSettings.recoveryTime);
        }
        moveSpecial="";
        cooldown=.18f;
    }
    float GroundDrop(Vector3 step,float dt){
        float stick=Mathf.Min(.04f,2*dt);
        float reach=Mathf.Min(.4f,step.magnitude+.035f);
        Vector3 feet=transform.position+step;
        // The bottom sphere rests above the plane under its centre on a ramp.
        // Include that clearance in probe length, never in allowed step depth.
        float minUp=Mathf.Max(.1f,Mathf.Cos(cc.slopeLimit*Mathf.Deg2Rad)-.001f);
        if(!Physics.Raycast(feet+Vector3.up*cc.radius,Vector3.down,out var hit,
                (cc.radius+cc.skinWidth)/minUp+reach,environment,QueryTriggerInteraction.Ignore)
            || hit.normal.y<minUp)
            return Mathf.Min(stick,gravity*dt*dt);
        float drop=feet.y-hit.point.y+cc.radius-(cc.radius+cc.skinWidth)/hit.normal.y;
        return drop>reach ? stick : Mathf.Clamp(drop+.015f,stick,reach);
    }
    bool SteepSupport(out Vector3 normal){
        normal=Vector3.up;
        float radius=cc.radius;
        Vector3 center=transform.position+Vector3.up*radius;
        // A vertical ray avoids the interpolated edge normals returned by
        // sphere casts on stairs. Check perpendicular distance to the plane.
        if(!Physics.Raycast(center+Vector3.up*.08f,Vector3.down,out var hit,1.6f,environment,
                QueryTriggerInteraction.Ignore))return false;
        float up=hit.normal.y;
        if(up<.1f || up>=Mathf.Cos(cc.slopeLimit*Mathf.Deg2Rad)-.001f)return false;
        float separation=(hit.distance-.08f)*up-radius;
        if(separation>cc.skinWidth+.035f || separation<-.10f)return false;
        // Beyond a crest the ray can see the ramp's back face while the
        // capsule is already moving away. Don't reset sprint speed to a slip.
        if(Vector3.Dot(horizontal,hit.normal)+vertical*up>.1f)return false;
        normal=hit.normal;
        return true;
    }
    bool Clear(Vector3 p,float h){
        float r=cc.radius-.02f;
        return !Physics.CheckCapsule(p+Vector3.up*(r+.05f),p+Vector3.up*(h-r),r,environment,QueryTriggerInteraction.Ignore);
    }

    bool Traverse(Vector3 f, bool catchOnly=false, float reach=1.05f){
        Vector3 p=transform.position;
        const QueryTriggerInteraction ignore=QueryTriggerInteraction.Ignore;
        float probeHeight=catchOnly ? .85f : .43f;
        if(!Physics.Raycast(p+Vector3.up*probeHeight,f,out var front,reach,environment,ignore))return false;
        if(Mathf.Abs(front.normal.y)>.3f)return false;
        Vector3 inward=-Vector3.ProjectOnPlane(front.normal,Vector3.up).normalized;
        Vector3 edge=new Vector3(front.point.x,p.y,front.point.z);
        if(!Physics.Raycast(edge+inward*.12f+Vector3.up*2.25f,Vector3.down,out var top,2f,environment,ignore))return false;
        float rise=top.point.y-p.y;
        if(rise<.45f || rise>2.1f || top.normal.y<.75f)return false;
        // Classify against takeoff height, but measure reach from the current
        // feet. Otherwise a high ledge becomes a mantle near the jump apex.
        bool high=rise>=1.6f || (catchOnly && top.point.y-takeoffY>=1.6f);
        if(catchOnly && (!high || Vector3.Dot(f,inward)<.45f))return false;
        edge.y=top.point.y;
        Vector3 landing=edge+inward*.46f;
        bool vault=!high && rise<1f;
        // Cross narrow obstacles only if there is ground and standing room beyond.
        if(!high && rise<=1.2f && Physics.Raycast(edge+inward*1.4f+Vector3.up*.18f,Vector3.down,out var far,
                rise+.5f,environment,ignore) && far.point.y<edge.y-.25f && far.normal.y>.75f &&
                Clear(far.point,1.82f)){
            landing=far.point;
            vault=true;
        } else if(!Physics.Raycast(landing+Vector3.up*.12f,Vector3.down,out var surface,.24f,environment,ignore)
                  || surface.normal.y<.75f)return false;
        hangPoint=edge-inward*.49f-Vector3.up*1.55f;
        if(high && !Clear(hangPoint,1.82f))return false;
        if(!high && (!Clear(landing,1.82f) || !Clear(p+Vector3.up*rise,1.82f)))return false;
        travel=inward;
        ledge=top.collider;
        from=p;
        to=landing;
        crest=edge.y+.06f;
        Begin(high?"Grab":vault?"Vault":"Mantle",high?.28f:vault?.7f:.86f);
        return true;
    }
    void FollowPath(){
        float t=Mathf.Clamp01(elapsed/duration);
        Vector3 goal;
        if(moveSpecial=="Hang")goal=hangPoint;
        else if(moveSpecial=="Grab")goal=Vector3.Lerp(from,hangPoint,Mathf.SmoothStep(0,1,t));
        else {
            float lift=moveSpecial=="Climb"?.5f:.35f;
            bool over=to.y<crest-.2f;
            float across=Mathf.InverseLerp(lift,over?.80f:1,t);
            goal=Vector3.Lerp(from,to,Mathf.SmoothStep(0,1,across));
            goal.y=Mathf.Lerp(from.y,crest,Mathf.SmoothStep(0,1,t/lift));
            if(t>.8f)goal.y=Mathf.Lerp(crest,to.y,Mathf.SmoothStep(0,1,(t-.8f)*5));
        }
        cc.Move(goal-transform.position);
        horizontal=Vector3.zero;
        vertical=0;
    }
    void LateUpdate(){
        if(!view)return;
        PositionCamera(Time.deltaTime);
        if(combat){
            combat.SetStowed(Traversing);
            combat.Tick(input,view,!InAction && !IsTacticalSprinting,aiming);
        }
    }

    void PositionCamera(float dt){
        var settings=cameraSettings;
        // Smooth framing independently of look input so the reticle stays responsive.
        aimBlend = Mathf.MoveTowards(aimBlend, aiming ? 1 : 0, dt * 6.5f);
        // Keep the lens and boom fixed through the slide. Carry that framing
        // into recovery so returning to sprint doesn't cause a second zoom.
        float framing = IsSprinting ? Mathf.InverseLerp(walk,run,movementSpeed) : 0;
        if (Sliding) framing=slideFraming;
        else if (recoveryRemaining>0 && IsSprinting)
            framing=Mathf.Lerp(slideFraming,1,Mathf.SmoothStep(0,1,1-recoveryRemaining/recoveryDuration));
        sprintBlend = Mathf.MoveTowards(sprintBlend, framing, dt * 4.5f);
        shoulderBlend = Mathf.MoveTowards(shoulderBlend, settings.leftShoulder ? -side : side, dt * 8f);
        float aim = Mathf.SmoothStep(0, 1, aimBlend);
        float sprint = Mathf.SmoothStep(0, 1, sprintBlend);
        float lateral = Mathf.Lerp(settings.shoulder, settings.aimShoulder, aim) * Mathf.SmoothStep(-1,1,(shoulderBlend+1)*.5f);
        float depth = Mathf.Lerp(Mathf.Lerp(settings.distance, settings.sprintDistance, sprint), settings.aimDistance, aim);
        float height = settings.height * cc.height/1.82f + aim * .065f;
        if (Sliding) {
            // Follow the crouch and rise of the pose, not the instantaneous
            // change in collider height. Stay low under a ceiling.
            float phase=Mathf.Clamp01(elapsed/duration);
            float lower=Mathf.SmoothStep(0,1,phase/.26f);
            float rise=phase>.58f && Clear(transform.position,1.82f)
                ? Mathf.SmoothStep(0,1,(phase-.58f)/.42f) : 0;
            height=settings.height-settings.slideDrop*lower*(1-rise);
        }
        camHeight = Mathf.SmoothDamp(camHeight,height,ref cameraHeightVelocity,.11f,3f,dt);
        Vector3 pivot = transform.position + Vector3.up * camHeight;
        var rot = Quaternion.Euler(pitch-(combat?combat.Kick:0),yaw,0);
        Vector3 offset = rot * new Vector3(lateral, 0, -depth);
        // Pull in immediately at obstacles, then ease back out when clear.
        float limit = 1f;
        if(Physics.SphereCast(pivot,.16f,offset.normalized,out var hit,offset.magnitude,environment,QueryTriggerInteraction.Ignore))
            limit = Mathf.Max(.02f, hit.distance-.035f)/offset.magnitude;
        cameraReach = Mathf.Min(limit, Mathf.MoveTowards(cameraReach, 1f, dt*3.5f));
        view.transform.SetPositionAndRotation(pivot+offset*cameraReach,rot);
        view.fieldOfView = Mathf.Lerp(Mathf.Lerp(settings.hipFov,settings.sprintFov,sprint),settings.aimFov,aim);
    }
}
}
