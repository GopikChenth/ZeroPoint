using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using ZeroPoint.Player;

namespace ZeroPoint.EditorTools
{
    /// <summary>
    /// Zero_Point > Setup Character Movement (All):
    ///   1. renames the Mixamo clips to Anim_* names
    ///   2. imports them as Humanoid (in place, using the Mixamo source avatar)
    ///   3. builds the PlayerCharacter Animator Controller with blend trees sized to the clips' real speeds
    ///   4. builds a third-person Player in the open scene around UE_Character
    /// </summary>
    public static class CharacterAnimationSetup
    {
        const string AnimFolder = "Assets/_Project/Art/Character/Animations";
        // The idle was downloaded with the X Bot body (T-pose bind pose), the same skeleton as the other clips.
        const string SourceAvatarModel = AnimFolder + "/Anim_Idle.fbx";
        const string ControllerFolder = "Assets/_Project/Animation";
        const string ControllerPath = ControllerFolder + "/PlayerCharacter.controller";
        const string CharacterName = "UE_Character";

        // Mixamo download name -> uniform name
        static readonly (string from, string to)[] Renames =
        {
            ("X Bot@Idle Norm", "Anim_Idle"),
            ("Walking Norm", "Anim_Walk_Fwd"),
            ("Walking Backwards Norm 2", "Anim_Walk_Bwd"),
            ("Walking Backwards Norm", "Anim_Walk_Bwd_Slow"),
            ("Left Strafe Walking", "Anim_Walk_Left"),
            ("Right Strafe Walking", "Anim_Walk_Right"),
            ("Run Forward", "Anim_Run_Fwd"),
            ("Running Backward", "Anim_Run_Bwd"),
            ("Left Strafe", "Anim_Run_Left"),
            ("Right Strafe", "Anim_Run_Right"),
            ("Sprint", "Anim_Sprint_Fwd"),
            ("Crouching Idle", "Anim_Crouch_Idle"),
            ("Crouched Walking", "Anim_Crouch_Walk"),
            ("Falling Idle", "Anim_Fall_Loop"),
            ("Running Slide", "Anim_Slide"),
        };

        // One-shot clips: (loop, first frame, last frame). -1 = keep the file's own range.
        static readonly System.Collections.Generic.Dictionary<string, (bool loop, int first, int last)> ClipOverrides =
            new System.Collections.Generic.Dictionary<string, (bool, int, int)>
            {
                // Mixamo "Running Slide": drop in (f2-9) then the low slide (f9-20). The get-up (f21+) is cut;
                // the last frame is held until the slide ends and the Animator blends out.
                { "Anim_Slide", (false, 2, 20) },
                // Ledge hang set (made in Blender): grab plays once into the hang loop; climb plays once.
                { "Anim_Ledge_Grab", (false, -1, -1) },
                { "Anim_Ledge_Hang", (true, -1, -1) },
                { "Anim_Ledge_Climb", (false, -1, -1) },
            };

        [MenuItem("Zero_Point/Setup Character Movement (All)", priority = 30)]
        public static void SetupAll()
        {
            RenameClips();
            ImportClips();
            var speeds = BuildController();
            if (speeds == null) return;
            SetupPlayerInScene(speeds);
        }

        // ------------------------------------------------------------------ 1. rename

        [MenuItem("Zero_Point/Animation Steps/1 Rename Clips", priority = 40)]
        public static void RenameClips()
        {
            foreach (var (from, to) in Renames)
            {
                string src = $"{AnimFolder}/{from}.fbx";
                if (!File.Exists(src)) continue;
                string err = AssetDatabase.RenameAsset(src, to);
                Debug.Log(string.IsNullOrEmpty(err) ? $"[Zero_Point] Renamed '{from}' -> '{to}'" : $"[Zero_Point] Rename failed for '{from}': {err}");
            }
            AssetDatabase.Refresh();
        }

        // ------------------------------------------------------------------ 2. import

        // Clips whose names contain these words loop; everything else (reloads, vaults...) plays once.
        static readonly string[] LoopKeywords = { "Idle", "Walk", "Run", "Sprint", "Loop", "Crouch", "Hang" };
        const string UECharacterModel = "Assets/_Project/Art/Character/Mixamo_RIG_UE.fbx";

