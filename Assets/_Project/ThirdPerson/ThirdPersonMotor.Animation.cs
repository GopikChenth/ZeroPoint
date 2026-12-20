using UnityEngine;
using ArmChain = ZeroPoint.Player.RifleHoldPose.ArmChain;

namespace ZeroPoint.ThirdPerson
{
    public sealed partial class ThirdPersonMotor
    {
        [Header("Landing")]
        [Min(3)] public float heavyLandingSpeed=7f;
        public string LastLanding {get;private set;}
        float airTime, landTime, landLength, stanceTime, turnTime, turnStart, turnDelta;
        bool lastCrouch, turnedLow;
        string poseSet;
        int landingLayer=-1, recoveryLayer=-1, aimLayer=-1;
        bool Turning => turnTime>0;
        bool Pivoting => Turning && Mathf.Abs(turnDelta)>135;
        int footworkLayer=-1;
        float stepTime;
        Vector2 previousIntent, previousStride;
        public string Footwork {get;private set;}

        Transform hangSpine, leftKnuckle, rightKnuckle, leftIndex, leftLittle;
        Transform thumbBase, thumbTip;
        Transform[] leftHandPoints,rightHandPoints;
        Transform leftHeel,rightHeel,leftToe,rightToe;
        ArmChain hangLeft, hangRight;

