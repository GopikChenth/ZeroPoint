using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Reflection;
using ZeroPoint.Player;

[InitializeOnLoad]
public static class MovementRegression
{
    static readonly MethodInfo tick = typeof(PlayerMotor).GetMethod("Tick", BindingFlags.NonPublic | BindingFlags.Instance);
    static int failures, checks;
    static PlayerMotor motor;
    static GameObject obstacle, root;
    static MovementRegression()
    {
        if (SessionState.GetBool("MovementRegression", false)) EditorApplication.update += Test;
    }
    public static void Run()
    {
        if (!Application.isBatchMode) throw new System.InvalidOperationException("Batch mode only.");
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        SessionState.SetBool("MovementRegression", true);
        EditorApplication.update += Test;
        EditorApplication.EnterPlaymode();
    }
    static GameObject Box(float x, float y, float z, float width, float height, float depth)
    {
        var go = new GameObject("test box");
        go.transform.parent = root.transform;
        go.transform.position = new Vector3(x,y,z);
        go.AddComponent<BoxCollider>().size = new Vector3(width,height,depth);
        return go;
    }
    static void Setup(float h, float d, float gap=0.6f, string profile="ModernFPS")
    {
        if (root) root.SetActive(false);
        root = new GameObject("test");
        Box(0,-0.5f,0,20,1,20);
        obstacle = Box(0,h/2,d/2,4,h,d);
        var go = new GameObject("player");
        go.transform.parent = root.transform;
        go.transform.position = new Vector3(0,0,-gap);
        go.SetActive(false);
        motor = go.AddComponent<PlayerMotor>();
        motor.profile = AssetDatabase.LoadAssetAtPath<MovementProfile>($"Assets/_Project/Settings/{profile}.asset");
        if (!motor.profile) throw new System.InvalidOperationException(profile);
        go.SetActive(true);
        Physics.SyncTransforms();
    }
    static void Step(int count=1,bool jump=false)
    {
        Drive(new PlayerInputState { JumpPressed = jump });
        if (count > 1) Drive(default, count - 1);
    }

    // Drive the real private simulation without making it a public gameplay API.
    static void Drive(PlayerInputState input, int count = 1)
    {
        Physics.SyncTransforms();
        for (int i = 0; i < count; i++)
            tick.Invoke(motor, new object[] { input, motor.TickDelta });
    }
    static void Check(bool ok,string label)
    {
        ok &= motor.GetComponent<CharacterController>().enabled;
        checks++;
        if (!ok) failures++;
        Debug.Log($"PROBE {label} {ok} {motor.Traversal} {motor.transform.position:F4} {motor.Velocity:F3}");
    }
    static void Test()
    {
        if (!EditorApplication.isPlaying || Time.frameCount < 4) return;
        EditorApplication.update -= Test;
        SessionState.SetBool("MovementRegression",false);
        try
        {
            CheckSpeeds();
            CheckSprint();
            CheckSlides();
            CheckDodges();
            CheckRamps();
            CheckReset();
            CheckTraversal();
            Debug.Log($"Movement regression: {checks} checks, {failures} failed");
            EditorApplication.Exit(failures == 0 ? 0 : 1);
        }
        catch (System.Exception ex)
        {
            Debug.LogException(ex);
            EditorApplication.Exit(2);
        }
    }

    static readonly Vector3 spawn = new Vector3(0, 0.02f, -6);
    static PlayerInputState RunInput => new PlayerInputState { Move = Vector2.up, SprintHeld = true };

    static void CheckDodges()
    {
        foreach (bool dive in new[] { false, true })
        foreach (Vector2 dir in new[] { Vector2.left, Vector2.right, Vector2.up, Vector2.down, Vector2.zero })
        {
            bool wall = dir == Vector2.zero;
            Setup(2, 1, wall ? 1.5f : 5f);
            Step();
            Vector3 start = motor.transform.position;
            var press = new PlayerInputState { DodgePressed = true, Move = dir, SprintHeld = dive };
            Drive(press);
            Check(motor.IsDodging && motor.IsCrouching && motor.IsDiving == dive, "dodge start");
            Step(60);
            Vector3 delta = motor.transform.position - start;
            Vector2 travel = new Vector2(delta.x, delta.z);
            Check(wall ? delta.z > 0.5f && delta.z < 1.2f :
                Vector2.Distance(travel, dir * (dive ? 4f : 2.6f)) < 0.02f, $"dodge travel {dir} dive={dive}");
            Check(!motor.IsDodging && !motor.IsCrouching && motor.HorizontalSpeed < 0.01f, "dodge recovery");
            Drive(press);
            Check(!motor.IsDodging, "dodge cooldown");
        }
    }