        [MenuItem("Zero_Point/Animation Steps/2 Import Clips As Humanoid", priority = 41)]
        public static void ImportClips()
        {
            var mixamoAvatar = GetSourceAvatar();
            if (!mixamoAvatar) return;
            var ueAvatar = AssetDatabase.LoadAllAssetsAtPath(UECharacterModel).OfType<Avatar>().FirstOrDefault(a => a.isValid && a.isHuman);

            var paths = Directory.GetFiles(AnimFolder, "Anim_*.fbx").Select(p => p.Replace('\\', '/')).OrderBy(p => p == SourceAvatarModel ? 0 : 1);
            foreach (string path in paths)
            {
                if (!(AssetImporter.GetAtPath(path) is ModelImporter imp)) continue;
                string name = Path.GetFileNameWithoutExtension(path);

                // Clips made in Blender use the Unreal-style skeleton; Mixamo downloads use the Mixamo one.
                bool ueSkeleton = IsUESkeleton(path);
                var avatar = ueSkeleton ? ueAvatar : mixamoAvatar;
                if (!avatar) { Debug.LogError($"[Zero_Point] No avatar for {name} (UE skeleton: {ueSkeleton}). Run Setup UE Character first."); continue; }

                imp.animationType = ModelImporterAnimationType.Human;
                if (path == SourceAvatarModel)
                    imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                else
                {
                    imp.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
                    imp.sourceAvatar = avatar;
                }
                imp.importAnimation = true;
                imp.materialImportMode = ModelImporterMaterialImportMode.None;
                // Blender exports only the skeleton; keep its "Armature" node so the hierarchy matches the character.
                if (ueSkeleton) imp.preserveHierarchy = true;

                var clips = imp.defaultClipAnimations;
                if (clips.Length == 0 && ueSkeleton)
                {
                    imp.SaveAndReimport();               // re-read takes with the preserved hierarchy
                    clips = imp.defaultClipAnimations;
                }
                if (clips.Length == 0) { Debug.LogWarning($"[Zero_Point] No animation in {path}"); continue; }
                var c = clips[0];
                c.name = name;
                c.loopTime = LoopKeywords.Any(k => name.Contains(k));
                if (ClipOverrides.TryGetValue(name, out var o))
                {
                    c.loopTime = o.loop;
                    if (o.first >= 0) c.firstFrame = o.first;
                    if (o.last >= 0) c.lastFrame = o.last;
                }
                c.lockRootRotation = true;      // bake turning into the pose
                c.keepOriginalOrientation = true;
                // Vault/mantle clips: the motor moves the body along the obstacle.
                // - Mixamo clips climb on their own, so their climb is taken out of the pose
                //   (otherwise the body would rise twice).
                // - Blender clips are authored *relative to the motor's feet position* (the root bone
                //   stays still, see SourceArt/Character/make_mantle_anim.py), so the whole pose is kept.
                bool traversalClip = name.StartsWith("Anim_Vault") || name.StartsWith("Anim_Mantle") || name.StartsWith("Anim_Ledge_");
                bool motorRelative = traversalClip && ueSkeleton;
                c.lockRootHeightY = !traversalClip || motorRelative; // bake vertical motion (keeps crouch height)
                c.keepOriginalPositionY = true;
                bool inPlace = motorRelative || name.StartsWith("Anim_Unarmed_") ||
                    name.StartsWith("Anim_Rifle_") || name.StartsWith("Anim_Pistol_") || name == "Anim_TPS_Slide";
                c.lockRootPositionXZ = inPlace;
                c.keepOriginalPositionXZ = inPlace;
                imp.clipAnimations = new[] { c };
                imp.SaveAndReimport();
                Debug.Log($"[Zero_Point] Imported {name} ({(ueSkeleton ? "Blender/UE skeleton" : "Mixamo skeleton")}, {(c.loopTime ? "loops" : "plays once")})");
            }
            Debug.Log("[Zero_Point] Animation clips imported as Humanoid.");
        }

        static bool IsUESkeleton(string path)
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            return go && go.GetComponentsInChildren<Transform>(true).Any(t => t.name == "pelvis");
        }

        static Avatar GetSourceAvatar()
        {
            if (!(AssetImporter.GetAtPath(SourceAvatarModel) is ModelImporter src))
            {
                Debug.LogError($"[Zero_Point] Source avatar model missing: {SourceAvatarModel}");
                return null;
            }
            if (src.animationType != ModelImporterAnimationType.Human || src.avatarSetup != ModelImporterAvatarSetup.CreateFromThisModel)
            {
                src.animationType = ModelImporterAnimationType.Human;
                src.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                src.SaveAndReimport();
            }
            var avatar = AssetDatabase.LoadAllAssetsAtPath(SourceAvatarModel).OfType<Avatar>().FirstOrDefault();
            if (!avatar || !avatar.isValid || !avatar.isHuman)
            {
                Debug.LogError("[Zero_Point] Mixamo source avatar is not a valid Humanoid.");
                return null;
            }
            return avatar;
        }

        static AnimationClip Clip(string name)
        {
            return AssetDatabase.LoadAllAssetsAtPath($"{AnimFolder}/{name}.fbx")
                .OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview__"));
        }