        void AlignTraversalPose()
        {
            if(!Traversing || !strideTurn || !strideTurn.TravelRoot)return;
            if(moveSpecial=="Climb"){
                // The upright capsule must rise outside the wall. The tucked
                // body follows the exported climb, moving in during the pull.
                var root=strideTurn.TravelRoot;
                var delta=strideTurn.AnimatedTravel;
                float phase=Mathf.Clamp01(elapsed/duration);
                // Keep the braced foot against the face until it retracts.
                float pull=Mathf.SmoothStep(0,1,(phase-.33f)/.20f);
                float stand=Mathf.SmoothStep(0,1,(phase-.56f)/.44f);
                float distance=Vector3.Dot(to-from,travel);
                float approach=Mathf.Max(0,distance-.58f);
                float forward=delta.z+approach*(.53f*pull+.47f*stand);
                var position=from+travel*forward;
                position.y=Mathf.Lerp(from.y,to.y,delta.y/1.56f);
                root.position+=(position-transform.position)*Mathf.SmoothStep(0,1,(1-phase)/.12f);
                return;
            }
            bool vault=moveSpecial=="Vault";
            bool high=playing!=null && playing.EndsWith("_MantleHigh");
            if(!vault && moveSpecial!="Mantle")return;

            // Distances in metres measured on the Generic unarmed takes.
            // Read the blended pose so the correction follows Animator timing.
            Vector3 motion=strideTurn.AnimatedTravel;
            float t=Mathf.Clamp01(elapsed/duration);
            Vector3 target;
            if(vault){
                // The supporting palm passes the lip at 1.91 m of a 3.63 m vault.
                float along=motion.z;
                target=along<1.91f ? Vector3.Lerp(from,ledgeLip,along/1.91f)
                                   : Vector3.Lerp(ledgeLip,to,(along-1.91f)/1.72f);
                float peak=playing=="Unarmed_VaultLow"?.72f:lowVault?.80f:1.10f;
                float arc=Mathf.Clamp01(motion.y/peak);
                float floor=Mathf.Lerp(from.y,to.y,Mathf.SmoothStep(0,1,(along-1.91f)/.48f));
                target.y=Mathf.Lerp(floor,ledgeLip.y,arc);
                // On a solid platform the trailing foot unfolds above the top.
                if(to.y>=crest-.2f){
                    if(!lowVault)
                        target.y+=.20f*Mathf.SmoothStep(0,1,(t-.56f)/.14f)*Mathf.SmoothStep(0,1,(1-t)/.2f);
                    target+=travel*(.15f*Mathf.SmoothStep(0,1,(t-.46f)/.16f)*Mathf.SmoothStep(0,1,(1-t)/.38f));
                }
            } else {
                // Both mantle takes begin at the wall and finish 46 cm inboard.
                var start=Vector3.Lerp(from,ledgeLip,Mathf.SmoothStep(0,1,t/.37f));
                target=Vector3.Lerp(start,to,motion.z/.46f);
                target.y=Mathf.Lerp(from.y,to.y,motion.y/(high?1.47f:1.02f));
                // Match the supporting hand to intermediate ledge heights,
                // then release before the feet take the weight.
                if(EnsureTraversalBones()){
                    float plant=Mathf.SmoothStep(0,1,(t-.16f)/.16f)*Mathf.SmoothStep(0,1,(.72f-t)/.16f);
                    float wristHeight=hangLeft.Wrist.position.y-transform.position.y;
                    target.y+=plant*Mathf.Clamp(ledgeLip.y+.055f-wristHeight-target.y,-.20f,.20f);
                }
            }
            // Release any residual offset before locomotion takes over.
            strideTurn.TravelRoot.position+=(target-transform.position)*Mathf.SmoothStep(0,1,(1-t)/.10f);
            if(!ledge || !EnsureTraversalBones())return;
            if(vault || t>.18f){
                // The capsule clears the box before the trailing leg unfolds.
                // Probe each sole independently, including the floor beyond it.
                float lift=Mathf.Max(SoleLift(leftHeel,.10f),SoleLift(rightHeel,.10f));
                lift=Mathf.Max(lift,Mathf.Max(SoleLift(leftToe,.03f),SoleLift(rightToe,.03f)));
                strideTurn.TravelRoot.position+=Vector3.up*lift;
                if(!vault){
                    // Pin the supporting palm after the foot clearance pass.
                    float contact=Mathf.SmoothStep(0,1,(t-.18f)/.12f)*Mathf.SmoothStep(0,1,(.70f-t)/.15f);
                    var palm=ledgeLip+Vector3.Cross(travel,Vector3.up)*.30f+travel*.13f;
                    if(contact>0 && Physics.Raycast(palm+Vector3.up*.12f,Vector3.down,out var rim,.21f,
                        environment,QueryTriggerInteraction.Ignore) && rim.normal.y>.75f){
                        PlantMantleHand(rim,contact);
                    }
                }
            }
            if(high && leftHeel){
                // The knee rises across the support hand on release. Guide
                // the whole hand outside the knee until the leg straightens.
                float release=Mathf.SmoothStep(0,1,(t-.57f)/.16f)*Mathf.SmoothStep(0,1,(.98f-t)/.13f);
                if(release>0){
                    var outside=Vector3.Cross(travel,Vector3.up);
                    var knee=leftHeel.parent.position;
                    float shift=0;
                    foreach(var point in leftHandPoints)
                        shift=Mathf.Max(shift,.145f-Vector3.Dot(point.position-knee,outside));
                    var wrist=hangLeft.Wrist;
                    hangLeft.Place(wrist.position+outside*(shift*release),wrist.rotation);
                }
            }
            if(high && playing!=null && playing.EndsWith("_MantleHigh")){
                // The trailing hand sweeps from in front of the pelvis to
                // behind it. Route the fingers around the outside of the hip.
                var right=Vector3.Cross(Vector3.up,travel);
                var hip=hangSpine.parent.position;
                // The leading knee swings out farther than the hip on entry.
                float knee=rightHeel ? Vector3.Dot(rightHeel.parent.position-hip,right) : 0;
                float width=Mathf.Max(.245f,knee+.155f);
                float shift=0;
                foreach(var point in rightHandPoints){
                    var d=point.position-hip;
                    float front=Mathf.Abs(Vector3.Dot(d,travel));
                    float clearance=width*Mathf.SmoothStep(0,1,(.47f-front)/.13f);
                    shift=Mathf.Max(shift,clearance-Vector3.Dot(d,right));
                }
                var wrist=hangRight.Wrist;
                float weight=Mathf.SmoothStep(0,1,(t-.08f)/.16f)*Mathf.SmoothStep(0,1,(.96f-t)/.16f);
                if(shift*weight>0)hangRight.Place(wrist.position+right*(shift*weight),wrist.rotation);
                // A straight arm cannot reach farther sideways. Sweep back
                // from the shoulder while the knee passes in front of it.
                float sweep=Mathf.SmoothStep(0,1,(t-.13f)/.15f)*Mathf.SmoothStep(0,1,(.57f-t)/.14f);
                var reach=wrist.position-wrist.parent.parent.position;
                var around=right*.15f+Vector3.up*.08f-travel*.28f;
                if(sweep>0)hangRight.Swing(Quaternion.FromToRotation(reach,reach+around*sweep));
            }
            if(vault && lowVault && playing!=null && playing.EndsWith("_VaultLow")){
                // Match the rail take's support palm to the actual obstacle.
                float contact=Mathf.SmoothStep(0,1,(t-.22f)/.15f)*Mathf.SmoothStep(0,1,(.64f-t)/.14f);
                var wrist=hangLeft.Wrist;
                var palm=leftKnuckle.position;
                var offset=travel*(.14f-Vector3.Dot(palm-ledgeLip,travel))
                    +Vector3.up*(ledgeLip.y+.025f-palm.y);
                if(contact>0)hangLeft.Place(wrist.position+Vector3.ClampMagnitude(offset,.32f)*contact,wrist.rotation);
            }
            ClearPalm(hangLeft,leftHandPoints);
            ClearPalm(hangRight,rightHandPoints);
        }