    static void CheckSpeeds()
    {
        Setup(1, 1, 6);
        void Speed(Vector2 move, float expected, string label, bool aim = false, bool sprint = false)
        {
            motor.Teleport(spawn, 0);
            var input = new PlayerInputState { Move = move, AimHeld = aim, SprintHeld = sprint };
            Drive(input, 31);
            Vector3 before = motor.transform.position;
            Drive(input);
            Vector3 delta = motor.transform.position - before;
            float speed = new Vector2(delta.x, delta.z).magnitude / motor.TickDelta;
            Check(Mathf.Abs(speed - expected) < 0.002f, label);
        }
        Speed(Vector2.up, 5, "forward");
        Speed(Vector2.right, 4.2f, "strafe");
        Speed(Vector2.down, 3.6f, "back");
        Speed(Vector2.one.normalized, Mathf.Sqrt((25f + 4.2f * 4.2f) / 2), "diagonal");
        Speed(Vector2.left * 0.5f, 2.1f, "half stick");
        Speed(Vector2.right, 2.9f, "aim strafe", true);
        Speed(Vector2.up, 2.9f, "aim overrides sprint", true, true);
        Check(!motor.IsSprinting, "aim sprint flag");
        motor.settings.autoBhop = true;
        Check(!motor.profile.settings.autoBhop, "profile isolation");
        Setup(1, 1, 6, "HighMobility");
        Speed(Vector2.left, 5, "legacy strafe", true);
        Speed(Vector2.up, 7.5f, "legacy sprint", true, true);
    }

    static void TacticalSprint()
    {
        Setup(1, 1, 6);
        var press = RunInput;
        press.SprintPressed = true;
        Drive(press);
        Drive(new PlayerInputState { Move = Vector2.up }, 5);
        Drive(press);
        Drive(RunInput, 20);
        Check(motor.IsTacticalSprinting && Mathf.Abs(motor.HorizontalSpeed - 9.5f) < 0.001f, "tactical");
    }

    static void CheckSprint()
    {
        TacticalSprint();
        // Keep the landing runway flat. Traversal has separate obstacle cases.
        obstacle.SetActive(false);
        var jump = RunInput;
        jump.JumpPressed = true;
        Drive(jump);
        float charge = motor.TacticalSprintCharge;
        Check(!motor.IsSprinting && !motor.IsTacticalSprinting && !motor.IsGrounded &&
            motor.HorizontalSpeed > 9.4f && charge < 1f, "takeoff");
        Drive(RunInput, 10);
        Check(motor.TacticalSprintCharge == charge, "airborne charge");
        Drive(default, 40);
        Check(motor.IsGrounded && motor.TacticalSprintCharge > charge, "recharge on landing");
        TacticalSprint();
        root.transform.GetChild(0).gameObject.SetActive(false);
        Drive(RunInput, 2);
        Check(!motor.IsTacticalSprinting && !motor.IsGrounded, "lost ground");
    }

    static void CheckSlides()
    {
        foreach (bool reward in new[] { false, true })
        {
            TacticalSprint();
            motor.settings.slideReleaseCancels = reward;
            int cancels = 0;
            motor.SlideCancelled += () => cancels++;
            Drive(new PlayerInputState { Move = Vector2.up, SprintHeld = true, CrouchPressed = true, CrouchHeld = true });
            Drive(default, 6);
            Check(motor.IsSliding && cancels == 0, "release before 100 ms");
            Drive(default);
            Check(!motor.IsSliding && !motor.IsCrouching && cancels == (reward ? 1 : 0) &&
                (motor.TacticalSprintCharge == 1f) == reward, "release after 100 ms");
        }
        TacticalSprint();
        motor.settings.slideInputMode = SlideInputMode.Tap;
        Drive(new PlayerInputState { Move = Vector2.up, SprintHeld = true, CrouchPressed = true });
        Drive(default, 8);
        Check(motor.IsSliding, "tap survives release");
        Drive(new PlayerInputState { CrouchPressed = true });
        Check(!motor.IsSliding && motor.TacticalSprintCharge == 1f, "tap cancel");
    }