        // ------------------------------------------------------------------ 3. controller

        public class ClipSpeeds
        {
            public float walkFwd, walkBwd, walkSide, runFwd, runBwd, runSide, sprintFwd, crouchFwd;
            public float vaultLength, mantleLength, ledgeClimbLength;
        }

        static float Measured(AnimationClip c, bool sideways, float fallback)
        {
            if (!c) return fallback;
            float v = sideways ? Mathf.Abs(c.averageSpeed.x) : Mathf.Abs(c.averageSpeed.z);
            return v > 0.2f ? v : fallback;
        }

        /// <summary>
        /// Clip speeds and traversal clip lengths, read from the imported clips without touching the controller.
        /// Used by the controller build and by tools that only need to place a Player (e.g. the MovementTest scene).
        /// </summary>
        public static ClipSpeeds MeasureClipSpeeds()
        {
            var walkB = Clip("Anim_Walk_Bwd");
            if (!walkB) walkB = Clip("Anim_Walk_Bwd_Slow");
            var vault = Clip("Anim_Vault");
            var mantle = Clip("Anim_Mantle");
            var climb = Clip("Anim_Ledge_Climb");
            var sp = new ClipSpeeds
            {
                walkFwd = Measured(Clip("Anim_Walk_Fwd"), false, 1.8f),
                walkBwd = Measured(walkB, false, 1.1f),
                walkSide = Mathf.Max(Measured(Clip("Anim_Walk_Left"), true, 1.7f), Measured(Clip("Anim_Walk_Right"), true, 1.7f)),
                // In-place loops have no travel to measure. Keep MovementTest's blend radii.
                runFwd = 3.2851143f, runBwd = 3.0085764f, runSide = 4.337309f,
                sprintFwd = 5.20606f,
                crouchFwd = Measured(Clip("Anim_Crouch_Walk"), false, 1.4f),
                vaultLength = vault ? vault.length : 0f,
                mantleLength = mantle ? mantle.length : 0f,
            };
            sp.ledgeClimbLength = climb ? climb.length : sp.mantleLength;
            return sp;
        }

        static void SetLocomotion(BlendTree tree, ClipSpeeds sp)
        {
            var children = new List<ChildMotion>();
            void Add(string name, Vector2 position, float rate = 1f)
            {
                var clip = Clip(name);
                if (!clip) throw new FileNotFoundException($"Missing locomotion clip {name}");
                children.Add(new ChildMotion { motion = clip, position = position, timeScale = rate,
                    directBlendParameter = "MoveX" });
            }

            Add("Anim_Idle", Vector2.zero);
            // PlayerAnimator scales cadence by resolved speed / blend radius above each gait.
            // At 5 m/s the sprint cycle runs at 0.8x, at 7.5 m/s it runs at 1.2x.
            void Direction(string suffix, Vector2 axis, float walk, float run)
            {
                Add("Anim_Walk_" + suffix, axis * walk);
                Add("Anim_Sprint_" + suffix, axis * run, run / 6.25f);
                Add("Anim_Sprint_" + suffix, axis * sp.sprintFwd, sp.sprintFwd / 6.25f);
                Add("Anim_Sprint_Tactical_" + suffix, axis * PlayerAnimator.TacticalBlendSpeed,
                    PlayerAnimator.TacticalBlendSpeed * 1.2f / 9.5f);
            }
            Direction("Fwd", Vector2.up, sp.walkFwd, sp.runFwd);
            Direction("Bwd", Vector2.down, sp.walkBwd, sp.runBwd);
            Direction("Left", Vector2.left, sp.walkSide, sp.runSide);
            Direction("Right", Vector2.right, sp.walkSide, sp.runSide);
            tree.children = children.ToArray();
        }