        void PlantMantleHand(RaycastHit rim,float contact)
        {
            var wrist=hangLeft.Wrist;
            var palm=leftKnuckle.position-wrist.position;
            var align=Quaternion.identity;
            if(leftIndex && leftLittle){
                var normal=Vector3.Cross(palm,leftIndex.position-leftLittle.position);
                if(Vector3.Dot(normal,rim.normal)<0)normal=-normal;
                var tilt=Quaternion.AngleAxis(8,Vector3.Cross(rim.normal,travel));
                align=Quaternion.RotateTowards(Quaternion.identity,
                    tilt*Quaternion.FromToRotation(normal,rim.normal),38);
            }
            var target=rim.point+rim.normal*.034f-align*palm;
            var rotation=align*wrist.rotation;
            // A straight elbow cannot push the palm any lower. Roll the
            // torso into the brace, then reach the remaining distance from
            // the clavicle without stretching either arm bone.
            float shortfall=Vector3.Distance(target,hangLeft.ClampReach(target));
            var shoulder=wrist.parent.parent;
            var clavicle=shoulder.parent;
            float roll=Mathf.Clamp((shortfall-.025f)*140,0,12)*contact;
            hangSpine.rotation=Quaternion.AngleAxis(roll,travel)*hangSpine.rotation;
            shortfall=Vector3.Distance(target,hangLeft.ClampReach(target));
            var reach=Quaternion.FromToRotation(shoulder.position-clavicle.position,target-clavicle.position);
            clavicle.rotation=Quaternion.RotateTowards(Quaternion.identity,reach,
                Mathf.Min(24,shortfall*490)*contact)*clavicle.rotation;
            hangLeft.Place(Vector3.Lerp(wrist.position,target,contact),
                Quaternion.Slerp(wrist.rotation,rotation,contact));
            // The authored thumb curls below the palm. Open it against the
            // surface before the penetration pass lifts the entire hand.
            if(thumbBase && thumbTip){
                var thumb=thumbTip.position-thumbBase.position;
                var flat=Vector3.ProjectOnPlane(thumb,rim.normal);
                if(flat.sqrMagnitude>.00001f && Vector3.Dot(thumb,rim.normal)<0){
                    var spread=Quaternion.FromToRotation(thumb,flat);
                    thumbBase.rotation=Quaternion.Slerp(Quaternion.identity,spread,contact)*thumbBase.rotation;
                }
            }
        }

        void RelaxJumpArms()
        {
            if(!body || !playing.StartsWith("Unarmed_Jump_") || !EnsureTraversalBones())return;
            // The jump reverses a landing with both arms flared. Swing at
            // the shoulder, retaining the elbow bend and the wrist pose.
            var hip=hangSpine.parent.position;
            void Guide(ArmChain arm,float side)
            {
                var wrist=arm.Wrist;
                var shoulder=wrist.parent.parent.position;
                var offset=transform.InverseTransformDirection(wrist.position-hip);
                float excess=side*offset.x-.27f;
                if(excess<=0)return;
                float weight=Mathf.SmoothStep(0,1,excess/.15f);
                offset.x=side*.27f;
                offset.y=Mathf.Lerp(offset.y,side<0?.16f:-.04f,.65f);
                offset.z=Mathf.Lerp(offset.z,side<0?.32f:-.10f,.75f);
                var direction=hip+transform.TransformDirection(offset)-shoulder;
                var swing=Quaternion.FromToRotation(wrist.position-shoulder,direction);
                arm.Swing(Quaternion.Slerp(Quaternion.identity,swing,weight));
            }
            Guide(hangLeft,-1);
            Guide(hangRight,1);
        }