    static void CheckRamps()
    {
        foreach (int angle in new[] { 0, 15, 30, 44, 47, 55, 60, 70 })
        {
            Setup(1, 1, 6);
            obstacle.transform.rotation = Quaternion.Euler(-angle, 0, 0);
            obstacle.transform.position = Vector3.up * 10 - obstacle.transform.up * 0.25f;
            obstacle.GetComponent<BoxCollider>().size = new Vector3(80, 0.5f, 80);
            motor.Teleport(Vector3.up * 11.5f, 0);
            if (angle > motor.settings.slopeLimit)
            {
                Step(32);
                Vector3 start = motor.transform.position;
                Step(16);
                Vector3 end = motor.transform.position;
                Check(!motor.IsGrounded && end.y < start.y && end.z < start.z - 0.25f,
                    $"slide from rest {angle}");
                Drive(new PlayerInputState { Move = Vector2.up, JumpPressed = true }, 8);
                Check(motor.transform.position.y < end.y && motor.transform.position.z < end.z,
                    $"no steep jump climbing {angle}");
                Step(100);
                Check(motor.IsGrounded && motor.transform.position.y < 0.1f && motor.HorizontalSpeed < 0.01f,
                    $"stop on flat ground {angle}");
                continue;
            }
            Step(64);
            Vector3 landed = motor.transform.position;
            Step(64);
            Check(motor.IsGrounded && Mathf.Abs(landed.z) < 0.05f &&
                Vector3.Distance(landed, motor.transform.position) < 0.005f, $"stable landing {angle}");
            Drive(new PlayerInputState { Move = Vector2.up }, 32);
            Check(motor.transform.position.z > 1f,
                $"uphill limit {angle}");
            var downhill = RunInput;
            downhill.Yaw = 180;
            Drive(downhill, 48);
            Check(motor.IsGrounded && Mathf.Abs(motor.HorizontalSpeed - 7.5f) < 0.01f &&
                motor.transform.position.z < landed.z, $"downhill sprint {angle}");
            Vector3 release = motor.transform.position;
            Step(64);
            Check(motor.IsGrounded && motor.HorizontalSpeed < 0.01f &&
                Vector3.Distance(release, motor.transform.position) < 0.16f, $"stop downhill {angle}");
            Drive(downhill, 32);
            downhill.CrouchHeld = downhill.CrouchPressed = true;
            Drive(downhill);
            downhill.CrouchPressed = false;
            Drive(downhill, 16);
            Check(motor.IsSliding && motor.HorizontalSpeed < 5.5f, $"slide slows {angle}");
            Drive(downhill, 20);
            Check(!motor.IsSliding && motor.IsCrouching, $"short slide {angle}");

            if (angle == 0) continue;
            // Run from the flat floor into the foot of a ramp, then let go at takeoff.
            Setup(1, 1, 4.25f);
            obstacle.transform.rotation = Quaternion.Euler(-angle, 0, 0);
            obstacle.transform.position = obstacle.transform.forward * 4 - obstacle.transform.up * 0.25f;
            obstacle.GetComponent<BoxCollider>().size = new Vector3(8, 0.5f, 8);
            Drive(RunInput, 27);
            Step(1, true);
            for (int i = 0; i < 60 && !motor.IsGrounded; i++) Step();
            Vector3 contact = motor.transform.position;
            Check(motor.IsGrounded && contact.y > 0.1f && contact.y <= 1.05f &&
                motor.HorizontalSpeed < 0.01f, $"jump into ramp {angle}");
            Step(32);
            Check(Vector3.Distance(contact, motor.transform.position) < 0.03f, $"no uphill carry {angle}");

            motor.Teleport(new Vector3(0, 0, -4.25f), 0);
            Drive(RunInput, 27);
            var jump = RunInput;
            jump.JumpPressed = true;
            Drive(jump);
            for (int i = 0; i < 60 && !motor.IsGrounded; i++) Drive(RunInput);
            Check(motor.IsGrounded && motor.transform.position.y <= 1.05f &&
                motor.HorizontalSpeed <= motor.settings.moveAcceleration * motor.TickDelta + 0.01f,
                $"held sprint landing {angle}");
            Drive(RunInput, 16);
            Check(motor.HorizontalSpeed > 7f,
                $"held sprint recovery {angle}");
        }
    }