        // Keep the original first-person shadow motion at 0. The other branches
        // share MoveX/Z but have independent full-body poses for each loadout.
        static void ConfigureActions(AnimatorController ctrl)
        {
            var trees = AssetDatabase.LoadAllAssetsAtPath(ControllerPath).OfType<BlendTree>().ToList();
            void Parameter(string name)
            {
                if (!ctrl.parameters.Any(p => p.name == name))
                    ctrl.AddParameter(name, AnimatorControllerParameterType.Float);
            }
            Parameter("ActionTime");
            Parameter("EquipTime");
            Parameter("PathTime");
            AnimationClip Required(string name) => Clip(name) ?? throw new FileNotFoundException(name);
            AnimatorStateMachine Layer(string name)
            {
                if (!ctrl.layers.Any(l => l.name == name)) ctrl.AddLayer(name);
                return ctrl.layers.Single(l => l.name == name).stateMachine;
            }
            var actions = Layer("Actions");
            var equipment = Layer("Equipment");
            var layers = ctrl.layers;
            var equipLayer = layers.Single(l => l.name == "Equipment");
            if (!equipLayer.avatarMask)
            {
                var mask = new AvatarMask { name = "Equipment upper body" };
                for (int i = 0; i < (int)AvatarMaskBodyPart.LastBodyPart; i++)
                {
                    var part = (AvatarMaskBodyPart)i;
                    mask.SetHumanoidBodyPartActive(part, part == AvatarMaskBodyPart.LeftArm ||
                        part == AvatarMaskBodyPart.RightArm || part == AvatarMaskBodyPart.LeftFingers ||
                        part == AvatarMaskBodyPart.RightFingers);
                }
                AssetDatabase.AddObjectToAsset(mask, ctrl);
                equipLayer.avatarMask = mask;
                ctrl.layers = layers;
            }
            void State(AnimatorStateMachine machine, string name, Motion motion, bool timed = true)
            {
                var state = machine.states.FirstOrDefault(s => s.state.name == name).state;
                if (!state)
                {
                    int n = machine.states.Length;
                    state = machine.AddState(name, new Vector3(300 + 260 * (n % 3), 85 * (n / 3)));
                }
                state.motion = motion;
                state.timeParameter = machine == equipment ? "EquipTime" : "ActionTime";
                state.timeParameterActive = timed;
                EditorUtility.SetDirty(state);
                EditorUtility.SetDirty(machine);
            }
            foreach (string suffix in new[] { "Jump_Start", "Jump_Apex", "Jump_Fall_Land",
                "Crouch_Entry", "Crouch_Exit", "TurnLeft_90", "TurnRight_90",
                "Crouch_TurnLeft_90", "Crouch_TurnRight_90" })
            {
                string name = "Action " + suffix;
                var tree = trees.FirstOrDefault(t => t.name == name);
                if (!tree)
                {
                    tree = new BlendTree { name = name, hideFlags = HideFlags.HideInHierarchy };
                    AssetDatabase.AddObjectToAsset(tree, ctrl);
                }
                tree.blendType = BlendTreeType.Simple1D;
                tree.blendParameter = "BodySet";
                tree.useAutomaticThresholds = false;
                tree.children = new[] { "Unarmed", "Rifle", "Pistol" }.Select((group, i) =>
                    new ChildMotion { motion = Required($"ZeroPoint/Anim_ZP_{group}_{suffix}"),
                        threshold = i + 1, timeScale = 1f, directBlendParameter = "BodySet" }).ToArray();
                EditorUtility.SetDirty(tree);
                State(actions, suffix, tree);
            }
            foreach (var (dir, key) in new[] { ("Forward", "F"), ("Backward", "B"), ("Left", "L"), ("Right", "R") })
            {
                State(actions, "Roll" + key, Required($"ZeroPoint/Anim_ZP_Roll{dir}_Root"));
                State(actions, "Dive" + key, Required("ZeroPoint/Anim_ZP_DiveRoll_" + key));
            }
            State(actions, "Tactical", Required("Anim_Sprint_Tactical_Fwd"), false);
            foreach (string group in new[] { "Rifle", "Pistol" })
                State(equipment, group, Required($"ZeroPoint/Anim_ZP_{group}_Equip"));

            foreach (var entry in ctrl.layers[0].stateMachine.states)
            {
                var state = entry.state;
                if (state.name != "Vault" && state.name != "Mantle" && state.name != "LedgeClimb" &&
                    state.name != "LedgeGrab") continue;
                state.timeParameter = "PathTime";
                state.timeParameterActive = true;
                state.speedParameterActive = false;
                if (state.name == "LedgeGrab")
                {
                    var settle = state.transitions.Single(t => t.destinationState.name == "Hang");
                    settle.hasExitTime = false;
                    settle.hasFixedDuration = true;
                    settle.duration = 0.06f;
                    settle.conditions = new AnimatorCondition[0];
                    settle.AddCondition(AnimatorConditionMode.Greater, 0.95f, "PathTime");
                    settle.AddCondition(AnimatorConditionMode.Equals, 3f, "Traversal");
                    EditorUtility.SetDirty(settle);
                }
                EditorUtility.SetDirty(state);
            }
        }

