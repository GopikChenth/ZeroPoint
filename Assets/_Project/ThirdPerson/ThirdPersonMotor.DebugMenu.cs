#if UNITY_EDITOR || DEVELOPMENT_BUILD
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace ZeroPoint.ThirdPerson
{
    public sealed partial class ThirdPersonMotor
    {
        const string PresetKey = "ZeroPoint.ThirdPerson.Tuning.v1";
        static readonly string[] Tabs = { "Movement", "Slide", "Camera", "Rig" };
        static readonly Color Ink = new Color32(16,22,30,251);
        static readonly Color Tile = new Color32(39,51,65,255);
        static readonly Color Accent = new Color32(94,232,197,255);
        static readonly Color Muted = new Color32(169,187,204,255);
        GUIStyle labelStyle;
        bool tuningOpen, stats, wasVisible;
        CursorLockMode oldLock;
        int tab, samples;
        float sampleTime, fps, noticeUntil, row;
        string initial, notice;
        Vector2 scroll;
        ThirdPersonFootIK feet;

        [System.Serializable]
        class Grip
        {
            public string label;
            public Vector3 position, rotation, support, wrist;
        }

        [System.Serializable]
        class Tuning
        {
            public float walk, run, lowSpeed, acceleration, tacticalSpeed, jumpSpeed, gravity, airControl, heavy;
            public bool footIK;
            public ThirdPersonSlideSettings slide;
            public ThirdPersonCameraSettings camera;
            public Grip[] grips;
        }

        void InitTuning()
        {
            if(body) feet=body.GetComponent<ThirdPersonFootIK>();
            if(initial==null) initial=Snapshot();
        }

        string Snapshot()
        {
            var data=new Tuning {
                walk=walk, run=run, lowSpeed=lowSpeed, acceleration=acceleration, tacticalSpeed=tacticalSpeed,
                jumpSpeed=jumpSpeed, gravity=gravity, airControl=airControl, heavy=heavyLandingSpeed,
                footIK=feet && feet.enabled, camera=cameraSettings, slide=slideSettings,
                grips=combat ? System.Array.ConvertAll(combat.items,i=>new Grip {
                    label=i.label, position=i.localOffset, rotation=i.rotation,
                    support=i.supportOffset, wrist=i.supportRotation }) : new Grip[0]
            };
            return JsonUtility.ToJson(data);
        }

        void SetFeet(bool value)
        {
            if(!body)return;
            if(!feet && value)feet=body.gameObject.AddComponent<ThirdPersonFootIK>();
            if(feet)feet.enabled=value;
        }

        bool RestoreTuning(string json)
        {
            if(string.IsNullOrEmpty(json))return false;
            Tuning data;
            try { data=JsonUtility.FromJson<Tuning>(json); }
            catch(System.ArgumentException){return false;}
            if(data==null || data.camera==null || data.slide==null || data.grips==null ||
               data.gravity<=0 || data.jumpSpeed<=0 || data.run<=data.walk || data.slide.duration<=0)return false;
            walk=data.walk; run=data.run; lowSpeed=data.lowSpeed; acceleration=data.acceleration;
            tacticalSpeed=data.tacticalSpeed; jumpSpeed=data.jumpSpeed; gravity=data.gravity;
            airControl=data.airControl; heavyLandingSpeed=data.heavy;
            // Keep the settings shared with the scene's input reader.
            JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(data.slide),slideSettings);
            JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(data.camera),cameraSettings);
            SetFeet(data.footIK);
            if(combat)foreach(var i in combat.items){
                var grip=System.Array.Find(data.grips,g=>g!=null && g.label==i.label);
                if(grip==null)continue;
                i.localOffset=grip.position; i.rotation=grip.rotation;
                i.supportOffset=grip.support; i.supportRotation=grip.wrist;
            }
            return true;
        }

        void SetTuning(bool open)
        {
            if(tuningOpen==open)return;
            tuningOpen=open;
            if(open){
                oldLock=Cursor.lockState; wasVisible=Cursor.visible;
                Capture(false);
            } else {
                Cursor.lockState=oldLock; Cursor.visible=wasVisible;
                releasedCursor=oldLock!=CursorLockMode.Locked;
            }
            if(combat)combat.hideHelp=open || stats;
        }

        bool TuningInput()
        {
            if(controlMode!=ThirdPersonControlMode.Local)return false;
            if(initial==null)InitTuning();
            samples++;
            sampleTime+=Time.unscaledDeltaTime;
            if(sampleTime>=.33f){fps=samples/sampleTime; samples=0; sampleTime=0;}
#if ENABLE_INPUT_SYSTEM
            var keys=Keyboard.current;
            if(keys==null)return tuningOpen;
            bool toggle=keys.f1Key.wasPressedThisFrame, escape=keys.escapeKey.wasPressedThisFrame;
            bool telemetry=keys.f2Key.wasPressedThisFrame;
#else
            bool toggle=Input.GetKeyDown(KeyCode.F1), escape=Input.GetKeyDown(KeyCode.Escape);
            bool telemetry=Input.GetKeyDown(KeyCode.F2);
#endif
            if(telemetry)stats=!stats;
            if(combat)combat.hideHelp=tuningOpen || stats;
            if(toggle || (tuningOpen && escape)){SetTuning(!tuningOpen);return true;}
            return tuningOpen;
        }

        static void Fill(Rect rect,Color color)
        {
            var old=GUI.color; GUI.color=color;
            GUI.DrawTexture(rect,Texture2D.whiteTexture); GUI.color=old;
        }

        void Text(Rect rect,string value,Color color,int size=13,bool bold=false,TextAnchor align=TextAnchor.MiddleLeft)
        {
            labelStyle ??= new GUIStyle(GUI.skin.label){padding=new RectOffset(),wordWrap=false};
            labelStyle.normal.textColor=color; labelStyle.fontSize=size; labelStyle.alignment=align;
            labelStyle.fontStyle=bold ? FontStyle.Bold : FontStyle.Normal;
            GUI.Label(rect,value,labelStyle);
        }

        bool Button(Rect rect,string title,bool active=false)
        {
            Fill(rect,active ? Accent : rect.Contains(Event.current.mousePosition) ? new Color32(61,78,95,255) : Tile);
            Text(rect,title,active ? Ink : Color.white,13,true,TextAnchor.MiddleCenter);
            return GUI.Button(rect,GUIContent.none,GUIStyle.none);
        }

        void Section(string title)
        {
            Text(new Rect(0,row,386,29),title,Accent,11,true);
            row+=30;
        }

        void Slider(string title,ref float value,float min,float max,float step=.01f)
        {
            Text(new Rect(0,row,135,30),title,Color.white);
            float before=Mathf.Clamp(value,min,max);
            float v=GUI.HorizontalSlider(new Rect(138,row+7,143,18),before,min,max);
            if(Button(new Rect(289,row+3,22,24),"-"))v=value-step;
            if(Button(new Rect(366,row+3,22,24),"+"))v=value+step;
            if(v!=before)
                value=Mathf.Clamp(Mathf.Round(v/step)*step,min,max);
            Text(new Rect(311,row,55,30),value.ToString(step>=1?"0":step<.01f?"0.000":"0.00"),Accent,13,true,TextAnchor.MiddleCenter);
            row+=33;
        }

        void VectorRows(string name,ref Vector3 v,bool angle=false)
        {
            Section(name);
            float limit=angle?180:.4f, step=angle?1:.001f;
            Slider("X",ref v.x,-limit,limit,step);
            Slider("Y",ref v.y,-limit,limit,step);
            Slider("Z",ref v.z,-limit,limit,step);
        }

        void Controls()
        {
            row=0;
            if(tab==0){
                Section("GROUND   /   m/s");
                Slider("Walk",ref walk,.5f,Mathf.Min(8,run-.1f));
                Slider("Sprint",ref run,walk+.1f,16);
                Slider("Tactical sprint",ref tacticalSpeed,2,22);
                Slider("Crouch",ref lowSpeed,.25f,6);
                Slider("Acceleration",ref acceleration,1,60,.1f);
                Section("JUMP & LANDING");
                Slider("Takeoff speed",ref jumpSpeed,1,12);
                Slider("Gravity",ref gravity,4,40);
                Slider("Air control",ref airControl,0,1);
                Slider("Heavy landing",ref heavyLandingSpeed,3,20);
                Section($"Estimated jump   {jumpSpeed*jumpSpeed/(2*gravity):0.00} m");
            } else if(tab==1){
                var s=slideSettings;
                Section("SLIDE   /   TEST WITH SHIFT + C");
                if(Button(new Rect(0,row,388,28),s.useLoadoutSlide?"Animation   /   By weapon":"Animation   /   COD running slide",!s.useLoadoutSlide))
                    s.useLoadoutSlide=!s.useLoadoutSlide;
                row+=34;
                Slider("Speed (m/s)",ref s.cruiseSpeed,.5f,15);
                Slider("Duration (s)",ref s.duration,.25f,3);
                Slider("Entry (s)",ref s.entryTime,.01f,1.5f);
                Slider("Recovery (s)",ref s.recoveryTime,.05f,2);
                Slider("Steering (°/s)",ref s.steeringRate,0,720,1);
                Slider("Camera drop (m)",ref cameraSettings.slideDrop,0,.65f);
                Section("Animation, speed and duration apply on the next slide.");
                Section("Set steering to zero to lock your heading.");
            } else if(tab==2){
                var c=cameraSettings;
                Section("FRAMING   /   METRES");
                Slider("Sensitivity",ref c.sensitivity,.1f,3);
                Slider("Camera recoil",ref c.cameraRecoil,0,1,.05f);
                Slider("Height",ref c.height,1,2);
                Slider("Distance",ref c.distance,.5f,4);
                Slider("Sprint distance",ref c.sprintDistance,.5f,4);
                Slider("Aim distance",ref c.aimDistance,.5f,4);
                Slider("Shoulder",ref c.shoulder,0,1);
                Slider("Aim shoulder",ref c.aimShoulder,0,1);
                if(Button(new Rect(0,row,388,28),c.leftShoulder?"Default shoulder   /   Left":"Default shoulder   /   Right")){
                    c.leftShoulder=!c.leftShoulder; side=1;
                }
                row+=34;
                Section("VERTICAL FIELD OF VIEW");
                Slider("Hip",ref c.hipFov,30,100,1);
                Slider("Sprint",ref c.sprintFov,30,100,1);
                Slider("Aim",ref c.aimFov,30,100,1);
            } else {
                bool on=feet && feet.enabled;
                if(Button(new Rect(0,row+5,388,29),on?"Foot IK    /    On":"Foot IK    /    Off",on))SetFeet(!on);
                row+=43;
                if(on)Section($"Left foot   {(feet.LeftPlanted?"planted":"free")}      Right foot   {(feet.RightPlanted?"planted":"free")}");
                if(!combat || combat.current>=combat.items.Length){Section("Equip an item to adjust its grip.");return;}
                var i=combat.items[combat.current];
                VectorRows(i.label.ToUpperInvariant()+"   /   RIGHT HAND OFFSET (m)",ref i.localOffset);
                VectorRows("RIGHT HAND ROTATION (°)",ref i.rotation,true);
                VectorRows("LEFT HAND OFFSET (m)",ref i.supportOffset);
                VectorRows("LEFT HAND ROTATION (°)",ref i.supportRotation,true);
            }
        }

        void Notify(string message){notice=message;noticeUntil=Time.unscaledTime+3;}

        void OnGUI()
        {
            if(controlMode!=ThirdPersonControlMode.Local || !cc || !body || !view || initial==null)return;
            var old=GUI.matrix;
            float scale=Mathf.Min(Screen.width/460f,Screen.height/380f,Mathf.Max(1,Screen.height/960f));
            if(scale<=0)return;
            GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
            float height=Screen.height/scale;
            if(!tuningOpen){
                float y=stats ? 16 : 124;
                Fill(new Rect(16,y,stats?355:252,stats?80:27),Ink);
                Text(new Rect(28,y,325,27),"F1   Tuning      /      F2   Live stats",Accent,12,true);
                if(stats){
                    Text(new Rect(28,y+25,330,23),$"{fps:0} FPS     {movementSpeed:0.00} m/s     Vertical {vertical:0.00}     FOV {view.fieldOfView:0}",Color.white);
                    Text(new Rect(28,y+48,330,23),$"{CurrentMotion}    /    {(OnSteepSlope?"Slipping":cc.isGrounded?"Ground":"Air")}",Muted);
                }
                GUI.matrix=old;
                return;
            }
            float h=Mathf.Min(690,height-28);
            GUI.BeginGroup(new Rect(14,14,432,h));
            Fill(new Rect(0,0,432,h),Ink);
            Fill(new Rect(0,0,432,3),Accent);
            Text(new Rect(18,11,265,19),"ZERO POINT    /    DEBUG",Accent,11,true);
            Text(new Rect(18,30,270,32),"Player tuning",Color.white,22,true);
            if(Button(new Rect(323,18,92,34),"Resume"))SetTuning(false);
            for(int n=0;n<Tabs.Length;n++){
                if(Button(new Rect(16+101*n,72,96,32),Tabs[n],tab==n)){
                    tab=n;scroll=Vector2.zero;
                }
            }
            float contentHeight=tab==0?387:tab==1?322:tab==2?457:combat && combat.current<combat.items.Length?588:80;
            scroll=GUI.BeginScrollView(new Rect(17,114,413,h-203),scroll,new Rect(0,0,390,contentHeight));
            Controls();
            GUI.EndScrollView();
            Fill(new Rect(16,h-86,400,1),Tile);
            if(Button(new Rect(16,h-74,125,32),"Save preset",true)){
                PlayerPrefs.SetString(PresetKey,Snapshot()); PlayerPrefs.Save(); Notify("Saved on this device. Use Load preset next session.");
            }
            if(Button(new Rect(153,h-74,125,32),"Load preset"))
                Notify(RestoreTuning(PlayerPrefs.GetString(PresetKey,""))?"Preset loaded.":"No valid preset saved yet.");
            if(Button(new Rect(290,h-74,125,32),"Reset all"))
                Notify(RestoreTuning(initial)?"Scene defaults restored. Saved preset kept.":"Defaults unavailable.");
            Text(new Rect(17,h-38,405,32),Time.unscaledTime<noticeUntil ? notice : "F1 or Esc to resume    /    Changes apply live",Muted,12);
            GUI.EndGroup();
            GUI.matrix=old;
        }
    }
}
#endif