    static void CheckReset()
    {
        TacticalSprint();
        Drive(new PlayerInputState { Move = Vector2.up, SprintHeld = true, CrouchPressed = true, CrouchHeld = true });
        Check(motor.IsSliding && motor.IsCrouching, "reset setup");
        motor.PushRootMotion(Vector3.right, 0.1f, true);
        motor.Teleport(spawn, 45);
        Check(!motor.IsCrouching && !motor.IsSliding && !motor.IsSprinting &&
            motor.TacticalSprintCharge == 1 && motor.InterpolatedPosition == spawn &&
            motor.InterpolatedEyeHeight == motor.settings.standEyeHeight &&
            motor.GetComponent<CharacterController>().height == motor.settings.standHeight, "reset stance");
        Step();
        Check(!motor.RootMotionDriving && motor.HorizontalSpeed == 0, "reset root motion");
        motor.Teleport(spawn, 0);
        var press = RunInput;
        press.SprintPressed = true;
        Drive(press);
        motor.Teleport(spawn, 0);
        Drive(press);
        Check(!motor.IsTacticalSprinting, "reset double tap");
        Step(1, true);
        Step(1, true);
        motor.Teleport(spawn, 0);
        Step();
        Check(motor.IsGrounded && motor.Velocity.y == 0, "reset buffered jump");
        Box(0, 1.45f, -6, 2, 0.3f, 2);
        Physics.SyncTransforms();
        motor.Teleport(spawn, 0);
        Step();
        Check(motor.IsCrouching && motor.GetComponent<CharacterController>().height == motor.settings.crouchHeight,
            "reset under ceiling");
        Setup(2, 3);
        Step(3, true);
        Step(1, true);
        motor.Teleport(spawn, 0);
        Step();
        Check(!motor.IsTraversing && motor.TraversalDuration == 0 && motor.IsGrounded, "reset hang");
    }