        static void SetBodyMotions(AnimatorController ctrl, ClipSpeeds sp)
        {
            var states = ctrl.layers[0].stateMachine.states;
            var standing = states.Single(s => s.state.name == "Locomotion").state;
            var slide = states.Single(s => s.state.name == "Slide").state;
            var assets = AssetDatabase.LoadAllAssetsAtPath(ControllerPath).OfType<BlendTree>().ToList();
            BlendTree Tree(string name, bool directional = false)
            {
                var t = assets.FirstOrDefault(x => x.name == name);
                if (!t)
                {
                    t = new BlendTree { name = name, hideFlags = HideFlags.HideInHierarchy };
                    AssetDatabase.AddObjectToAsset(t, ctrl);
                }
                t.blendType = directional ? BlendTreeType.FreeformDirectional2D : BlendTreeType.Simple1D;
                t.blendParameter = directional ? "MoveX" : "BodySet";
                t.blendParameterY = "MoveZ";
                t.useAutomaticThresholds = false;
                EditorUtility.SetDirty(t);
                return t;
            }
            if (!ctrl.parameters.Any(p => p.name == "BodySet"))
                ctrl.AddParameter("BodySet", AnimatorControllerParameterType.Float);
            AnimationClip BodyClip(string suffix)
            {
                string name = "ZeroPoint/Anim_ZP_" + suffix;
                return Clip(name) ?? throw new FileNotFoundException(name);
            }

            BlendTree Directional(string group, bool low)
            {
                string prefix = group + (low ? "_Crouch_" : "_");
                var tree = Tree((low ? "TPS Crouch " : "TPS ") + group, true);
                var clips = new List<ChildMotion>();
                void Add(string suffix, Vector2 position)
                {
                    clips.Add(new ChildMotion { motion = BodyClip(prefix + suffix), position = position,
                        timeScale = 1, directBlendParameter = "MoveX" });
                }
                Add("Idle", Vector2.zero);
                foreach (var (dir, axis) in new[] { ("Fwd", Vector2.up), ("Bwd", Vector2.down),
                                                   ("Left", Vector2.left), ("Right", Vector2.right) })
                {
                    Add("Walk_" + dir, axis * (low ? PlayerAnimator.CrouchBlendSpeed : 3f));
                    if (!low) Add("Run_" + dir, axis * PlayerAnimator.JogBlendSpeed);
                }
                tree.children = clips.ToArray();
                return tree;
            }

            void SetBranches(AnimatorState state, string name, System.Func<string, Motion> motion)
            {
                var sets = Tree(name);
                var original = state.motion == sets ? sets.children[0].motion : state.motion;
                if (state == standing) SetLocomotion((BlendTree)original, sp);
                var groups = new[] { "", "Unarmed", "Rifle", "Pistol" };
                sets.children = groups.Select((group, i) => new ChildMotion {
                    motion = i == 0 ? original : motion(group), threshold = i,
                    timeScale = 1, directBlendParameter = "BodySet"
                }).ToArray();
                state.motion = sets;
                EditorUtility.SetDirty(state);
            }

            SetBranches(standing, "Standing Sets", group => Directional(group, false));
            SetBranches(states.Single(s => s.state.name == "Crouch").state, "Crouch Sets", group => Directional(group, true));
            SetBranches(states.Single(s => s.state.name == "Fall").state, "Fall Sets", group => BodyClip(group + "_Jump_Fall_Loop"));
            var slides = Tree("Slide Sets");
            var tpsSlide = BodyClip("Slide");
            slides.children = new[] {
                new ChildMotion { motion = Clip("Anim_Slide"), timeScale = 1, directBlendParameter = "BodySet" },
                new ChildMotion { motion = tpsSlide, threshold = 1, timeScale = tpsSlide.length / 0.55f, directBlendParameter = "BodySet" }
            };
            slide.motion = slides;
            EditorUtility.SetDirty(slide);
        }

        [MenuItem("Zero_Point/Animation Steps/Refresh Standing Locomotion")]
        public static void RefreshStandingLocomotion()
        {
            var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            SetBodyMotions(ctrl, MeasureClipSpeeds());
            ConfigureActions(ctrl);
            EditorUtility.SetDirty(ctrl);
            AssetDatabase.SaveAssetIfDirty(ctrl);
        }

        [MenuItem("Zero_Point/Animation Steps/3 Build Animator Controller", priority = 42)]
        public static ClipSpeeds BuildController()
        {
            var idle = Clip("Anim_Idle");
            var crouchIdle = Clip("Anim_Crouch_Idle");
            var crouchWalk = Clip("Anim_Crouch_Walk");
            var fall = Clip("Anim_Fall_Loop");

            if (!idle || !crouchIdle || !fall)
            {
                Debug.LogError("[Zero_Point] Missing required clips (Idle, Crouch_Idle, Fall_Loop). Run steps 1 and 2 first.");
                return null;
            }

            var sp = MeasureClipSpeeds();
            Debug.Log($"[Zero_Point] Clip speeds m/s: walk F{sp.walkFwd:0.00} B{sp.walkBwd:0.00} S{sp.walkSide:0.00} | run F{sp.runFwd:0.00} B{sp.runBwd:0.00} S{sp.runSide:0.00} | sprint {sp.sprintFwd:0.00} | crouch {sp.crouchFwd:0.00}");

            if (!AssetDatabase.IsValidFolder(ControllerFolder))
                AssetDatabase.CreateFolder("Assets/_Project", "Animation");
            AssetDatabase.DeleteAsset(ControllerPath);
            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);

