using UnityEngine;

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

        void FaceView(Quaternion face, bool moving, float dt)
        {
            bool canTurn=body && cc.isGrounded && !OnSteepSlope && !moving &&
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
                turnDelta=Mathf.Sign(error)*90;
                turnTime=.48f;
                turnedLow=crouched;
            }
            turnTime=Mathf.Max(0,turnTime-dt);
            float phase=(.48f-turnTime)/.48f;
            float progress=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.06f,.67f,phase));
            transform.rotation=Quaternion.Euler(0,turnStart+turnDelta*progress,0);
        }

        // Called after Move while vertical still holds this frame's impact speed.
        string BodyAction(string group, bool moving, float dt)
        {
            if(landingLayer<0){
                landingLayer=body.GetLayerIndex("Landing");
                recoveryLayer=body.GetLayerIndex("Recovery");
                aimLayer=body.GetLayerIndex("Aim");
            }
            bool air=!cc.isGrounded || OnSteepSlope;
            if(InAction || OnSteepSlope) {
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
                    landLength=heavy?.52f:.34f;
                    landTime=landLength;
                    if(landingLayer>=0)body.Play("Landing."+LastLanding,landingLayer,0);
                    if(recoveryLayer>=0)body.Play("Recovery."+group,recoveryLayer,0);
                }
                airTime=0;
                if(lastCrouch!=crouched){
                    stanceTime=.26f;
                    landTime=0;
                }
            }
            lastCrouch=crouched;
            bool hard=LastLanding=="Heavy";
            float amount=landTime>0 ? Mathf.Clamp01(Mathf.Min((landLength-landTime)/.055f,landTime/.12f)) : 0;
            if(landingLayer>=0)body.SetLayerWeight(landingLayer,amount*(hard?.85f:.42f)*(moving?.45f:1));
            if(recoveryLayer>=0)body.SetLayerWeight(recoveryLayer,amount*(hard?.32f:.16f));
            if(InAction)return moveSpecial;
            if(air) {
                if(vertical>1.1f)return group+(airTime<.105f?"_Jump_Start":"_Jump_Start_Loop");
                if(catchDuringJump && vertical>=-1.1f)return group+"_Jump_Apex";
                return group+"_Jump_Fall_Loop";
            }
            if(stanceTime>(moving?.10f:0))return group+(crouched?"_Crouch_Entry":"_Crouch_Exit");
            if(landTime>0 && landLength-landTime<(moving?.13f:.30f))return group+"_Jump_Fall_Land";
            if(Turning)return group+(turnedLow?"_Crouch_":"_")+(turnDelta<0?"TurnLeft_90":"TurnRight_90");
            return null;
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
            bool allow=!InAction && !IsSprinting && !OnSteepSlope && cc.isGrounded &&
                landTime<=0 && stanceTime<=0 && (!combat || !combat.UpperBusy);
            float target=allow ? (aiming?.90f:Mathf.Clamp01(Mathf.Max(Mathf.Abs(error)/45,Mathf.Abs(pitch)/45))) : 0;
            if(moving && !aiming)target*=.45f;
            if(group=="Pistol" && !aiming)target*=.65f;
            body.SetLayerWeight(aimLayer,Mathf.MoveTowards(body.GetLayerWeight(aimLayer),target,dt*12));
        }
    }
}