        float SoleLift(Transform bone,float clearance)
        {
            if(!bone)return 0;
            Vector3 p=bone.position;
            var origin=new Vector3(p.x,crest+.04f,p.z);
            float floor=Vector3.Dot(p-ledgeLip,travel)<0 ? from.y : to.y;
            if(Physics.Raycast(origin,Vector3.down,out var hit,origin.y-Mathf.Min(from.y,to.y)+.15f,
                environment,QueryTriggerInteraction.Ignore) && hit.normal.y>.7f)floor=hit.point.y;
            return Mathf.Max(0,floor+clearance-p.y);
        }

        void ClearPalm(ArmChain arm,Transform[] points)
        {
            float up=0,back=0;
            foreach(var bone in points){
                var delta=bone.position-ledgeLip;
                float depth=Vector3.Dot(delta,travel)+.016f;
                float lift=(bone==arm.Wrist?.045f:.018f)-delta.y;
                if(depth<=0 || lift<=0)continue;
                up=Mathf.Max(up,lift);
                back=Mathf.Max(back,depth);
            }
            if(up<=0)return;
            // While reaching from below, keep fingers outside the face. Once
            // above it, lift the entire arm enough to clear the top surface.
            var correction=up>back+.04f ? -travel*back : Vector3.up*up;
            arm.Place(arm.Wrist.position+correction,arm.Wrist.rotation);
        }

        bool EnsureTraversalBones()
        {
            if(!hangSpine){
                hangSpine=body.transform.Find("Armature/root/pelvis/spine_01");
                if(!hangSpine)return false;
                var chest=hangSpine.Find("spine_02/spine_03");
                if(!chest)return false;
                hangLeft=new ArmChain(chest.Find("clavicle_l"),"l");
                hangRight=new ArmChain(chest.Find("clavicle_r"),"r");
                if(!hangLeft.IsValid || !hangRight.IsValid)return false;
                leftKnuckle=hangLeft.Wrist.Find("middle_01_l");
                leftIndex=hangLeft.Wrist.Find("index_01_l");
                leftLittle=hangLeft.Wrist.Find("pinky_01_l");
                thumbBase=hangLeft.Wrist.Find("thumb_01_l");
                thumbTip=thumbBase ? thumbBase.Find("thumb_02_l/thumb_03_l") : null;
                rightKnuckle=hangRight.Wrist.Find("middle_01_r");
                leftHandPoints=hangLeft.Wrist.GetComponentsInChildren<Transform>();
                rightHandPoints=hangRight.Wrist.GetComponentsInChildren<Transform>();
                leftHeel=hangSpine.parent.Find("thigh_l/calf_l/foot_l");
                rightHeel=hangSpine.parent.Find("thigh_r/calf_r/foot_r");
                if(leftHeel)leftToe=leftHeel.Find("ball_l");
                if(rightHeel)rightToe=rightHeel.Find("ball_r");
            }
            return leftKnuckle && rightKnuckle;
        }

        void AlignLedgeHands()
        {
            if(!body || !ledge || playing==null ||
                (!playing.EndsWith("_Grab") && !playing.EndsWith("_Hang") && !playing.EndsWith("_Climb")) ||
                !EnsureTraversalBones())return;
            float weight=moveSpecial=="Grab" ? Mathf.SmoothStep(0,1,(elapsed/duration-.35f)/.55f) :
                playing.EndsWith("_Hang") ? 1 :
                1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.58f,.78f,elapsed/duration));
            if(weight<=0)return;