            ctrl.AddParameter("MoveX", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("MoveZ", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("AnimSpeed", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("IsGrounded", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("IsCrouching", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("IsSliding", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("Traversal", AnimatorControllerParameterType.Int);      // 0 none, 1 vault, 2 mantle, 3 ledge hang, 4 climb from hang
            ctrl.AddParameter("TraversalSpeed", AnimatorControllerParameterType.Float);
            var ps = ctrl.parameters;
            foreach (var p in ps)
            {
                if (p.name == "AnimSpeed" || p.name == "TraversalSpeed") p.defaultFloat = 1f;
                if (p.name == "IsGrounded") p.defaultBool = true;
            }
            ctrl.parameters = ps;

            var sm = ctrl.layers[0].stateMachine;

            // Standing locomotion: 2D blend placed at each clip's real velocity.
            var locoState = ctrl.CreateBlendTreeInController("Locomotion", out BlendTree loco, 0);
            loco.blendType = BlendTreeType.FreeformDirectional2D;
            loco.blendParameter = "MoveX";
            loco.blendParameterY = "MoveZ";
            loco.useAutomaticThresholds = false;
            locoState.speedParameterActive = true;
            locoState.speedParameter = "AnimSpeed";
            locoState.tag = "Locomotion";
            locoState.iKOnFeet = true;

            // Crouch: only a forward crouch walk exists, so it is reused (reversed for backwards).
            var crouchState = ctrl.CreateBlendTreeInController("Crouch", out BlendTree crouch, 0);
            crouch.blendType = BlendTreeType.FreeformDirectional2D;
            crouch.blendParameter = "MoveX";
            crouch.blendParameterY = "MoveZ";
            crouch.useAutomaticThresholds = false;
            crouch.AddChild(crouchIdle, Vector2.zero);
            if (crouchWalk)
            {
                float v = sp.crouchFwd;
                crouch.AddChild(crouchWalk, new Vector2(0, v));
                crouch.AddChild(crouchWalk, new Vector2(0, -v));
                crouch.AddChild(crouchWalk, new Vector2(-v, 0));
                crouch.AddChild(crouchWalk, new Vector2(v, 0));
                var ch = crouch.children;
                ch[2].timeScale = -1f; // backwards = forward clip played in reverse
                crouch.children = ch;
            }
            crouchState.speedParameterActive = true;
            crouchState.speedParameter = "AnimSpeed";
            crouchState.tag = "Locomotion";
            crouchState.iKOnFeet = true;

            var fallState = sm.AddState("Fall");
            fallState.motion = fall;

            // Both slides play once and hold the low pose until the motor exits.
            var slideState = sm.AddState("Slide");
            SetBodyMotions(ctrl, sp);

            // Vault / mantle: proper clips if downloaded (Anim_Vault / Anim_Mantle), placeholder poses otherwise.
            var vaultClip = Clip("Anim_Vault");
            var mantleClip = Clip("Anim_Mantle");
            var vaultState = sm.AddState("Vault");
            vaultState.motion = vaultClip ? vaultClip : fall;
            var mantleState = sm.AddState("Mantle");
            mantleState.motion = mantleClip ? mantleClip : crouchIdle;
            var hangClip = Clip("Anim_Ledge_Hang");
            var hangState = sm.AddState("Hang");
            hangState.motion = hangClip ? hangClip : fall;
            // Ledge hang set: LedgeGrab (catch, swing in) -> Hang loop; LedgeClimb when jump is pressed.
            var grabClip = Clip("Anim_Ledge_Grab");
            var grabState = grabClip ? sm.AddState("LedgeGrab") : null;
            if (grabState) grabState.motion = grabClip;
            var climbClip = Clip("Anim_Ledge_Climb");
            var climbState = sm.AddState("LedgeClimb");
            climbState.motion = climbClip ? climbClip : mantleState.motion;
            var traversalStates = new List<AnimatorState> { vaultState, mantleState, hangState, climbState };
            if (grabState) traversalStates.Add(grabState);
            foreach (var st in traversalStates)
            {
                st.tag = "Traversal";
                st.speedParameterActive = true;
                st.speedParameter = "TraversalSpeed";
            }
            var anyTransitions = new List<AnimatorStateTransition>();
            void AnyTo(AnimatorState st, int value)
            {
                var t = sm.AddAnyStateTransition(st);
                t.AddCondition(AnimatorConditionMode.Equals, value, "Traversal");
                anyTransitions.Add(t);
            }
            AnyTo(vaultState, 1);
            AnyTo(mantleState, 2);
            AnyTo(climbState, 4);
            if (grabState)
            {
                // Not from Any State: that would restart the grab every frame while hanging (Traversal stays 3).
                foreach (var from in new[] { locoState, crouchState, fallState, slideState, vaultState, mantleState })
                {
                    var t = from.AddTransition(grabState);
                    t.hasExitTime = false;
                    t.duration = 0.06f;
                    t.AddCondition(AnimatorConditionMode.Equals, 3f, "Traversal");
                }
                var settle = grabState.AddTransition(hangState);
                settle.hasExitTime = true;
                settle.exitTime = 0.9f;
                settle.duration = 0.1f;
            }
            else AnyTo(hangState, 3);
            foreach (var t in anyTransitions)
            {
                t.hasExitTime = false;
                t.duration = 0.08f;
                t.canTransitionToSelf = false;
            }
            foreach (var st in traversalStates)
            {
                var back = st.AddTransition(locoState);
                back.hasExitTime = false;
                back.duration = 0.15f;
                back.AddCondition(AnimatorConditionMode.Equals, 0f, "Traversal");
            }
            sp.vaultLength = vaultClip ? vaultClip.length : 0f;
            sp.mantleLength = mantleClip ? mantleClip.length : 0f;
            sp.ledgeClimbLength = climbClip ? climbClip.length : sp.mantleLength;

            sm.defaultState = locoState;

            // Foot IK needs the IK pass on the base layer.
            var layers = ctrl.layers;
            layers[0].iKPass = true;
            ctrl.layers = layers;
            PlaceStates(sm);
            ConfigureActions(ctrl);

            const AnimatorConditionMode T = AnimatorConditionMode.If, F = AnimatorConditionMode.IfNot;
            Link(locoState, crouchState, 0.15f, (T, "IsCrouching"), (F, "IsSliding"), (T, "IsGrounded"));
            Link(crouchState, locoState, 0.15f, (F, "IsCrouching"));
            Link(locoState, slideState, 0.1f, (T, "IsSliding"));
            Link(crouchState, slideState, 0.1f, (T, "IsSliding"));
            Link(slideState, crouchState, 0.15f, (F, "IsSliding"), (T, "IsCrouching"));
            Link(slideState, locoState, 0.15f, (F, "IsSliding"), (F, "IsCrouching"));
            Link(locoState, fallState, 0.1f, (F, "IsGrounded"));
            Link(crouchState, fallState, 0.1f, (F, "IsGrounded"));
            Link(slideState, fallState, 0.1f, (F, "IsGrounded"));
            Link(fallState, locoState, 0.1f, (T, "IsGrounded"), (F, "IsCrouching"));
            Link(fallState, crouchState, 0.1f, (T, "IsGrounded"), (T, "IsCrouching"));

            EditorUtility.SetDirty(ctrl);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Zero_Point] Animator Controller built at {ControllerPath}");
            ReconnectSceneAnimators(ctrl);
            return sp;
        }

        /// <summary>
        /// The rebuild deletes and recreates the controller asset (new GUID), which leaves the player's
        /// Animator pointing at nothing. Hook every player Animator in the open scenes back up.
        /// </summary>
        static void ReconnectSceneAnimators(RuntimeAnimatorController ctrl)
        {
            int fixedCount = 0;
            foreach (var pa in Object.FindObjectsByType<ZeroPoint.Player.PlayerAnimator>(FindObjectsInactive.Include))
            {
                var animator = pa.animator ? pa.animator : pa.GetComponentInChildren<Animator>(true);
                if (!animator || animator.runtimeAnimatorController == ctrl) continue;
                Undo.RecordObject(animator, "Reconnect Animator Controller");
                animator.runtimeAnimatorController = ctrl;
                EditorUtility.SetDirty(animator);
                EditorSceneManager.MarkSceneDirty(animator.gameObject.scene);
                fixedCount++;
            }
            if (fixedCount > 0)
            {
                EditorSceneManager.SaveOpenScenes();
                Debug.Log($"[Zero_Point] Reconnected the controller on {fixedCount} player Animator(s) and saved the scene.");
            }
        }

        static T GetOrAdd<T>(GameObject go) where T : Component
        {
            var c = go.GetComponent<T>();
            return c ? c : Undo.AddComponent<T>(go);
        }

        static void Link(AnimatorState from, AnimatorState to, float duration, params (AnimatorConditionMode mode, string param)[] conditions)
        {
            var t = from.AddTransition(to);
            t.hasExitTime = false;
            t.duration = duration;
            t.interruptionSource = TransitionInterruptionSource.Destination;
            foreach (var (mode, param) in conditions)
                t.AddCondition(mode, 0f, param);
        }

        static void PlaceStates(AnimatorStateMachine sm)
        {
            var states = sm.states;
            var pos = new Dictionary<string, Vector3>
            {
                { "Locomotion", new Vector3(300, 0) }, { "Crouch", new Vector3(300, 140) },
                { "Slide", new Vector3(560, 140) }, { "Fall", new Vector3(560, 0) },
                { "Vault", new Vector3(560, -140) }, { "Mantle", new Vector3(300, -140) }, { "Hang", new Vector3(40, -140) },
                { "LedgeGrab", new Vector3(40, -280) }, { "LedgeClimb", new Vector3(300, -280) },
            };
            for (int i = 0; i < states.Length; i++)
                if (pos.TryGetValue(states[i].state.name, out var p)) states[i].position = p;
            sm.states = states;
        }

        // ------------------------------------------------------------------ 4. player in scene

        public static void SetupPlayerInScene(ClipSpeeds sp)
        {
            var character = GameObject.Find(CharacterName);
            if (!character)
            {
                Debug.LogError($"[Zero_Point] '{CharacterName}' not found in the open scene. Run Zero_Point > Setup UE Character first.");
                return;
            }

            var player = GameObject.Find("Player");
            if (!player)
            {
                player = new GameObject("Player");
                Undo.RegisterCreatedObjectUndo(player, "Create Player");
                player.transform.SetPositionAndRotation(new Vector3(character.transform.position.x, 0.05f, character.transform.position.z), Quaternion.identity);
            }
            player.layer = 2; // Ignore Raycast: the player never hits its own checks

            var cc = GetOrAdd<CharacterController>(player);
            cc.radius = 0.35f; cc.height = 1.8f; cc.center = new Vector3(0, 0.9f, 0);
            var input = GetOrAdd<PlayerInputReader>(player);
            var motor = GetOrAdd<PlayerMotor>(player);
            var hud = GetOrAdd<PlayerDebugHUD>(player);
            hud.motor = motor;

            Undo.SetTransformParent(character.transform, player.transform, "Parent character");
            character.transform.localPosition = Vector3.zero;
            character.transform.localRotation = Quaternion.identity;
            foreach (var t in character.GetComponentsInChildren<Transform>(true))
                t.gameObject.layer = 0;

            var animator = GetOrAdd<Animator>(character);
            animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ControllerPath);
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            // Camera: reuse the scene's main camera.
            var cam = Camera.main;
            if (!cam)
            {
                var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
                Undo.RegisterCreatedObjectUndo(camGo, "Create Camera");
                cam = camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
            }
            var rig = GetOrAdd<PlayerCameraRig>(cam.gameObject);
            rig.motor = motor;
            rig.input = input;
            rig.viewMode = PlayerCameraRig.ViewMode.ThirdPersonShoulder;
            rig.settings = ZeroPoint.EditorTools.CameraSettingsAsset.GetOrCreate();

            var pa = GetOrAdd<PlayerAnimator>(player);
            pa.motor = motor;
            pa.input = input;
            pa.animator = animator;
            pa.model = character.transform;
            pa.cameraRig = rig;
            pa.standForwardTop = sp.sprintFwd;
            pa.standRunTop = sp.runFwd;
            pa.standBackTop = sp.runBwd;
            pa.standSideTop = sp.runSide;
            pa.crouchTop = sp.crouchFwd;
            pa.vaultClipLength = sp.vaultLength;
            pa.mantleClipLength = sp.mantleLength;
            pa.ledgeClimbClipLength = sp.ledgeClimbLength;

            var feet = GetOrAdd<FootPlacementIK>(character);
            feet.motor = motor;
            var rootMotion = GetOrAdd<CharacterRootMotion>(character);
            rootMotion.motor = motor;
            rootMotion.playerAnimator = pa;

            foreach (var o in new Object[] { player, character, cam.gameObject, animator, rig, pa, feet, rootMotion })
                EditorUtility.SetDirty(o);
            EditorSceneManager.MarkSceneDirty(player.scene);
            Selection.activeGameObject = player;
            // First-person arms on their own overlay camera (shown when V switches to first person).
            FirstPersonArmsSetup.SetupInScene();

            Debug.Log($"[Zero_Point] Third-person Player ready in '{player.scene.name}'. Press Play: WASD, mouse, Space, Shift, C. V switches first/third person.");
        }
    }
}
