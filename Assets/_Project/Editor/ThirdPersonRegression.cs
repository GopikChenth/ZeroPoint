using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using ZeroPoint.ThirdPerson;
using Object = UnityEngine.Object;

namespace ZeroPoint.EditorTools
{
    public static class ThirdPersonRegression
    {
        // Keep the active scene and live player intact. Exercise the real
        // CharacterController and Animator on a temporary isolated platform.
        [MenuItem("Zero_Point/Test TPS Movement (Play Mode)")]
        public static void Run()
        {
            if (!Application.isPlaying) throw new InvalidOperationException("Enter Play mode first.");
            var failures = new List<string>();
            int count = 0;
            void Check(bool ok, string label)
            {
                count++;
                if (!ok) failures.Add(label);
            }
            var test = new GameObject("TPS movement test");
            test.transform.position = new Vector3(350, 100, 350);
            GameObject Box(Vector3 center, Vector3 size)
            {
                var box = new GameObject("Test surface");
                box.transform.SetParent(test.transform, false);
                box.transform.localPosition = center;
                box.AddComponent<BoxCollider>().size = size;
                return box;
            }
            try
            {
                var floor = Box(Vector3.down * .5f, new Vector3(40, 1, 40));
                var root = new GameObject("Test capsule");
                root.layer = 2;
                root.transform.SetParent(test.transform, false);
                var cc = root.AddComponent<CharacterController>();
                cc.height = 1.82f;
                cc.radius = .305f;
                cc.center = Vector3.up * .91f;
                cc.skinWidth = .025f;
                cc.minMoveDistance = .001f;
                var combat = Object.Instantiate(Resources.Load<ThirdPersonCombat>("ZeroPointLoadout"), root.transform, false);
                // A generic clip can load successfully even when its bone paths no longer resolve.
                var rig = combat.body.transform;
                Check(MannyRig.Find(rig, "head"),
                    "Loadout uses the Manny skeleton");
                var bound = new HashSet<AnimationClip>();
                foreach (var clip in combat.body.runtimeAnimatorController.animationClips)
                {
                    if (!bound.Add(clip)) continue;
                    var bindings = AnimationUtility.GetCurveBindings(clip);
                    bool valid = bindings.Length > 0;
                    foreach (var binding in bindings)
                    {
                        if ((binding.path == "COD" || binding.path.StartsWith("COD/", StringComparison.Ordinal)) && rig.Find(binding.path)) continue;
                        valid = false;
                        break;
                    }
                    Check(valid, "Manny animation bindings for " + clip.name);
                }
                combat.Equip(3);
                var motor = root.AddComponent<ThirdPersonMotor>();
                motor.captureCursor = false;
                motor.body = combat.body;
                motor.combat = combat;
                var profile = Resources.Load<ThirdPersonMovementProfile>("MW3MovementProfile");
                profile.ApplyTo(motor);
                const float dt = 1f / 60;
                void Tick(ThirdPersonInput input, int frames = 1)
                {
                    input.slot = -1;
                    Physics.SyncTransforms();
                    for (int i = 0; i < frames; ++i)
                    {
                        motor.Step(input, dt);
                        combat.body.Update(dt);
                    }
                }
                void Reset(Vector3 offset)
                {
                    cc.enabled = false;
                    root.transform.localPosition = offset;
                    cc.enabled = true;
                    Tick(default, 45);
                }
                void Motion(string expected) => Check(motor.CurrentMotion == expected,
                    "Expected " + expected + ", got " + motor.CurrentMotion);
                Reset(Vector3.zero);
                Motion("Unarmed_Idle_Ready");
                var jog = new ThirdPersonInput { move = Vector2.up, jog = true };
                Tick(new ThirdPersonInput { crouch = true });
                Tick(default, 40);
                Motion("Unarmed_Crouch_Idle");
                var idleHead = MannyRig.Find(rig, "head");
                var gaze = idleHead.rotation;
                float deviation = 0;
                for (int frame = 0; frame < 225; frame++)
                {
                    Tick(default);
                    deviation = Mathf.Max(deviation, Quaternion.Angle(gaze,idleHead.rotation));
                }
                Check(deviation < 2, $"Crouch idle head rotation {deviation:F2} degrees");
                Tick(new ThirdPersonInput { crouch = true });
                Tick(default, 40);
                int footLayer = combat.body.GetLayerIndex("Footwork");
                var pelvis = MannyRig.Find(rig,"pelvis");
                foreach (var startAxis in new[]{Vector2.left,Vector2.right,new Vector2(-1,-1),new Vector2(1,-1)})
                {
                    Reset(Vector3.zero);
                    foreach (var direction in new[]{startAxis,-startAxis,Vector2.zero})
                    {
                        float maxOffset=0;
                        for (int frame=0;frame<36;frame++)
                        {
                            Tick(new ThirdPersonInput { move=direction.normalized });
                            var offset=pelvis.position-cc.bounds.center;
                            maxOffset=Mathf.Max(maxOffset,offset.magnitude);
                        }
                        Check(maxOffset<.65f,$"Walk pelvis offset {startAxis} to {direction}: {maxOffset:F2} m");
                    }
                }
                foreach (var axis in new[]{Vector2.up,Vector2.right,Vector2.down,Vector2.left,
                    new Vector2(1,1),new Vector2(-1,1),new Vector2(-1,-1),new Vector2(1,-1)})
                {
                    Reset(Vector3.zero);
                    var walkInput = new ThirdPersonInput { move = axis.normalized };
                    Tick(walkInput,7);
                    var dir = (axis.y>0?"Fwd":axis.y<0?"Back":"")+(axis.x>0?"R":axis.x<0?"L":"");
                    var start = dir=="Back" ? "Start_Back" : dir=="FwdL" ? "Start_Fwd" : "WalkStart_"+dir;
                    Check(combat.body.GetCurrentAnimatorStateInfo(footLayer).IsName("Footwork."+start),"Walk start "+dir);
                    Tick(walkInput,24);
                    Check(combat.body.GetCurrentAnimatorClipInfo(0).Any(c=>c.clip.name=="MannyWalk_"+dir && c.weight>.8f),
                        "Unarmed directional walk "+dir);
                    Tick(default,7);
                    if(dir=="Back")Check(combat.body.GetCurrentAnimatorStateInfo(footLayer).IsName("Footwork.WalkStop_Back"),"Native back stop");
                    Tick(default,32);
                    Motion("Unarmed_Idle_Ready");
                }
                Reset(Vector3.zero);
                void CheckSprintDirection(string dir,Vector2 axis,bool tactical)
                {
                    Reset(Vector3.zero);
                    var runInput = new ThirdPersonInput { move=axis.normalized,sprint=true };
                    if(tactical)
                    {
                        Tick(runInput,7);
                        Tick(new ThirdPersonInput { move=axis.normalized },2);
                    }
                    Tick(runInput,41);
                    Motion(tactical ? "Unarmed_Tactical" : "Unarmed_Move");
                    var expected = (tactical ? "MannyTacSprint_" : "MannySprint_")+dir;
                    Check(motor.IsTacticalSprinting==tactical && motor.IsSprinting, "Sprint mode "+expected);
                    Check(combat.body.GetCurrentAnimatorClipInfo(0).Any(c=>c.clip.name==expected && c.weight>.90f),
                        "Sprint motion "+expected);
                    Check(Mathf.Abs(motor.CaptureState().movementSpeed-(tactical?profile.tacticalSpeed:profile.run))<.1f,
                        "Sprint capsule speed "+expected);
                    var footL=MannyRig.Find(rig,"foot_l");
                    var footR=MannyRig.Find(rig,"foot_r");
                    float leftLow=10,rightLow=10,leftHigh=-10,rightHigh=-10;
                    for(int i=0;i<40;i++){
                        Tick(runInput);
                        var lh=footL.position.y-rig.position.y;
                        var rh=footR.position.y-rig.position.y;
                        leftLow=Mathf.Min(leftLow,lh); rightLow=Mathf.Min(rightLow,rh);
                        leftHigh=Mathf.Max(leftHigh,lh); rightHigh=Mathf.Max(rightHigh,rh);
                    }
                    Check(leftLow>.04f && rightLow>.04f && leftLow<.20f && rightLow<.20f &&
                        leftHigh-leftLow>.08f && rightHigh-rightLow>.08f,
                        $"Sprint contacts {expected} L {leftLow:F2}-{leftHigh:F2} R {rightLow:F2}-{rightHigh:F2}");
                    if(tactical)
                    {
                        runInput.move=Vector2.right;
                        Tick(runInput,24);
                        Check(!motor.IsTacticalSprinting && motor.IsSprinting,"Side strafe exits tactical sprint");
                    }
                    Tick(default,38);
                    Motion("Unarmed_Idle_Ready");
                }
                foreach(var (dir,axis) in new[]{("Fwd",Vector2.up),("FwdL",new Vector2(-1,1)),
                    ("FwdR",Vector2.one),("L",Vector2.left),("R",Vector2.right),("Back",Vector2.down),
                    ("BackL",-Vector2.one),("BackR",new Vector2(1,-1))})
                {
                    CheckSprintDirection(dir,axis,false);
                    if(axis.y>0)CheckSprintDirection(dir,axis,true);
                }
                foreach(var axis in new[]{Vector2.up,new Vector2(-1,1).normalized,Vector2.one.normalized})
                {
                    Reset(Vector3.zero);
                    var fast = new ThirdPersonInput { move=axis, sprint=true };
                    Tick(fast,7);
                    Tick(new ThirdPersonInput { move=axis },2);
                    Tick(fast,35);
                    Motion("Unarmed_Tactical");
                    var pressC=fast;
                    pressC.crouch=true;
                    Tick(pressC);
                    Motion("Unarmed_Slide");
                    Check(!motor.IsTacticalSprinting && motor.IsSliding,"C exits tactical sprint "+axis);
                    Tick(fast,14);
                    Check(combat.body.GetCurrentAnimatorClipInfo(0).Any(c=>
                        AssetDatabase.GetAssetPath(c.clip).EndsWith("/Anim_ZP_TPP_Unarmed_Slide_Fwd_RM_001.fbx")
                        && c.weight>.9f),"Native unarmed slide "+axis);
                    Check(Vector3.Dot(root.transform.forward,motor.CaptureState().horizontal.normalized)>.99f,
                        "Slide faces travel "+axis);
                    fast.move=Vector2.up;
                    Tick(fast,15);
                    Check(Vector3.Dot(root.transform.forward,motor.CaptureState().horizontal.normalized)>.99f,
                        "Slide follows steering "+axis);
                    Tick(fast,70);
                    Check(!motor.IsSliding && motor.IsSprinting,"Slide recovers to sprint "+axis);
                }
                foreach(int sign in new[]{-1,1})
                {
                    Reset(Vector3.zero);
                    Tick(new ThirdPersonInput { move=Vector2.up, sprint=true },36);
                    Tick(new ThirdPersonInput { move=new Vector2(sign,1), sprint=true },7);
                    Check(combat.body.GetCurrentAnimatorStateInfo(footLayer).IsName("Footwork.SprintTurn_"+(sign<0?"L":"R")),
                        "Sprint turn "+sign);
                }
                Reset(Vector3.zero);
                Tick(jog, 3);
                Check(motor.Footwork == "Start_Fwd", "Forward start");
                Tick(jog, 60);
                Check(Mathf.Abs(combat.body.GetFloat("JogBlend") - .5f) < .02f, "Sustained jog");
                jog.move = Vector2.down;
                Tick(jog);
                Check(motor.Footwork == "Reverse_Fwd", "Moving reversal");
                Tick(jog, 60);
                Tick(default);
                Check(motor.Footwork == "Stop_Back", "Back stop");
                Tick(default, 30);
                Tick(new ThirdPersonInput { crouch = true });
                Tick(default, 24);
                Tick(new ThirdPersonInput { prone = true });
                Motion("Unarmed_CrouchToProne");
                Tick(default, 36);
                Motion("Unarmed_ProneIdle");
                var ceiling = Box(root.transform.localPosition + Vector3.up * 1.45f, new Vector3(3,.2f,3));
                Tick(new ThirdPersonInput { prone = true });
                Check(motor.IsProne, "Blocked stand");
                Tick(new ThirdPersonInput { crouch = true });
                Motion("Unarmed_ProneToCrouch");
                Tick(default, 36);
                Motion("Unarmed_Crouch_Idle");
                ceiling.SetActive(false);
                Tick(new ThirdPersonInput { crouch = true });
                Tick(default, 30);
                Tick(new ThirdPersonInput { look = Vector2.right * 170 });
                Check(motor.Footwork == "Pivot180Right", "Stationary turn");
                Tick(default, 45);
                Check(Vector3.Dot(root.transform.forward, Vector3.back) > .98f, "Turn angle");
                Tick(new ThirdPersonInput { look = Vector2.left * 170 });
                Tick(default, 45);
                Reset(Vector3.right * 2);
                floor.transform.localPosition += Vector3.right * .25f;
                floor.transform.localRotation = Quaternion.Euler(0, 12, 0);
                Tick(default);
                Check(Vector3.Distance(root.transform.localPosition,
                    Vector3.right * .25f + floor.transform.localRotation * Vector3.right * 2) < .08f, "Platform carry");
                Check(Mathf.Abs(Mathf.DeltaAngle(root.transform.eulerAngles.y, 12)) < 1, "Platform yaw");
                Motion("Unarmed_Idle_Ready");
                floor.transform.localPosition = Vector3.down * .5f;
                floor.transform.localRotation = Quaternion.identity;
                Tick(default);
                Reset(Vector3.zero);
                void Contact(string side, string label)
                {
                    var snapshot = motor.CaptureState();
                    var wrist = MannyRig.Find(rig,"hand_"+side);
                    var knuckle = MannyRig.Find(wrist,"middle_01_"+side);
                    var palm = (wrist.position+knuckle.position)*.5f;
                    float depth = Vector3.Dot(palm-snapshot.ledgeLip,snapshot.travel);
                    Check(Mathf.Abs(palm.y-snapshot.ledgeLip.y-.034f)<.018f && Mathf.Abs(depth)<.035f,
                        $"{label} {side} palm contact height {palm.y-snapshot.ledgeLip.y:F3} depth {depth:F3}");
                }
                foreach (float height in new[] { .7f, 1.05f, 1.18f, 1.45f, 1.9f })
                {
                    var wall = Box(new Vector3(0,height/2,.85f), new Vector3(3,height,.3f));
                    if (height > 1.6f) wall.GetComponent<BoxCollider>().size = new Vector3(3,height,1);
                    else if (height>1.1f)
                    {
                        wall.transform.localPosition = new Vector3(0,height/2,1.7f);
                        wall.GetComponent<BoxCollider>().size = new Vector3(3,height,2);
                    }
                    Tick(new ThirdPersonInput { move = Vector2.up, jump = true });
                    Motion(height < .83f ? "Unarmed_VaultLow" : height < 1.1f ? "Unarmed_Vault" : height < 1.24f ? "Unarmed_Mantle" : height < 1.6f ? "Unarmed_MantleHigh" : "Unarmed_Grab");
                    for(int frame=0;frame<64;frame++)
                    {
                        Tick(default);
                        if (!motor.Traversing) continue;
                        combat.body.SendMessage("LateUpdate");
                        motor.SendMessage("LateUpdate");
                        var traversalState=motor.CaptureState();
                        float t=traversalState.elapsed/traversalState.duration;
                        if (height>1.6f && t>.72f || height<1.6f && t>.32f && t<.55f)
                        {
                            Contact("l",motor.CurrentMotion);
                            if(height>1.1f)Contact("r",motor.CurrentMotion);
                        }
                    }
                    if (height > 1.6f)
                    {
                        Motion("Unarmed_Hang");
                        Contact("l","Hanging");
                        Contact("r","Hanging");
                        foreach (var direction in new[] { Vector2.zero, Vector2.right, Vector2.left })
                        {

                            for (int frame = 0; frame < 64; frame++)
                            {
                                Tick(new ThirdPersonInput { move = direction });
                                combat.body.SendMessage("LateUpdate");
                                motor.SendMessage("LateUpdate");

                            }
                            Motion(direction.x == 0 ? "Unarmed_Hang" : direction.x > 0 ? "Unarmed_ShimmyR" : "Unarmed_ShimmyL");
                            Check(combat.body.GetCurrentAnimatorClipInfoCount(0) > 0,
                                motor.CurrentMotion + " has a ledge motion");
                        }
                        Tick(new ThirdPersonInput { crouch = true });
                    }
                    else Check(root.transform.localPosition.z > (height>1.1f ? .95f : 1.5f) && !motor.Traversing,
                        "Cleared obstacle " + height);
                    wall.SetActive(false);
                    Reset(Vector3.zero);
                }
                Reset(Vector3.up * 2.5f);
                Motion("Unarmed_HardLand");
                Check(motor.LastLanding == "Heavy", "Impact threshold");
                var sprint = new ThirdPersonInput { move = Vector2.up, sprint = true };
                void CheckLanding(int slot, bool heavy, bool keepMoving)
                {
                    combat.Equip(slot);
                    Reset(Vector3.zero);
                    Tick(sprint, 24);
                    Check(Mathf.Abs(motor.CaptureState().horizontal.magnitude - profile.run) < .01f,
                        "Sprint reaches profile speed, slot " + slot);
                    var launch = sprint;
                    launch.jump = true;
                    Tick(launch);
                    if (heavy)
                    {
                        cc.enabled = false;
                        root.transform.position += Vector3.up * 2.5f;
                        cc.enabled = true;
                    }
                    for (int i = 0; i < 90 && !cc.isGrounded; i++) Tick(sprint);
                    var contact = root.transform.position;
                    var label = combat.Body + (heavy ? " heavy" : " soft") + (keepMoving ? " moving" : " stop");
                    Check(cc.isGrounded && motor.CaptureState().landTime > 0 &&
                        motor.LastLanding == (heavy ? "Heavy" : "Soft"), label + " touchdown");
                    if (keepMoving)
                    {
                        Check(motor.CurrentMotion.EndsWith("_Move"), label + " lands in stride");
                        bool continuous = true;
                        for (int frame = 0; frame < (heavy ? 18 : 10); frame++)
                        {
                            var beforeStep = root.transform.position;
                            Tick(sprint);
                            continuous &= motor.IsSprinting && motor.CurrentMotion.EndsWith("_Move") &&
                                root.transform.position.z - beforeStep.z > profile.run * dt * .97f;
                        }
                        Check(continuous, label + " carries sprint through every landing tick");
                    }
                    else
                    {
                        Tick(default, 36);
                        Check(motor.CaptureState().landTime <= 0 &&
                            Vector3.ProjectOnPlane(root.transform.position - contact, Vector3.up).magnitude < .002f,
                            label + " no coast after release");
                        Check(!motor.IsSprinting, label + " exits sprint");
                    }
                }
                for (int slot = 0; slot < 4; slot++) CheckLanding(slot, false, true);
                CheckLanding(3, true, true);
                CheckLanding(3, false, false);
                CheckLanding(0, true, false);
                combat.Equip(3);
                var earlySlide = sprint;
                earlySlide.crouch = true;
                var hop = sprint;
                hop.jump = hop.jumpHeld = true;
                Reset(Vector3.back * 12);
                Tick(sprint, 24);
                Tick(earlySlide);
                Check(motor.IsSliding, "Slide begins on C");
                Tick(earlySlide);
                Check(!motor.IsSliding && cc.isGrounded && motor.IsSprinting, "Second C cancels during entry");
                Tick(sprint, 20);
                Tick(earlySlide);
                Tick(new ThirdPersonInput { move = Vector2.up });
                Tick(sprint);
                Check(!motor.IsSliding && cc.isGrounded && motor.IsSprinting, "Fresh sprint cancels during entry");
                Tick(sprint, 20);
                Tick(earlySlide);
                Check(motor.IsSliding, "Slide before immediate jump");
                Tick(hop);
                Check(!motor.IsSliding && !cc.isGrounded && motor.CaptureState().vertical > 0,
                    "Jump cancels slide on the first tick");
                hop.ClearEdges();
                int contacts = 0;
                bool maintained = true;
                for (int frame = 0; frame < 100; frame++)
                {
                    bool landed = cc.isGrounded;
                    Tick(hop);
                    if (landed && !cc.isGrounded) contacts++;
                    maintained &= motor.CaptureState().horizontal.magnitude > .97f * profile.run;
                }
                Check(contacts == 3 && maintained, "Hold jump for three consecutive hops at sprint speed");
                Tick(sprint, 40);
                Check(cc.isGrounded, "Releasing jump stops the hop chain");
                Reset(Vector3.zero);
                Tick(sprint, 24);
                var tap = sprint;
                tap.jump = true;
                Tick(tap);
                Tick(sprint, 23);
                Tick(tap);
                Tick(sprint, 10);
                Check(!cc.isGrounded && motor.CaptureState().vertical > 0, "Pre-landing jump tap queues a hop");
                // Slide -> jump should crossfade smoothly straight into flight
                // (skipping the standing takeoff crouch) with slideToJumpBlend.
                Reset(Vector3.zero);
                Tick(sprint, 25);
                var slideInput = sprint;
                slideInput.crouch = true;
                Tick(slideInput);
                Motion("Unarmed_Slide");
                Tick(sprint, 10);
                var jumpInput = sprint;
                jumpInput.jump = true;
                Tick(jumpInput);
                Motion("Unarmed_Jump_Airborne");
                Check(combat.body.IsInTransition(0), "Slide to jump crossfading");
                var jumpTransition = combat.body.GetAnimatorTransitionInfo(0);
                Check(Mathf.Abs(jumpTransition.duration - motor.slideToJumpBlend) < .03f,
                    "Slide to jump blend duration " + jumpTransition.duration);
                // Jump -> buffered slide before touchdown should chain cleanly.
                Tick(sprint, 10);
                bool buffered = false;
                for (int i = 0; i < 40; ++i)
                {
                    var air = sprint;
                    if (!buffered && !cc.isGrounded && i >= 8 && root.transform.localPosition.y < .35f)
                    {
                        air.crouch = true;
                        buffered = true;
                    }
                    Tick(air);
                    if (motor.CurrentMotion == "Unarmed_Slide") break;
                }
                Motion("Unarmed_Slide");
                Check(buffered, "Buffered slide triggered from jump");
                Check(combat.body.IsInTransition(0), "Jump to slide crossfading");
                var slideTransition = combat.body.GetAnimatorTransitionInfo(0);
                Check(Mathf.Abs(slideTransition.duration - motor.jumpToSlideBlend) < .03f,
                    "Jump to slide blend duration " + slideTransition.duration);
                // Also verify Rifle slide -> jump blends smoothly into Rifle_Jump_Flight.
                combat.Equip(0);
                Reset(Vector3.zero);
                Tick(sprint, 25);
                Tick(slideInput);
                Motion("RunningSlide4UE5");
                Tick(sprint, 10);
                Tick(jumpInput);
                Motion("Rifle_Jump_Flight");
                Check(combat.body.IsInTransition(0), "Rifle slide to jump crossfading");
                var rifleJumpTransition = combat.body.GetAnimatorTransitionInfo(0);
                Check(Mathf.Abs(rifleJumpTransition.duration - motor.slideToJumpBlend) < .03f,
                    "Rifle slide to jump blend duration " + rifleJumpTransition.duration);
                combat.Equip(3);
                Reset(Vector3.zero);
                // --- MWIII check 1: Slide-fire (Tac-Stance default; Tactical Pads full ADS + extra distance) ---
                var camObj = new GameObject("TestCamera");
                camObj.transform.SetParent(test.transform, false);
                var testCam = camObj.AddComponent<Camera>();
                motor.view = testCam;
                var motorLate = typeof(ThirdPersonMotor).GetMethod("LateUpdate",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                void TickWithLate(ThirdPersonInput input, int frames = 1)
                {
                    input.slot = -1;
                    Physics.SyncTransforms();
                    for (int i = 0; i < frames; ++i)
                    {
                        motor.Step(input, dt);
                        combat.body.Update(dt);
                        motorLate.Invoke(motor, null);
                    }
                }
                Reset(Vector3.zero);
                motor.Step(new ThirdPersonInput {slot=4},dt);
                TickWithLate(default,16);
                Motion("Knife_Idle_Ready");
                Check(combat.KnifeEquipped && combat.KnifeProp && combat.KnifeProp.activeInHierarchy &&
                    combat.KnifeProp.transform.parent==MannyRig.Find(rig,"hand_r"),"Slot 5 knife grip");
                Check(bound.Count(c=>c.name.StartsWith("Knife_"))==54,"54 knife clips");
                var knifeSave=combat.CaptureState();
                combat.Equip(3);
                Check(!combat.KnifeProp.activeSelf,"Unarmed hides blade");
                combat.RestoreState(knifeSave);
                Check(combat.KnifeEquipped && combat.KnifeProp.activeSelf,"Knife state restored");
                var blade=combat.KnifeProp.transform;
                var elbow=MannyRig.Find(rig,"lowerarm_r");
                Check(Vector3.Dot(blade.forward,(elbow.position-blade.position).normalized)<.25f &&
                    blade.GetComponent<MeshFilter>().sharedMesh.vertexCount>0,"Knife blade clears forearm");
                foreach(int sign in new[]{-1,1}){
                    Tick(new ThirdPersonInput{look=Vector2.right*(sign*90f/motor.cameraSettings.sensitivity)});
                    Motion(sign<0?"Knife_TurnLeft_90":"Knife_TurnRight_90");
                    Tick(default,40);
                }
                TickWithLate(new ThirdPersonInput{pressed=true});
                TickWithLate(default,8);
                Check(combat.MeleeActive && combat.body.GetCurrentAnimatorStateInfo(1).IsName("Upper.Knife_Melee"),"Knife stab");
                TickWithLate(default,55);
                foreach(var (direction,label) in new[]{(Vector2.up,"Fwd"),(Vector2.right,"R"),(Vector2.left,"L"),
                    (Vector2.down,"Back"),(Vector2.one,"FwdR"),(-Vector2.one,"BackL"),
                    (new Vector2(-1,1),"FwdL"),(new Vector2(1,-1),"BackR")})
                {
                    Reset(Vector3.zero);
                    foreach(string mode in new[]{"Walk","Run","Sprint","CrouchWalk","ProneCrawl"}){
                        if(mode=="CrouchWalk"){
                            Tick(default,25);
                            Tick(new ThirdPersonInput{crouch=true});
                            Motion("Knife_Crouch_Entry");
                            Tick(default,30);
                            Motion("Knife_Crouch_Idle");
                        }
                        if(mode=="ProneCrawl"){
                            Tick(default,25);
                            Tick(new ThirdPersonInput{crouch=true});
                            Motion("Knife_Crouch_Exit");
                            Tick(default,30);
                            Tick(new ThirdPersonInput{prone=true});
                            Motion("Knife_StandToProne");
                            Tick(default,40);
                            Motion("Knife_ProneIdle");
                        }
                        Tick(new ThirdPersonInput{move=direction.normalized,jog=mode=="Run",sprint=mode=="Sprint"},40);
                        string take=mode=="Sprint"?"Knife_Sprint"+label:"Knife_"+mode+"_"+label+"_InPlace";
                        Check(combat.body.GetCurrentAnimatorClipInfo(0).Any(c=>c.clip.name==take && c.weight>.85f),"Knife gait "+take+" "+motor.CurrentMotion);
                        Check(Vector3.Distance(pelvis.position,cc.bounds.center)<.8f,"Knife pelvis "+take);
                    }
                    TickWithLate(default,18);
                    TickWithLate(new ThirdPersonInput{melee=true});
                    TickWithLate(default,10);
                    Motion("Knife_ProneStrike");
                    TickWithLate(default,55);
                    Tick(new ThirdPersonInput{prone=true});
                    Motion("Knife_ProneToStand");
                    Tick(default,40);
                }
                Reset(Vector3.zero);
                Tick(sprint,7);
                Tick(new ThirdPersonInput{move=Vector2.up},2);
                Tick(sprint,38);
                Motion("Knife_Tactical");
                Tick(slideInput);
                Motion("Knife_Slide");
                Tick(default,100);
                var shoulderL=MannyRig.Find(rig,"upperarm_l");
                var shoulderR=MannyRig.Find(rig,"upperarm_r");
                foreach(int slideSlot in new[]{3,4})
                foreach(var axis in new[]{Vector2.up,Vector2.one.normalized,new Vector2(-1,1).normalized}){
                    combat.Equip(slideSlot);
                    Reset(Vector3.zero);
                    var approach=new ThirdPersonInput{move=axis,sprint=true};
                    Tick(approach,35);
                    var enter=approach;
                    enter.crouch=true;
                    Tick(enter);
                    Motion(slideSlot==4?"Knife_Slide":"Unarmed_Slide");
                    float maxYaw=0,exitYaw=0;
                    for(int frame=0;frame<85;frame++){
                        Tick(approach);
                        var shoulders=Vector3.ProjectOnPlane(shoulderR.position-shoulderL.position,Vector3.up);
                        float yaw=Vector3.Angle(root.transform.right,shoulders);
                        if(frame>=10 && motor.IsSliding)maxYaw=Mathf.Max(maxYaw,yaw);
                        if(frame>=10 && !motor.IsSliding)exitYaw=Mathf.Max(exitYaw,yaw);
                    }
                    Debug.Log($"Slide yaw slot {slideSlot} {axis}: peak {maxYaw:F1}, recovery {exitYaw:F1}");
                    Check(maxYaw<(slideSlot==4?18:32) && exitYaw<65,"Slide heading through recovery "+slideSlot+" "+axis);
                }
                Reset(Vector3.zero);
                Tick(sprint,30);
                Tick(new ThirdPersonInput{prone=true,sprint=true,move=Vector2.up});
                Motion("Knife_DiveToProne");
                Tick(default,75);
                Tick(new ThirdPersonInput{prone=true});
                Tick(default,55);
                combat.Equip(0);
                motor.slideSettings.tacticalPads = false;
                Reset(Vector3.zero);
                TickWithLate(sprint, 25);
                TickWithLate(slideInput);
                Check(motor.IsSliding, "Slide started for Tac-Stance");
                var slideAimFire = sprint;
                slideAimFire.aim = true;
                slideAimFire.fire = true;
                slideAimFire.pressed = true;
                int shotsBefore = combat.shots;
                TickWithLate(slideAimFire, 25);
                Check(motor.IsTacStance && !motor.IsAiming, "Slide default uses Tac-Stance");
                Check(combat.shots > shotsBefore, "Can fire mid-slide in Tac-Stance");
                float normalSlideStart = 0;
                motor.slideSettings.tacticalPads = true;
                Reset(Vector3.zero);
                TickWithLate(sprint, 25);
                TickWithLate(slideInput);
                int padFrames = 0;
                while (motor.IsSliding && padFrames < 120)
                {
                    var padAim = sprint; padAim.aim = true;
                    TickWithLate(padAim);
                    if (padFrames == 4) Check(motor.IsAiming && !motor.IsTacStance, "Tactical Pads enables full ADS mid-slide");
                    padFrames++;
                    normalSlideStart += dt;
                }
                Check(normalSlideStart > motor.slideSettings.duration * 1.15f,
                    "Tactical Pads extends slide duration: " + normalSlideStart);
                motor.slideSettings.tacticalPads = false;

                // --- MWIII check 2: Distinct sprint-to-fire & tac-sprint-to-fire delays ---
                Check(combat.items[1].sprintToFire < combat.items[0].sprintToFire &&
                    combat.items[0].sprintToFire < combat.items[2].sprintToFire,
                    "Distinct sprint-to-fire delays (Pistol < Rifle < Shotgun)");
                Check(combat.items[1].tacSprintToFire < combat.items[0].tacSprintToFire &&
                    combat.items[0].tacSprintToFire < combat.items[2].tacSprintToFire,
                    "Distinct tac-sprint-to-fire delays (Pistol < Rifle < Shotgun)");
                combat.Equip(0);
                Reset(Vector3.zero);
                TickWithLate(sprint, 10);
                TickWithLate(new ThirdPersonInput { move = Vector2.up }, 2);
                TickWithLate(sprint, 20);
                Check(motor.IsTacticalSprinting, "Entered tac sprint");
                var tapFire = sprint; tapFire.pressed = true;
                int beforeTacShot = combat.shots;
                TickWithLate(tapFire);
                Check(!motor.IsTacticalSprinting, "Firing exits tac sprint");
                Check(!motor.CanFireWeapon && combat.shots == beforeTacShot, "Tac-sprint-to-fire delays Rifle shot");
                TickWithLate(sprint, 22);
                Check(combat.shots > beforeTacShot, "Buffered Rifle shot fires after tac-sprint-to-fire");

                // --- MWIII check 3: Dolphin dive sprint-momentum launch + airborne arc ---
                Reset(Vector3.zero);
                TickWithLate(sprint, 25);
                var diveStart = root.transform.localPosition;
                var diveIn = sprint; diveIn.prone = true;
                TickWithLate(diveIn);
                Check(motor.IsDiving && motor.IsDiveAirborne, "Dolphin dive launches airborne");
                Motion("Rifle_DiveToProne");
                float maxDiveY = 0;
                float firstFrameSpeed = (root.transform.localPosition - diveStart).magnitude / dt;
                Check(firstFrameSpeed > motor.run, "Dolphin dive launches faster than normal sprint: " + firstFrameSpeed);
                for (int i = 0; i < 45; ++i)
                {
                    TickWithLate(default);
                    if (i == 8 || i == 26) Motion("Rifle_DiveToProne");
                    maxDiveY = Mathf.Max(maxDiveY, root.transform.localPosition.y);
                }
                Check(maxDiveY > .15f, "Dolphin dive has airborne arc: " + maxDiveY);
                Check(motor.IsProne && !motor.IsDiving, "Dolphin dive finishes prone");

                // Stand back up from prone before running the ledge-hang check.
                TickWithLate(new ThirdPersonInput { prone = true });
                TickWithLate(default, 40);
                Check(!motor.IsProne, "Stood up from dolphin dive prone");

                // --- MWIII check 4: Ledge hang, shimmy, pistol draw/aim (looking up), drop & climb ---
                combat.Equip(0);
                Reset(Vector3.zero);
                var hangWall = Box(new Vector3(0, .95f, 1.25f), new Vector3(6, 1.9f, 1));
                TickWithLate(new ThirdPersonInput { move = Vector2.up, jump = true });
                TickWithLate(default, 30);
                Motion("Unarmed_Hang");
                Check(combat.Body == "Pistol", "Hanging with Rifle draws Pistol");
                var hangAim = new ThirdPersonInput { aim = true, look = Vector2.up * 30 };
                TickWithLate(hangAim, 20);
                Check(motor.HangDrawTime >= .239f && motor.IsAiming, "One-handed pistol drawn and aimed while hanging");
                var hangFire = hangAim; hangFire.pressed = true;
                int beforeHangShot = combat.shots;
                TickWithLate(hangFire);
                Check(combat.shots > beforeHangShot, "Can fire pistol while hanging and aiming upward");
                var beforeShimmy = root.transform.localPosition;
                TickWithLate(new ThirdPersonInput { move = Vector2.right }, 18);
                Check(root.transform.localPosition.x > beforeShimmy.x + .12f, "Shimmy right while hanging");
                TickWithLate(new ThirdPersonInput { prone = true });
                Check(!motor.Traversing, "Ctrl drops cleanly from hang");
                TickWithLate(default, 10);
                Check(combat.Body == "Rifle", "Dropping restores Rifle");
                hangWall.SetActive(false);

                // --- MWIII check 5: Slide cancel does NOT refill TacticalCharge (default MWIII rule) ---
                motor.refillTacticalOnSlideCancel = false;
                combat.Equip(0);
                Reset(Vector3.zero);
                TickWithLate(sprint, 10);
                TickWithLate(new ThirdPersonInput { move = Vector2.up }, 2);
                TickWithLate(sprint, 45);
                Check(motor.IsTacticalSprinting && motor.TacticalCharge < .85f, "Tac sprint drained before slide cancel");
                TickWithLate(slideInput);
                TickWithLate(sprint, 8);
                float chargeBeforeCancel = motor.TacticalCharge;
                var cancelJump = sprint; cancelJump.jump = true;
                TickWithLate(cancelJump);
                Check(motor.TacticalCharge <= chargeBeforeCancel + .02f && motor.TacticalCharge < .95f,
                    "MWIII slide cancel does not refill TacticalCharge: " + motor.TacticalCharge);

                // --- MWIII check 6: Snappy grounded hop (~0.5-0.6 m apex) ---
                Reset(Vector3.zero);
                float maxHopY = 0;
                TickWithLate(new ThirdPersonInput { jump = true });
                for (int i = 0; i < 40; ++i)
                {
                    TickWithLate(default);
                    maxHopY = Mathf.Max(maxHopY, root.transform.localPosition.y);
                }
                Check(maxHopY >= .50f && maxHopY <= .62f, "Grounded hop apex in 0.5-0.62 m: " + maxHopY);

                // --- MWIII check 7: Per-weapon tac-sprint speed & duration multipliers ---
                Check(combat.items[1].tacSprintSpeedMultiplier > combat.items[0].tacSprintSpeedMultiplier &&
                    combat.items[0].tacSprintSpeedMultiplier > combat.items[2].tacSprintSpeedMultiplier,
                    "Distinct tac-sprint speed multipliers (Pistol > Rifle > Shotgun)");
                Check(combat.items[1].tacSprintDurationMultiplier > combat.items[0].tacSprintDurationMultiplier &&
                    combat.items[0].tacSprintDurationMultiplier > combat.items[2].tacSprintDurationMultiplier,
                    "Distinct tac-sprint duration multipliers (Pistol > Rifle > Shotgun)");

                // --- MWIII check 8: Auto-Tac-Sprint & SlideOnly/DiveOnly toggles ---
                motor.autoTacSprint = true;
                Reset(Vector3.zero);
                TickWithLate(new ThirdPersonInput { move = Vector2.up }, 15);
                Check(motor.IsTacticalSprinting, "Auto-Tac-Sprint activates from forward move alone");
                combat.Equip(3);
                TickWithLate(new ThirdPersonInput { move = Vector2.up, prone = true });
                Check(motor.IsDiving && motor.IsDiveAirborne, "Ctrl dives from automatic tac sprint");
                Motion("Unarmed_DiveToProne");
                TickWithLate(default, 10);
                Motion("Unarmed_DiveToProne");
                TickWithLate(default, 36);
                Motion("Unarmed_ProneIdle");
                TickWithLate(new ThirdPersonInput { prone = true });
                TickWithLate(default, 40);
                combat.Equip(0);
                motor.autoTacSprint = false;
                motor.slideDiveBehavior = ThirdPersonSlideDiveBehavior.SlideOnly;
                Reset(Vector3.zero);
                TickWithLate(sprint, 20);
                var ctrlWhileSprint = sprint; ctrlWhileSprint.prone = true;
                TickWithLate(ctrlWhileSprint);
                Check(motor.IsSliding && !motor.IsDiving, "SlideOnly turns Ctrl while sprinting into slide");
                motor.slideDiveBehavior = ThirdPersonSlideDiveBehavior.DiveOnly;
                Reset(Vector3.zero);
                TickWithLate(sprint, 20);
                TickWithLate(slideInput);
                Check(motor.IsDiving && !motor.IsSliding, "DiveOnly turns C while sprinting into dive");
                TickWithLate(default, 45);
                TickWithLate(new ThirdPersonInput { prone = true });
                TickWithLate(default, 40);
                motor.slideDiveBehavior = ThirdPersonSlideDiveBehavior.Combined;

                // --- MWIII check 9: Deterministic multiplayer snapshot / rollback / replay ---
                Reset(Vector3.zero);
                TickWithLate(sprint, 15);
                var snap = motor.CaptureState();
                var combatSnap = combat.CaptureState();
                ThirdPersonInput[] replay = new ThirdPersonInput[40];
                for (int i = 0; i < replay.Length; ++i)
                {
                    var inp = sprint;
                    if (i == 5) inp.crouch = true;
                    if (i == 16) inp.jump = true;
                    if (i == 20) inp.look = new Vector2(4, 0);
                    replay[i] = inp;
                    TickWithLate(inp);
                }
                var firstEnd = motor.CaptureState();
                var firstCombatEnd = combat.CaptureState();
                motor.RestoreState(in snap);
                combat.RestoreState(in combatSnap);
                for (int i = 0; i < replay.Length; ++i) TickWithLate(replay[i]);
                var secondEnd = motor.CaptureState();
                var secondCombatEnd = combat.CaptureState();
                Check(Vector3.Distance(firstEnd.position, secondEnd.position) < .001f,
                    "Rollback replay matches position: " + Vector3.Distance(firstEnd.position, secondEnd.position));
                Check(Mathf.Abs(Mathf.DeltaAngle(firstEnd.yaw, secondEnd.yaw)) < .01f &&
                    Mathf.Abs(firstEnd.tacticalCharge - secondEnd.tacticalCharge) < .0001f &&
                    firstEnd.action == secondEnd.action &&
                    firstEnd.tick == secondEnd.tick &&
                    Mathf.Abs(firstCombatEnd.clock - secondCombatEnd.clock) < .0001f,
                    "Rollback replay matches yaw, charge, action, tick, and combat clock");
                // Remote proxy accepts state cleanly without local HUD/cursor takeover.
                motor.controlMode = ThirdPersonControlMode.RemoteProxy;
                combat.isLocalPlayer = false;
                motor.ApplyRemoteState(in secondEnd);
                Check(motor.controlMode == ThirdPersonControlMode.RemoteProxy && !combat.isLocalPlayer,
                    "RemoteProxy mode accepts network snapshot");
                motor.controlMode = ThirdPersonControlMode.Local;
                combat.isLocalPlayer = true;

                // --- MP readiness check 10: Compact input wire serialization round-trip ---
                var wireIn = new ThirdPersonInput {
                    tick = 42, move = new Vector2(.5f, -.75f), look = new Vector2(12.34f, -5.67f),
                    jump = true, jumpHeld = true, sprint = true, aim = true, fire = true, pressed = true, slot = 2, cycle = -1
                };
                var packet = ThirdPersonInputPacket.Pack(in wireIn);
                ThirdPersonInput wireOut;
                using (var ms = new System.IO.MemoryStream()) {
                    using (var bw = new System.IO.BinaryWriter(ms, System.Text.Encoding.UTF8, true)) packet.WriteTo(bw);
                    ms.Position = 0;
                    using (var br = new System.IO.BinaryReader(ms)) wireOut = ThirdPersonInputPacket.ReadFrom(br).Unpack();
                }
                Check(wireOut.tick == 42 && wireOut.jump && wireOut.jumpHeld && wireOut.sprint && wireOut.aim && wireOut.fire &&
                    wireOut.pressed && wireOut.slot == 2 && wireOut.cycle == -1 &&
                    Vector2.Distance(wireIn.move, wireOut.move) < .001f &&
                    Vector2.Distance(wireIn.look, wireOut.look) < .02f,
                    "Input packet wire round-trip");

                // --- MP readiness check 11: Deterministic per-shot spread PRNG ---
                uint rngA = ThirdPersonCombat.HashSeed(7, 100, 3);
                uint rngB = ThirdPersonCombat.HashSeed(7, 100, 3);
                uint rngC = ThirdPersonCombat.HashSeed(7, 101, 3);
                var dA = ThirdPersonCombat.DeterministicSpreadDisk(ref rngA);
                var dB = ThirdPersonCombat.DeterministicSpreadDisk(ref rngB);
                var dC = ThirdPersonCombat.DeterministicSpreadDisk(ref rngC);
                Check(dA == dB && dA != dC, "Deterministic per-shot spread PRNG");

                // --- MP readiness check 12: Remote snapshot interpolation buffer ---
                var remoteBuf = new ThirdPersonRemoteBuffer(16);
                remoteBuf.Push(new ThirdPersonMotorState { tick = 10, position = Vector3.zero, yaw = 0 });
                remoteBuf.Push(new ThirdPersonMotorState { tick = 20, position = new Vector3(5, 0, 0), yaw = 90 });
                Check(remoteBuf.Sample(15f, out var mid) &&
                    Mathf.Abs(mid.position.x - 2.5f) < .001f &&
                    Mathf.Abs(Mathf.DeltaAngle(mid.yaw, 45f)) < .01f,
                    "Remote snapshot interpolation midpoint");

                // --- MP readiness check 13: Full-slot combat rollback & ThirdPersonReconciler ---
                combat.items[0].ammo = 17; combat.items[1].ammo = 6; combat.items[2].ammo = 4;
                var allSlotSnap = combat.CaptureState();
                combat.Equip(2);
                combat.items[0].ammo = 1; combat.items[1].ammo = 1; combat.items[2].ammo = 0;
                combat.RestoreState(in allSlotSnap);
                Check(combat.items[0].ammo == 17 && combat.items[1].ammo == 6 && combat.items[2].ammo == 4,
                    "Full-slot combat ammo restored across rollback");

                motor.playerId = 42;
                combat.ownerId = 42;
                combat.ownerRoot = root.transform;
                combat.Equip(0);
                Reset(Vector3.zero);
                var reconciler = new ThirdPersonReconciler(64);
                ThirdPersonMotorState authTick10 = default;
                int replayEvents = 0;
                System.Action<ThirdPersonShotEvent> onShot = _ => replayEvents++;
                combat.OnShotFired += onShot;
                for (int i = 0; i < 30; ++i)
                {
                    var inp = sprint;
                    if (i == 12) inp.crouch = true;
                    if (i == 22) inp.jump = true;
                    TickWithLate(inp);
                    var st = motor.CaptureState();
                    var cs = combat.CaptureState();
                    reconciler.RecordLocalTick(in inp, in st, in cs);
                    if (i == 10) authTick10 = st;
                }
                replayEvents = 0;
                var corrected = authTick10;
                corrected.position += Vector3.right * .5f;
                var beforePos = motor.transform.position;
                bool reconciled = reconciler.Reconcile(in corrected, motor, dt);
                combat.OnShotFired -= onShot;
                Check(reconciled && reconciler.LastReplayedTicks == 19 && replayEvents == 0 &&
                    Mathf.Abs((motor.transform.position.x - beforePos.x) - .5f) < .005f,
                    $"Server reconciliation replayed {reconciler.LastReplayedTicks} ticks cleanly (dx={motor.transform.position.x - beforePos.x:F3})");

                // --- MP readiness check 14: IThirdPersonDamageable tracks attackerId ---
                var dmgTargetObj = Box(new Vector3(0, 1, 2), new Vector3(1, 2, 1));
                var dmgTarget = dmgTargetObj.AddComponent<ThirdPersonTarget>();
                ((IThirdPersonDamageable)dmgTarget).ApplyDamage(25f, 99u, dmgTargetObj.transform.position, Vector3.forward);
                Check(dmgTarget.LastAttackerId == 99u && Mathf.Approximately(dmgTarget.points, 75f),
                    "IThirdPersonDamageable records attackerId and applies damage");
                dmgTargetObj.SetActive(false);

                // Exercise the render-frame input path, including frames with
                // no simulation step and frames with multiple catch-up steps.
                Reset(Vector3.zero);
                combat.Equip(1);
                combat.items[1].ammo=6;
                var advance=typeof(ThirdPersonMotor).GetMethod("AdvanceFrame",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                void Frame(ThirdPersonInput value,float seconds){
                    value.slot=-1;
                    advance.Invoke(motor,new object[]{value,seconds});
                    combat.body.Update(seconds);
                    motorLate.Invoke(motor,null);
                }
                motor.useFixedTick=true;
                motor.tickRate=64;
                const float tick=1f/64;
                Frame(default,tick);
                float heading=testCam.transform.eulerAngles.y;
                int before=combat.shots;
                Frame(new ThirdPersonInput{look=Vector2.right*8,pressed=true},tick*.5f);
                Check(Mathf.Abs(Mathf.DeltaAngle(heading,testCam.transform.eulerAngles.y)-8)<.02f,
                    "Camera responds between ticks");
                Check(combat.shots==before,"Button press waits for simulation");
                Frame(default,2.5f*tick);
                Check(combat.shots==before+1,"Tap survives multiple steps in one frame");
                Frame(default,tick*.5f);
                Check(combat.shots==before+1,"No repeated shot between ticks");
                Frame(default,tick*.5f);
                Check(Mathf.Abs(Mathf.DeltaAngle(heading,motor.CaptureState().yaw)-8)<.02f,
                    "Mouse delta consumed once");
                combat.Equip(3);
                for(int i=0;i<64;i++)Frame(new ThirdPersonInput{move=Vector2.one},tick);
                // At 45 degrees the walk and jog loops travel about 1.84 and
                // 4.0 m/s at normal playback. A slower walk can use a rate below 1.
                float diagonalStride=Mathf.Lerp(1.84f,4f,2*combat.body.GetFloat("JogBlend"));
                float diagonalSpeed=motor.CaptureState().movementSpeed;
                Check(Mathf.Abs(combat.body.GetFloat("Strafe")-.707f)<.025f &&
                    Mathf.Abs(combat.body.GetFloat("Forward")-.707f)<.025f &&
                    Mathf.Abs(diagonalSpeed-profile.walk)<.04f &&
                    Mathf.Abs(combat.body.GetFloat("GaitRate")*diagonalStride-diagonalSpeed)<.05f,
                    "Diagonal gait follows capsule speed");
                for(int i=0;i<8;i++)Frame(default,tick);
                Check(motor.CaptureState().horizontal.sqrMagnitude<.001f,"Walk stops within 125 ms");
                for(int i=0;i<32;i++)Frame(sprint,tick);
                var steer=sprint;
                steer.look=Vector2.right*5;
                for(int i=0;i<18;i++)Frame(steer,tick);
                var steered=motor.CaptureState();
                Check(Vector3.Angle(steered.horizontal,Quaternion.Euler(0,steered.yaw,0)*Vector3.forward)<1 &&
                    steered.horizontal.magnitude>motor.run*.98f,"Ground sprint follows a 90 degree camera turn");

                Reset(Vector3.zero);
                combat.Equip(0);
                for(int i=0;i<64;i++)Frame(default,tick);
                var calm=testCam.transform.rotation;
                var boom=testCam.transform.position;
                var recoil=combat.CaptureState();
                recoil.kick=4;
                recoil.sideKick=1;
                combat.RestoreState(recoil);
                Frame(default,tick);
                Check(Quaternion.Angle(calm,testCam.transform.rotation)<.9f &&
                    Quaternion.Angle(calm,testCam.transform.rotation)>.7f,"Camera recoil at 20 percent");
                Check(Vector3.Distance(boom,testCam.transform.position)<.001f,"Recoil leaves camera boom steady");
                motor.cameraSettings.cameraRecoil=0;
                Frame(default,tick);
                Check(Quaternion.Angle(calm,testCam.transform.rotation)<.05f && combat.Kick>0,"Camera recoil can be disabled independently");

                var ik=combat.body.gameObject.AddComponent<ThirdPersonFootIK>();
                var solve=typeof(ThirdPersonFootIK).GetMethod("Solve",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                var hips=MannyRig.Find(combat.body.transform, "pelvis");
                var lf=MannyRig.Find(hips, "foot_l");
                var rf=MannyRig.Find(hips, "foot_r");
                // One raised tread under just the left boot.
                var step=Box(lf.position-test.transform.position,Vector3.one);
                step.transform.position=new Vector3(lf.position.x,test.transform.position.y+.08f,lf.position.z);
                step.transform.rotation=root.transform.rotation;
                step.GetComponent<BoxCollider>().size=new Vector3(.18f,.16f,.5f);
                Physics.SyncTransforms();
                for(int i=0;i<45;i++){
                    ik.SendMessage("Update");
                    combat.body.Update(tick);
                    solve.Invoke(ik,new object[]{tick});
                }
                Check(ik.LeftPlanted && ik.RightPlanted,"Idle feet stay planted on different treads");
                Check(Mathf.Abs(lf.position.y-rf.position.y-.16f)<.035f,"Left foot conforms to a 16 cm step");
                step.SetActive(false);
                var leftBall = MannyRig.Find(lf, "ball_l");
                var rightBall = MannyRig.Find(rf, "ball_r");
                float SoleHeight(Transform foot, Transform ball) =>
                    Mathf.Min(foot.position.y - .08f, ball.position.y - .01f) - combat.body.transform.position.y;
                void CheckGaitFeet(int slot, string label, bool sprinting)
                {
                    ik.SendMessage("Update");
                    combat.Equip(slot);
                    Reset(Vector3.zero);
                    var input = new ThirdPersonInput { move = Vector2.up, sprint = sprinting };
                    float swingHeight = sprinting ? .10f : .045f;
                    bool leftContacts = false, rightContacts = false;
                    bool leftSwings = false, rightSwings = false, clearSwing = true;
                    float maxHipChange = 0, previousDrop = 0;
                    float minY = float.PositiveInfinity, maxY = float.NegativeInfinity;
                    float lastY = 0, lastDelta = 0, maxJolt = 0;
                    var head = MannyRig.Find(hips, "head");
                    Vector2 low = Vector2.one, high = -Vector2.one;
                    for (int frame = 0; frame < 105; frame++)
                    {
                        ik.SendMessage("Update");
                        Tick(input);
                        float leftHeight = SoleHeight(lf, leftBall);
                        float rightHeight = SoleHeight(rf, rightBall);
                        float animatedHip = hips.position.y;
                        solve.Invoke(ik, new object[] { dt });
                        float hipDrop = hips.position.y - animatedHip;
                        if (frame >= 30)
                            maxHipChange = Mathf.Max(maxHipChange, Mathf.Abs(hipDrop - previousDrop));
                        previousDrop = hipDrop;
                        if (frame < 25) continue;
                        float y = head.position.y - combat.body.transform.position.y;
                        minY = Mathf.Min(minY, y);
                        maxY = Mathf.Max(maxY, y);
                        float delta = y - lastY;
                        if (frame > 27) maxJolt = Mathf.Max(maxJolt, Mathf.Abs(delta - lastDelta));
                        lastDelta = delta;
                        lastY = y;
                        var heights = new Vector2(leftHeight, rightHeight);
                        low = Vector2.Min(low, heights);
                        high = Vector2.Max(high, heights);
                        leftContacts |= ik.LeftPlanted;
                        rightContacts |= ik.RightPlanted;
                        if (leftHeight >= swingHeight)
                        {
                            leftSwings = true;
                            clearSwing &= !ik.LeftPlanted && SoleHeight(lf, leftBall) >= leftHeight - .03f;
                        }
                        if (rightHeight >= swingHeight)
                        {
                            rightSwings = true;
                            clearSwing &= !ik.RightPlanted && SoleHeight(rf, rightBall) >= rightHeight - .03f;
                        }
                    }
                    string sample = $" ({motor.CurrentMotion}, sole range {low:F3} to {high:F3}, speed {motor.CaptureState().movementSpeed:F2})";
                    if (slot == 3 && !sprinting)
                    {
                        Check(maxY - minY < .045f, $"Walking head travel {maxY - minY:F4} m");
                        Check(maxJolt < .006f, $"Walking vertical step change {maxJolt:F4} m per frame");
                    }
                    Check(leftContacts && rightContacts, label + " plants both feet across the gait cycle" + sample);
                    Check(leftSwings && rightSwings && clearSwing, label + " leaves both swing feet free" + sample);
                    Check(maxHipChange < .002f, label + " flat-ground IK hip correction changed by " + maxHipChange + " m");
                }
                foreach (var loadout in new[] { (3, "Unarmed"), (0, "Rifle"), (1, "Pistol") })
                {
                    CheckGaitFeet(loadout.Item1, loadout.Item2 + " walk", false);
                    CheckGaitFeet(loadout.Item1, loadout.Item2 + " sprint", true);
                }
                ik.enabled=false;
                combat.Equip(0);
                Reset(Vector3.zero);

                // Exercise the actual scene's arm rig without taking over its camera.
                var sourceArms=Object.FindAnyObjectByType<ZeroPoint.Player.FirstPersonArms>(FindObjectsInactive.Include);
                if(sourceArms)
                {
                    var overlayObject=new GameObject("Test arms overlay");
                    overlayObject.transform.SetParent(testCam.transform,false);
                    var overlay=overlayObject.AddComponent<Camera>();
                    overlay.enabled=false;
                    var arms=Object.Instantiate(sourceArms,overlay.transform,false);
                    arms.enabled=false;
                    arms.gameObject.SetActive(false);
                    arms.viewCamera=overlay;
                    var prop=combat.items[0].visual.GetComponentInChildren<Renderer>(true);
                    var skin=motor.body.GetComponentInChildren<Renderer>();
                    var originalLayer=prop.gameObject.layer;
                    var shadows=skin.shadowCastingMode;
                    int ammo=combat.items[0].ammo;
                    Check(motor.SetFirstPerson(true) && overlay.enabled && arms.gameObject.activeSelf &&
                        skin.shadowCastingMode==UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly &&
                        prop.gameObject.layer==arms.gameObject.layer,"First-person arms and weapons on overlay");
                    Frame(default,tick);
                    Check(Vector3.ProjectOnPlane(testCam.transform.position-root.transform.position,Vector3.up).magnitude<.01f &&
                        combat.items[0].ammo==ammo,"First-person camera at eye position preserves ammo");
                    var wrist=MannyRig.Find(arms.transform, "hand_r");
                    for(int id=0;id<combat.items.Length;id++)
                    {
                        combat.Equip(id);
                        Frame(default,tick);
                        var item=combat.items[id];
                        var held=item.visual.transform;
                        Check(wrist && Vector3.Distance(wrist.position,held.position-held.rotation*item.localOffset)<.004f,
                            item.label+" first-person grip stays on the prop");
                    }
                    combat.Equip(3);
                    Frame(default,tick);
                    Check(testCam.transform.InverseTransformPoint(wrist.position).z>.1f,
                        "Unarmed first-person wrist stays in front of the camera");
                    combat.Equip(4);
                    for(int i=0;i<24;i++)Frame(default,tick);
                    var fpBlade=wrist.Find("Field Knife");
                    Check(fpBlade && fpBlade.gameObject.activeInHierarchy &&
                        Vector3.Dot(fpBlade.forward,testCam.transform.forward)>.75f &&
                        testCam.transform.InverseTransformPoint(fpBlade.position).z>.1f,
                        "First-person knife faces forward on the right hand");
                    combat.Equip(3);
                    Frame(default,tick);
                    Check(!fpBlade.gameObject.activeSelf,"Unarmed hides first-person knife");
                    Check(motor.SetFirstPerson(false) && !overlay.enabled && !arms.gameObject.activeSelf &&
                        prop.gameObject.layer==originalLayer && skin.shadowCastingMode==shadows,
                        "Third-person rendering restored after view change");
                }

                // The prone pose must stay braced when the standing fire take
                // would otherwise rotate the chest and drop the gun underground.
                combat.suppressEffects=true;
                Reset(Vector3.zero);
                // The previous ledge test looks straight up. Start this test
                // looking just below the horizon to exercise near convergence.
                TickWithLate(new ThirdPersonInput {
                    look=Vector2.up*(motor.CaptureState().pitch-6f)/motor.cameraSettings.sensitivity
                });
                TickWithLate(new ThirdPersonInput { prone=true });
                TickWithLate(default,50);
                var proneAim=new ThirdPersonInput { aim=true };
                for(int id=0;id<combat.items.Length;id++)
                {
                    combat.Equip(id);
                    var gun=combat.items[id];
                    gun.ammo=gun.capacity;
                    var muzzle=gun.visual.transform;
                    TickWithLate(default,55);
                    Check(motor.IsProne && Vector3.Dot(muzzle.forward,root.transform.forward)>.90f,
                        gun.label+" prone ready points forward");
                    TickWithLate(proneAim,35);
                    // The shoulder camera and muzzle converge at the surface
                    // under the reticle, which can be close when lying down.
                    Vector3 AimPoint()
                    {
                        var ray=new Ray(testCam.transform.position,testCam.transform.forward);
                        return Physics.Raycast(ray,out var hit,gun.range,combat.targets,QueryTriggerInteraction.Ignore)
                            ? hit.point : ray.GetPoint(gun.range);
                    }
                    var aimPoint=AimPoint();
                    Check(Vector3.Angle(muzzle.forward,aimPoint-muzzle.position)<1,
                        gun.label+" prone ADS aligned with reticle");
                    var start=muzzle.position;
                    var shot=proneAim;
                    shot.pressed=true;
                    TickWithLate(shot);
                    bool steady=gun.ammo==gun.capacity-1;
                    for(int frame=0;frame<12;frame++)
                    {
                        TickWithLate(proneAim);
                        steady &= Vector3.Distance(start,muzzle.position)<.08f &&
                            muzzle.position.y>root.transform.position.y+.15f &&
                            Vector3.Angle(muzzle.forward,aimPoint-muzzle.position)<5;
                    }
                    Check(steady,gun.label+" prone firing holds shoulder and muzzle alignment");
                    TickWithLate(new ThirdPersonInput{aim=true,move=Vector2.up},30);
                    Check(Vector3.Angle(muzzle.forward,AimPoint()-muzzle.position)<1 &&
                        combat.body.GetLayerWeight(1)<.01f,gun.label+" prone crawl keeps aim");
                    if(gun.label!="Pistol")
                    {
                        // Reproduce the over-shoulder view where the reticle
                        // hits the floor beside the character's head.
                        var headBone=MannyRig.Find(hips, "head");
                        void SetPitch(float degrees) => TickWithLate(new ThirdPersonInput {
                            look=Vector2.up*(motor.CaptureState().pitch-degrees)/motor.cameraSettings.sensitivity
                        });
                        bool ClearStock()
                        {
                            var headCenter=headBone.position+root.transform.up*.09f;
                            var heading=Vector3.ProjectOnPlane(muzzle.forward,Vector3.up);
                            return Vector3.Dot(muzzle.position-headCenter,muzzle.right)>.135f &&
                                Vector3.Angle(heading,root.transform.forward)<16;
                        }
                        SetPitch(66.75f);
                        TickWithLate(default,35);
                        Check(ClearStock(),gun.label+" prone stock clears head while looking down");
                        TickWithLate(proneAim,30);
                        TickWithLate(shot);
                        bool clear=ClearStock();
                        for(int frame=0;frame<60;frame++)
                        {
                            TickWithLate(new ThirdPersonInput{aim=true,move=Vector2.up});
                            clear &= ClearStock();
                        }
                        Check(clear,gun.label+" stock stays outside head during steep aim, fire and crawl");
                        SetPitch(6);
                        TickWithLate(default,30);
                    }
                    TickWithLate(new ThirdPersonInput{reload=true});
                    TickWithLate(default,50);
                    Check(combat.Reloading && muzzle.position.y>root.transform.position.y+.15f,
                        gun.label+" prone reload stays above the floor");
                }
                TickWithLate(new ThirdPersonInput { prone=true });
                TickWithLate(default,45);
                motor.view = null;
                Object.Destroy(camObj);

                combat.Equip(3);
                Reset(Vector3.zero);
                foreach (string key in new[] { "RaiseFirst","Equip","ADSIn","ADSOut","HipFire","ADSFire",
                    "Inspect","Melee","Reload","ReloadEmpty","ReloadFast","ReloadEmptyFast" })
                    Check(combat.body.HasState(1,Animator.StringToHash("Upper.Shotgun_"+key)), "Shotgun " + key);
            }
            finally
            {
                test.SetActive(false);
                Object.Destroy(test);
            }
            if (failures.Count > 0) throw new InvalidOperationException(string.Join(", ", failures));
            Debug.Log($"TPS movement passed {count} checks");
        }
    }
}