            // Ease the fingers over the lip as the hang replaces the jump.
            var across=Vector3.Cross(Vector3.up,travel);
            float lean=Mathf.InverseLerp(.47f,.25f,
                Vector3.Dot(hangLeft.Wrist.position-strideTurn.TravelRoot.position,travel));
            // Roll the raised fingers over the edge while retaining the
            // animated finger curl and each hand's lateral orientation.
            var hook=Quaternion.AngleAxis(29*lean,across);
            var l=hook*hangLeft.Wrist.rotation;
            var r=hook*hangRight.Wrist.rotation;
            hangSpine.rotation=Quaternion.AngleAxis(19*lean*weight,across)*hangSpine.rotation;
            Place(hangLeft,leftKnuckle,l,-1);
            Place(hangRight,rightKnuckle,r,1);

            void Place(ArmChain arm,Transform knuckle,Quaternion rotation,float sideSign)
            {
                var wrist=arm.Wrist;
                var palm=rotation*Quaternion.Inverse(wrist.rotation)*(knuckle.position-wrist.position);
                float spread=playing.EndsWith("_Climb") ? Mathf.SmoothStep(0,.11f,elapsed/duration/.30f) : 0;
                var target=ledgeLip+across*(sideSign*(Mathf.Lerp(.27f,.17f,lean)+spread))
                    +travel*Mathf.Lerp(.14f,-.008f,lean)+Vector3.up*.019f;
                arm.Place(Vector3.Lerp(wrist.position,target-palm,weight),
                    Quaternion.Slerp(wrist.rotation,rotation,weight));
            }
        }

        void FaceView(Quaternion face, bool moving, float dt)
        {
            bool canTurn=!LowPose && body && cc.isGrounded && !OnSteepSlope && !moving &&
                !InAction && !aiming && !input.fire && !input.melee && vertical<=0 && landTime<=0;
            if(!canTurn || crouched!=lastCrouch) turnTime=0;
            if(!canTurn) {
                transform.rotation=Quaternion.RotateTowards(transform.rotation,face,720*dt);
                return;
            }
            if(!Turning){
                float error=Mathf.DeltaAngle(transform.eulerAngles.y,yaw);
                if(Mathf.Abs(error)<70 || stanceTime>0 || crouched!=lastCrouch)return;
                turnStart=transform.eulerAngles.y;
                turnDelta=Mathf.Sign(error)*(!crouched && Mathf.Abs(error)>=145 ? 180 : 90);
                turnTime=Mathf.Abs(turnDelta)>135?.64f:.48f;
                turnedLow=crouched;
            }
            turnTime=Mathf.Max(0,turnTime-dt);
            float phase=1-turnTime/(Mathf.Abs(turnDelta)>135?.64f:.48f);
            float progress=Mathf.Abs(turnDelta)>135
                ? .5f*(Mathf.SmoothStep(0,1,phase*2)+Mathf.SmoothStep(0,1,phase*2-1))
                : Mathf.SmoothStep(0,1,Mathf.InverseLerp(.06f,.67f,phase));
            transform.rotation=Quaternion.Euler(0,turnStart+turnDelta*progress,0);
        }

        // Keep the gait clock running under the lower-body override. Input
        // identifies reversals before deceleration carries speed through zero.
        void UpdateFootwork(Vector2 velocity,string action,float dt)
        {
            if(footworkLayer<0)footworkLayer=body.GetLayerIndex("Footwork");
            if(footworkLayer<0)return;
            var intent=input.move.normalized;
            bool free=action==null && !LowPose && !crouched && !OnSteepSlope &&
                !InAction && cc.isGrounded && landTime<=0 && stanceTime<=0;
            stepTime-=dt;
            void Play(string name,float seconds){
                Footwork=name;
                stepTime=seconds;
                body.CrossFadeInFixedTime("Footwork."+name,.045f,footworkLayer,0);
            }
            string Axis(Vector2 v)=>Mathf.Abs(v.x)>Mathf.Abs(v.y) ? (v.x>0?"R":"L") : v.y>0?"Fwd":"Back";
            if(!free)stepTime=0;
            else if(Pivoting){
                string pivot=turnDelta<0?"Pivot180Left":"Pivot180Right";
                if(Footwork!=pivot)Play(pivot,.64f);
            } else if(previousIntent!=Vector2.zero && intent==Vector2.zero && previousStride.magnitude>.65f)
                Play("Stop_"+Axis(previousStride),.28f);
            else if(intent!=Vector2.zero && previousStride.magnitude>1 &&
                    Vector2.Dot(previousStride.normalized,intent)<-.78f &&
                    Vector2.Dot(previousIntent,intent)<.25f)
                Play("Reverse_"+Axis(previousStride),.36f);
            else if(previousIntent==Vector2.zero && intent!=Vector2.zero && velocity.magnitude>.08f)
                Play("Start_"+Axis(intent),.24f);
            else if(Footwork!=null && Footwork.StartsWith("Pivot"))stepTime=0;
            previousIntent=intent;
            previousStride=free ? velocity : Vector2.zero;
            if(stepTime<=0)Footwork=null;
            float weight=free ? Mathf.MoveTowards(body.GetLayerWeight(footworkLayer),
                Mathf.Clamp01(stepTime/.07f),dt*18) : 0;
            body.SetLayerWeight(footworkLayer,weight);
        }

        // Run after Move, even without an Animator. Impact recovery affects
        // the next simulation step and must also run during input replay.
        bool UpdateContact(float dt)
        {
            bool air=!cc.isGrounded || OnSteepSlope;
            // Ignore brief losses of contact at a step or the end of a mantle.
            // A real jump, steep slope or sustained fall still gets its own state.
            bool grace=air && !OnSteepSlope && !InAction &&
                !catchDuringJump && vertical<=0 && airTime+dt<.065f;
            if(grace) {
                airTime+=dt;
                air=false;
                landTime=Mathf.Max(0,landTime-dt);
                stanceTime=lastCrouch!=crouched ? .26f : Mathf.Max(0,stanceTime-dt);
            } else if(InAction || LowPose || OnSteepSlope) {
                airTime=landTime=stanceTime=0;
            } else if(air) {
                airTime+=dt;
                landTime=stanceTime=0;
            } else {
                landTime=Mathf.Max(0,landTime-dt);
                stanceTime=Mathf.Max(0,stanceTime-dt);
                if(airTime>.09f && vertical<-2.8f && !crouched){
                    bool heavy=-vertical>=heavyLandingSpeed;
                    LastLanding=heavy?"Heavy":"Soft";
                    landLength=heavy?.52f:input.move.sqrMagnitude>0?.20f:.34f;
                    landTime=landLength;
                }
                airTime=0;
                if(lastCrouch!=crouched){
                    stanceTime=.26f;
                    landTime=0;
                }
            }
            lastCrouch=crouched;
            return air;
        }

        string BodyAction(string group, bool moving, bool air)
        {
            if(landingLayer<0){
                landingLayer=body.GetLayerIndex("Landing");
                recoveryLayer=body.GetLayerIndex("Recovery");
                aimLayer=body.GetLayerIndex("Aim");
            }
            if(landingLayer>=0)body.SetLayerWeight(landingLayer,0);
            // A moving landing needs the stride under the player immediately.
            // Keep the impact on the additive torso layer, clear of weapon aim.
            bool runningLand=landTime>0 && moving && (input.move.sqrMagnitude>0 || landTime<landLength);
            if(recoveryLayer>=0){
                if(landTime>0 && landTime==landLength)
                    body.Play("Recovery."+group,recoveryLayer,0);
                float impact=runningLand && !aiming && !input.fire && (!combat || !combat.UpperBusy)
                    ? (LastLanding=="Heavy" ? .55f : .28f)*Mathf.Sin(Mathf.PI*landTime/landLength) : 0;
                body.SetLayerWeight(recoveryLayer,impact);
            }
            if(moveSpecial=="Grab")return "Unarmed_Grab";
            if(InAction)return moveSpecial;
            // Don't flicker through a single frame of walking before a queued
            // hop or slide. The next simulation tick resolves the action.
            if(air || (landTime>0 && landTime==landLength &&
                (jumpBuffer>0 || slideBuffer>0 || (input.jumpHeld && runningLand)))) {
                if(group=="Unarmed"){
                    // Keep Space responsive. Fit anticipation into the first
                    // part of the ascent and sync the airborne apex to gravity.
                    // When launching out of a slide, blend straight into flight
                    // instead of dipping into a standing takeoff crouch.
                    float ascent=jumpSpeed/Mathf.Max(.1f,gravity);
                    float push=slideLaunched ? 0 : Mathf.Min(.10f,.4f*ascent);
                    if(!slideLaunched && catchDuringJump && vertical>0 && airTime<push){
                        body.SetFloat("TakeoffPhase",Mathf.Clamp01(airTime/push));
                        return "Unarmed_Jump_Takeoff";
                    }
                    float phase=vertical>0 ? .5f*Mathf.InverseLerp(push,ascent,airTime)
                        : Mathf.InverseLerp(.25f,.75f,FlightPhase());
                    body.SetFloat("AirPhase",phase);
                    return "Unarmed_Jump_Airborne";
                }
                // Takeoff, apex and touchdown occur at 25%, 50% and 75%.
                body.SetFloat("JumpPhase",FlightPhase());
                return group+"_Jump_Flight";
            }
            if(stanceTime>(moving ? .07f : 0))return group+(crouched?"_Crouch_Entry":"_Crouch_Exit");
            if(runningLand)return null;
            if(landTime>0 && LastLanding=="Heavy")return group+"_HardLand";
            if(landTime>0 && group=="Unarmed"){
                body.SetFloat("TouchdownPhase",1-landTime/landLength);
                return "Unarmed_Jump_Touchdown";
            }
            if(landTime>0){
                body.SetFloat("JumpPhase",1-.25f*landTime/landLength);
                return group+"_Jump_Flight";
            }
            if(Turning && !Pivoting)return group+(turnedLow?"_Crouch_":"_")+(turnDelta<0?"TurnLeft_90":"TurnRight_90");
            return null;
        }

        float FlightPhase()
        {
            float speed=Mathf.Max(.1f,jumpSpeed);
            if(vertical>=0)return Mathf.Clamp(.5f-.25f*vertical/speed,.25f,.5f);
            // Keep the legs tucked during long falls. Extend them only when
            // the floor is within the final quarter-second of descent.
            float reach=-vertical*.25f+.5f*gravity*.25f*.25f;
            float descent=Mathf.Clamp01(-vertical/speed);
            float prepare=Physics.Raycast(transform.position+Vector3.up*.05f,Vector3.down,out var floor,
                reach+.05f,environment,QueryTriggerInteraction.Ignore) && floor.normal.y>.7f
                ? 1-Mathf.Clamp01((floor.distance-.05f)/reach) : 0;
            return .5f+descent*Mathf.Lerp(.11f,.24f,prepare);
        }

        void UpdateAimPose(string group, bool moving, float dt)
        {
            if(aimLayer<0)return;
            string next=group=="Unarmed" ? "Unarmed_Idle_Ready" :
                group=="Pistol" ? "Pistol_Idle_ADS" : crouched ? "Rifle_Crouch_Idle" :
                aiming ? "Rifle_Idle_ADS" : "Rifle_Idle_Hipfire";
            if(next!=poseSet){
                body.CrossFadeInFixedTime("Aim."+next,.10f,aimLayer,0);
                poseSet=next;
            }
            float error=Mathf.DeltaAngle(transform.eulerAngles.y,yaw);
            float limit=group=="Unarmed" || (crouched && group=="Rifle") ? 90 : 150;
            body.SetFloat("LookYaw",Mathf.Clamp(error,-limit,limit),.055f,dt);
            body.SetFloat("LookPitch",-pitch,.055f,dt);
            bool allow=group!="Unarmed" && !LowPose && (!InAction || Sliding) && !IsSprinting && !OnSteepSlope && cc.isGrounded &&
                (landTime<=0 || moving) && stanceTime<=0 && (!combat || !combat.UpperBusy);
            bool aimingPose=aiming || IsTacStance;
            float target=allow ? (aimingPose?.90f:Mathf.Clamp01(Mathf.Max(Mathf.Abs(error)/45,Mathf.Abs(pitch)/45))) : 0;
            if(moving && !aimingPose)target*=.45f;
            if(group=="Pistol" && !aimingPose)target*=.65f;
            body.SetLayerWeight(aimLayer,Mathf.MoveTowards(body.GetLayerWeight(aimLayer),target,dt*12));
        }
    }
}
