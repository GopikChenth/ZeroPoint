using UnityEngine;

namespace ZeroPoint.ThirdPerson
{
    public sealed partial class ThirdPersonMotor
    {
        Animator mixamo;
        SkinnedMeshRenderer mannyMesh;

        internal void SetupMixamo(Animator prefab)
        {
            foreach (var mesh in body.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (mesh.name == "MannyBody") mannyMesh = mesh;
            if (!mannyMesh) return;
            combat.Equip(combat.items.Length);
            mixamo = Instantiate(prefab, transform, false);
            mannyMesh.forceRenderingOff = true;
        }

        void UpdateMixamo(Vector2 velocity, bool air, float dt)
        {
            bool visible = !IsFirstPerson && combat.Body == "Unarmed";
            mannyMesh.forceRenderingOff = visible;
            if (mixamo.gameObject.activeSelf != visible) mixamo.gameObject.SetActive(visible);
            if (!visible) return;

            // The directional tree has walk, run and sprint at radii 1, 2 and 3.
            float pace = movementSpeed <= walk ? Mathf.InverseLerp(0, walk, movementSpeed)
                : movementSpeed <= run ? 1 + Mathf.InverseLerp(walk, run, movementSpeed)
                : 2 + Mathf.InverseLerp(run, tacticalSpeed, movementSpeed);
            Vector2 direction = velocity.normalized * pace;
            mixamo.SetFloat("Side", direction.x, .075f, dt);
            mixamo.SetFloat("Forward", direction.y, .075f, dt);
            mixamo.SetFloat("Low", crouched || prone ? 1 : 0, .09f, dt);
            mixamo.SetFloat("CrawlSpeed", Mathf.InverseLerp(0, lowSpeed, movementSpeed), .08f, dt);
            mixamo.SetFloat("Air", air ? 1 : 0, .08f, dt);
        }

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
        bool sprintStep;
        Vector2 previousIntent, previousStride;
        public string Footwork {get;private set;}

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
            bool walking=(!combat || combat.Body=="Unarmed") && !input.sprint && !input.jog &&
                !IsSprinting && !IsTacticalSprinting && previousStride.magnitude<=walk+.12f;
            string Direction(Vector2 v){
                v.Normalize();
                return (v.y>.38f?"Fwd":v.y<-.38f?"Back":"")+(v.x>.38f?"R":v.x<-.38f?"L":"");
            }
            void Play(string name,float seconds){
                string state=name;
                if(walking){
                    string dir=Direction(intent);
                    string prior=Direction(previousStride);
                    if(name.StartsWith("Start_") && dir!="Back" && dir!="FwdL"){
                        state="WalkStart_"+dir;
                        seconds=.32f;
                    } else if(name.StartsWith("Stop_") && prior=="Back"){
                        state="WalkStop_Back";
                        seconds=.48f;
                    } else if(name.StartsWith("Reverse_") &&
                        ((prior=="BackL" && dir=="FwdR") || (prior=="BackR" && dir=="FwdL"))){
                        state="WalkReverse_"+prior;
                        seconds=.40f;
                    }
                }
                sprintStep=name.StartsWith("SprintTurn_") || name.StartsWith("SprintAccel_");
                Footwork=name;
                stepTime=seconds;
                body.CrossFadeInFixedTime("Footwork."+state,.065f,footworkLayer,0);
            }
            string Axis(Vector2 v)=>Mathf.Abs(v.x)>Mathf.Abs(v.y) ? (v.x>0?"R":"L") : v.y>0?"Fwd":"Back";
            bool sprinting=(!combat || combat.Body=="Unarmed") && IsSprinting && !IsTacticalSprinting;
            float turn=Vector2.SignedAngle(previousIntent,intent);
            if(!free || (sprintStep && !sprinting))stepTime=0;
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
            else if(sprinting && previousStride.magnitude>run*.8f && previousIntent.y>.85f &&
                intent.y>.45f && Mathf.Abs(turn)>22 && Mathf.Abs(turn)<61)
                Play(turn>0 ? "SprintTurn_L" : "SprintTurn_R",.27f);
            else if(sprinting && previousStride.magnitude<run*.72f && velocity.magnitude>=run*.72f){
                string dir=Direction(intent);
                if(dir=="BackL" || dir=="BackR" || dir=="R")
                    Play("SprintAccel_"+dir,dir=="BackL"?.30f:.35f);
            }
            else if(Footwork!=null && Footwork.StartsWith("Pivot"))stepTime=0;
            previousIntent=intent;
            previousStride=free ? velocity : Vector2.zero;
            if(stepTime<=0){Footwork=null; sprintStep=false;}
            float weight=free ? Mathf.MoveTowards(body.GetLayerWeight(footworkLayer),
                (sprintStep?.55f:1f)*Mathf.Clamp01(stepTime/(sprintStep?.12f:.07f)),dt*18) : 0;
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
            // The dive take owns the full arc, including the airborne frames.
            if(diving)return group+"_DiveToProne";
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