    static void CheckTraversal()
    {
        foreach (int angle in new[] { 15, 30, 44, 55 })
        {
            Setup(2, 3);
            obstacle.transform.rotation = Quaternion.Euler(0, 0, angle);
            obstacle.transform.position = new Vector3(0, 1.9f, 1.5f) - obstacle.transform.up * 0.25f;
            obstacle.GetComponent<BoxCollider>().size = new Vector3(8, 0.5f, 3);
            Step(20, true);
            if (angle > motor.settings.slopeLimit)
            {
                Check(!motor.IsTraversing, "reject steep ramp");
                continue;
            }
            Check(motor.IsHanging, $"grab {angle} degree ramp side");
            Step(1, true);
            Check(motor.ClimbingFromHang, $"start climb onto {angle} degree ramp");
            Step(65);
            Check(motor.IsGrounded && motor.transform.position.z > 0.35f,
                $"finish climb onto {angle} degree ramp");
        }

        Setup(2, 3);
        var grab = new PlayerInputState { Move = Vector2.up, JumpHeld = true, JumpPressed = true };
        Drive(grab);
        grab.JumpPressed = false;
        Drive(grab, 44);
        Check(motor.IsHanging, "holding jump does not climb");
        Step();
        Check(motor.IsHanging, "releasing jump keeps grip");
        Step(1, true);
        Check(motor.ClimbingFromHang, "second jump climbs without forward input");
        Step(65);
        Check(motor.IsGrounded && motor.transform.position.y > 1.95f, "second jump lands on top");

        Setup(2, 3);
        Step(1, true);
        Step(1, true);
        Step(6);
        Check(motor.IsHanging, "early climb waits");
        Step(6);
        Check(motor.ClimbingFromHang, "early climb queued");
        Setup(0.9f,0.5f); Step(1,true); Check(motor.Traversal==TraversalType.Vault,"vault-start");
        Step(70); Check(!motor.IsTraversing && motor.transform.position.z>1,"vault-end");
        Setup(0.9f,0.5f,0.33f); Step(1,true); Check(motor.Traversal==TraversalType.Vault,"flush");
        Step(65); Check(motor.transform.position.z>1,"flush-end");
        Setup(1.4f,3); Step(1,true); Check(motor.Traversal==TraversalType.Mantle,"mantle-start");
        Step(50); Check(!motor.IsTraversing && motor.transform.position.y>1.35f,"mantle-end");
        Setup(0.9f,0.5f); Box(0.3f,2.5f,0.4f,0.2f,0.15f,0.1f); Step(1,true);
        Check(!motor.IsTraversing,"overhead");
        Setup(1.4f,3); Box(0.29f,2.7f,-0.3f,0.18f,0.2f,0.1f); Step(1,true);
        Check(!motor.IsTraversing,"protrusion");
        Setup(0.9f,0.5f); Step(8,true); Box(0,1,1.3f,0.4f,2,0.3f); Step();
        Check(!motor.IsTraversing && motor.transform.position.z<0,"occupied-landing");
        Setup(0.9f,0.5f); Step(6,true); Box(0,2.1f,0.4f,0.6f,0.2f,0.1f); Step(25);
        Check(!motor.IsTraversing && motor.transform.position.z<0.2f,"midpath-block");
        Setup(2, 3);
        var cover = Box(0, 2.8f, 0.7f, 2, 0.4f, 1.4f);
        Step(20, true);
        Check(motor.IsHanging, "hang below occupied top");
        Drive(new PlayerInputState { Move = Vector2.up, Yaw = 180 }, 6);
        Check(motor.IsHanging, "turning camera does not drop");
        Step(2, true);
        Check(motor.IsHanging && motor.ClimbBlocked, "blocked top holds grip");
        cover.SetActive(false);
        Step(2, true);
        Check(motor.ClimbingFromHang, "reprobe landing on retry");
        Setup(2, 3);
        Step(20, true);
        Drive(new PlayerInputState { Move = Vector2.down, Yaw = 180 });
        Check(!motor.IsTraversing, "back drops regardless of camera");
        Setup(2, 3, 0.9f);
        Drive(new PlayerInputState { JumpPressed = true, Move = Vector2.one.normalized });
        Check(motor.IsHanging, "diagonal grab at outer reach");
        Setup(2, 3, 1.05f);
        Step(1, true);
        Step(6);
        Drive(new PlayerInputState { JumpHeld = true, Move = Vector2.up }, 35);
        Check(motor.IsHanging, "high at takeoff remains grabbable");
        Setup(2.7f, 3);
        Step(1, true);
        Drive(new PlayerInputState { JumpHeld = true, Move = Vector2.up }, 30);
        Check(motor.IsHanging, "held jump catches high lip");
        Setup(2,3); Step(20,true); Check(motor.IsHanging,"hang");
        obstacle.transform.position+=Vector3.right*0.3f+Vector3.up*0.2f; Step(3);
        Check(motor.IsHanging && motor.transform.position.x>0.29f && motor.transform.position.y>0.69f,"platform");
        obstacle.transform.Rotate(Vector3.up,5); Step(2);
        Check(motor.IsHanging && motor.TraversalDirection.x>0.07f,"rotation");
        Step(65,true); Check(!motor.IsTraversing && motor.transform.position.y>2.15f,"moving-climb");
        Setup(2,3); Step(20,true); obstacle.SetActive(false); Step();
        Check(!motor.IsTraversing,"lost-ledge");
        Setup(2,3); Step(20,true); var block=Box(0,3,0.6f,1,1,0.5f); Step(2,true);
        Check(motor.IsHanging,"blocked-climb"); block.SetActive(false); Step(65,true);
        Check(!motor.IsTraversing && motor.transform.position.y>1.95f,"retry-climb");
        Setup(1.4f,3); Box(0,2.95f,1.5f,3,0.3f,3); Step(1,true);
        Check(motor.IsTraversing && motor.IsCrouching,"low-mantle"); Step(60);
        Check(!motor.IsTraversing && motor.IsCrouching && motor.transform.position.y>1.35f,"low-end");
        Setup(2,3); Step(20,true); obstacle.transform.position += Vector3.forward*0.05f; Step();
        Check(motor.IsHanging && motor.transform.position.z>-0.33f,"platform-away");
        obstacle.transform.position -= Vector3.forward*0.035f; Step();
        Check(motor.IsHanging && motor.transform.position.z<-0.34f,"platform-toward");
        Setup(0.9f,0.5f); Step(15,true); root.transform.GetChild(0).gameObject.SetActive(false); Step();
        Check(!motor.IsTraversing && motor.HorizontalSpeed<0.1f,"lost-landing");
        Setup(1.4f,3); Step(10,true); obstacle.transform.position+=Vector3.right*0.2f; Step(40);
        Check(!motor.IsTraversing && motor.transform.position.y>1.35f && motor.transform.position.x>0.19f,"moving-mantle");
        Setup(0.9f,0.5f); Step(8,true); Box(0,2,0.3f,1,0.1f,0.01f); Step(15);
        Check(!motor.IsTraversing && motor.transform.position.z<0.2f,"thin-barrier");
        Setup(2,3); Step(20,true); obstacle.GetComponent<Collider>().enabled=false; Step(4);
        Check(!motor.IsTraversing && motor.Velocity.y<0,"disabled-ledge-fall");
    }
}
