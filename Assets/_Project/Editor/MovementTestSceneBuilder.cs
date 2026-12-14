using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using ZeroPoint.Player;

namespace ZeroPoint.EditorTools
{
    /// <summary>
    /// Menu: Zero_Point > Build Movement Test Scene.
    /// Builds a greybox level (bhop runway, gap jumps, ledges, stairs, ramps, crouch tunnel, surf ramp)
    /// with a ready-to-play player, and saves it to Assets/_Project/Scenes/MovementTest.unity.
    /// </summary>
    public static class MovementTestSceneBuilder
    {
        const string Root = "Assets/_Project";
        const string ScenePath = Root + "/Scenes/MovementTest.unity";
        const string MatFolder = Root + "/Materials/Greybox";
        const string GridPath = Root + "/Textures/Greybox_Grid.png";

        static Material _floor, _wall, _ramp, _platform, _accent;

        const string SampleScenePath = "Assets/Scenes/SampleScene.unity";
        const string CharacterModelPath = "Assets/_Project/Art/Character/Mixamo_RIG_UE.fbx";
        const string CharacterName = "UE_Character";

        [MenuItem("Zero_Point/Build Movement Test Scene", priority = 0)]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (File.Exists(ScenePath) &&
                !EditorUtility.DisplayDialog("Zero_Point", "MovementTest scene already exists. Rebuild it from scratch?", "Rebuild", "Cancel"))
                return;
            BuildScene();
        }

        /// <summary>Headless entry point: Unity -batchmode -executeMethod ZeroPoint.EditorTools.MovementTestSceneBuilder.BuildBatch</summary>
        public static void BuildBatch()
        {
            bool ok = false;
            try { ok = BuildScene(); }
            catch (System.Exception e) { Debug.LogException(e); }
            Debug.Log("[Zero_Point] MovementTest batch build " + (ok ? "SUCCEEDED" : "FAILED"));
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }

        static bool BuildScene()
        {
            EnsureFolder(Root + "/Scenes");
            EnsureFolder(MatFolder);
            EnsureFolder(Root + "/Textures");

            Texture2D grid = GetOrCreateGridTexture();
            _floor = GetOrCreateMaterial("Floor", new Color(0.55f, 0.56f, 0.58f), grid);
            _wall = GetOrCreateMaterial("Wall", new Color(0.62f, 0.68f, 0.78f), grid);
            _ramp = GetOrCreateMaterial("Ramp", new Color(0.95f, 0.6f, 0.3f), grid);
            _platform = GetOrCreateMaterial("Platform", new Color(0.35f, 0.75f, 0.72f), grid);
            _accent = GetOrCreateMaterial("Accent", new Color(0.95f, 0.85f, 0.25f), null);

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            BuildLighting();

            Transform level = new GameObject("Level").transform;
            BuildLevel(level);

            GameObject player = BuildPlayer(new Vector3(0f, 0.05f, -6f));
            if (!player) return false;

            EditorSceneManager.SaveScene(scene, ScenePath);
            AddToBuildSettings(ScenePath);
            Selection.activeGameObject = player;
            Debug.Log("[Zero_Point] Movement test scene built at " + ScenePath + ". Press Play to try it.");
            return true;
        }

        // ------------------------------------------------------------------ level

        static void BuildLevel(Transform root)
        {
            Box("Floor", root, new Vector3(0f, -0.5f, 40f), new Vector3(200f, 1f, 200f), Quaternion.identity, _floor);

            // Bhop runway straight ahead, with a marker every 10 m.
            Transform runway = Group("Bhop Runway", root);
            Label(runway, "BHOP RUNWAY", new Vector3(0f, 2.5f, 2f), 2f);
            for (int i = 1; i <= 13; i++)
            {
                float z = i * 10f;
                Box($"Marker {z}m", runway, new Vector3(0f, 0.01f, z), new Vector3(8f, 0.02f, 0.25f), Quaternion.identity, _accent);
                Label(runway, $"{z:0} m", new Vector3(-5f, 0.6f, z));
            }

            // Gap jumps: increasing distances. Bigger ones need sprint, slide-jump or bhop speed.
            Transform gaps = Group("Gap Jumps", root);
            Label(gaps, "GAP JUMPS", new Vector3(-14f, 3.5f, 0f), 2f);
            float[] gapSizes = { 2f, 3f, 4f, 5f, 6f, 7f };
            float zStart = 2f;
            Box("Gap Platform 0", gaps, new Vector3(-14f, 0.5f, zStart + 2f), new Vector3(4f, 1f, 4f), Quaternion.identity, _platform);
            float zEnd = zStart + 4f;
            for (int i = 0; i < gapSizes.Length; i++)
            {
                float g = gapSizes[i];
                Label(gaps, $"{g:0} m", new Vector3(-14f, 2.2f, zEnd + g * 0.5f));
                float next = zEnd + g;
                Box($"Gap Platform {i + 1}", gaps, new Vector3(-14f, 0.5f, next + 2f), new Vector3(4f, 1f, 4f), Quaternion.identity, _platform);
                zEnd = next + 4f;
            }

            // Ledge heights: normal jump, crouch-jump, unreachable.
            Transform ledges = Group("Ledges", root);
            Label(ledges, "LEDGES", new Vector3(14f, 3.5f, 0f), 2f);
            (float h, string name)[] ledgeSet = { (0.5f, "0.5 m"), (0.9f, "0.9 m jump"), (1.5f, "1.5 m crouch-jump"), (2.2f, "2.2 m too high") };
            for (int i = 0; i < ledgeSet.Length; i++)
            {
                float z = 4f + i * 6f;
                Box($"Ledge {ledgeSet[i].name}", ledges, new Vector3(14f, ledgeSet[i].h * 0.5f, z), new Vector3(3f, ledgeSet[i].h, 3f), Quaternion.identity, _platform);
                Label(ledges, ledgeSet[i].h == 2.2f ? "2.2 m jump grab" : ledgeSet[i].name, new Vector3(14f, ledgeSet[i].h + 0.8f, z - 1.6f));
            }

            // Stairs: 10 steps of 20 cm.
            Transform stairs = Group("Stairs", root);
            Label(stairs, "STAIRS", new Vector3(26f, 3.5f, 2f), 2f);
            for (int i = 0; i < 10; i++)
            {
                float h = (i + 1) * 0.2f;
                Box($"Step {i + 1}", stairs, new Vector3(26f, h * 0.5f, 4f + i * 0.35f + 0.175f), new Vector3(3f, h, 0.35f), Quaternion.identity, _wall);
            }
            Box("Stairs Top", stairs, new Vector3(26f, 1f, 4f + 3.5f + 1.5f), new Vector3(3f, 2f, 3f), Quaternion.identity, _wall);

            // Crouch tunnel: 1.3 m ceiling.
            Transform tunnel = Group("Crouch Tunnel", root);
            Label(tunnel, "CROUCH TUNNEL", new Vector3(40f, 2.6f, 2f), 1.5f);
            Box("Tunnel Wall L", tunnel, new Vector3(38.75f, 0.65f, 8f), new Vector3(0.5f, 1.3f, 8f), Quaternion.identity, _wall);
            Box("Tunnel Wall R", tunnel, new Vector3(41.25f, 0.65f, 8f), new Vector3(0.5f, 1.3f, 8f), Quaternion.identity, _wall);
            Box("Tunnel Roof", tunnel, new Vector3(40f, 1.55f, 8f), new Vector3(3f, 0.5f, 8f), Quaternion.identity, _wall);

            // Ramps: walkable, steep, too steep (you slide off). Also good for slide boosts and launches.
            Transform ramps = Group("Ramps", root);
            Label(ramps, "RAMPS", new Vector3(-33f, 4.5f, 2f), 2f);
            float[] angles = { 15f, 30f, 44f, 55f };
            for (int i = 0; i < angles.Length; i++)
            {
                float x = -24f - i * 6f;
                Ramp($"Ramp {angles[i]:0}°", ramps, x, 5f, angles[i], 8f, 4f, _ramp);
                Label(ramps, angles[i] > 46f ? $"{angles[i]:0}° too steep" : $"{angles[i]:0}°", new Vector3(x, 1f, 4f));
            }

            BuildSurf(Group("Surf", root));
        }

        static void BuildSurf(Transform root)
        {
            const float x = -70f;
            Label(root, "SURF  (go up, jump onto either side, hold A/D into the slope)", new Vector3(x, 2.5f, -22f), 1.2f);

            // Access ramp up to a launch platform.
            const float accessAngle = 18f, accessLength = 26f;
            Ramp("Surf Access Ramp", root, x, -20f, accessAngle, accessLength, 5f, _ramp);
            float topY = accessLength * Mathf.Sin(accessAngle * Mathf.Deg2Rad);
            float topZ = -20f + accessLength * Mathf.Cos(accessAngle * Mathf.Deg2Rad);
            Box("Surf Launch Platform", root, new Vector3(x, topY - 0.25f, topZ + 3f), new Vector3(6f, 0.5f, 6f), Quaternion.identity, _platform);

            // A long ridge with 60° sides. Too steep to stand on, so you slide along it: that's surfing.
            const float ridgeY = 6f, side = 7f, thick = 0.5f, length = 60f, angle = 60f;
            float zc = topZ + 9f + length * 0.5f;
            float c = Mathf.Cos(angle * Mathf.Deg2Rad), s = Mathf.Sin(angle * Mathf.Deg2Rad);
            Vector3 ridge = new Vector3(x, ridgeY, zc);

            // Left slab faces -x: Euler z +angle, high edge at local +x.
            Vector3 leftOffset = new Vector3(side * 0.5f * c - thick * 0.5f * s, side * 0.5f * s + thick * 0.5f * c, 0f);
            Box("Surf Side L", root, ridge - leftOffset, new Vector3(side, thick, length), Quaternion.Euler(0f, 0f, angle), _wall);

            // Right slab faces +x: Euler z -angle, high edge at local -x.
            Vector3 rightOffset = new Vector3(-side * 0.5f * c + thick * 0.5f * s, side * 0.5f * s + thick * 0.5f * c, 0f);
            Box("Surf Side R", root, ridge - rightOffset, new Vector3(side, thick, length), Quaternion.Euler(0f, 0f, -angle), _wall);
        }

        /// <summary>A slab rising toward +z whose low top edge sits on the floor at z0.</summary>
        static void Ramp(string name, Transform parent, float x, float z0, float angleDeg, float length, float width, Material mat)
        {
            const float t = 0.5f;
            float a = angleDeg * Mathf.Deg2Rad;
            float c = Mathf.Cos(a), s = Mathf.Sin(a);
            Vector3 center = new Vector3(x, -(t * 0.5f * c - length * 0.5f * s), z0 + t * 0.5f * s + length * 0.5f * c);
            Box(name, parent, center, new Vector3(width, t, length), Quaternion.Euler(-angleDeg, 0f, 0f), mat);
        }

        // ------------------------------------------------------------------ player & lighting

        /// <summary>
        /// The same Player as SampleScene: character model, Animator, foot IK, root motion and the third-person
        /// camera rig. Tuned values (movement settings, IK, camera) are copied from SampleScene when it exists.
        /// </summary>
        static GameObject BuildPlayer(Vector3 spawn)
        {
            Scene target = SceneManager.GetActiveScene();

            var model = AssetDatabase.LoadAssetAtPath<GameObject>(CharacterModelPath);
            Avatar avatar = null;
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(CharacterModelPath))
                if (o is Avatar a) { avatar = a; break; }
            if (!model || !avatar || !avatar.isHuman)
            {
                Debug.LogError("[Zero_Point] Character model or Humanoid avatar missing at " + CharacterModelPath + ". Run Zero_Point > Setup UE Character first.");
                return null;
            }

            var player = new GameObject("Player");
            player.transform.SetPositionAndRotation(spawn, Quaternion.identity);
            player.AddComponent<CharacterController>();
            player.AddComponent<PlayerInputReader>();
            player.AddComponent<PlayerMotor>();
            player.AddComponent<PlayerDebugHUD>();
            player.AddComponent<PlayerAnimator>();

            var character = (GameObject)PrefabUtility.InstantiatePrefab(model, target);
            character.name = CharacterName;
            character.transform.SetPositionAndRotation(spawn, Quaternion.identity);
            var animator = character.GetComponent<Animator>();
            if (!animator) animator = character.AddComponent<Animator>();
            animator.avatar = avatar;
            character.AddComponent<FootPlacementIK>();
            character.AddComponent<CharacterRootMotion>();

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.SetPositionAndRotation(spawn + Vector3.up * 1.62f, Quaternion.identity);
            camGo.AddComponent<Camera>();
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<PlayerCameraRig>();

            CopyTuningFromSampleScene(target, player, character, camGo);

            // Wires every reference (motor, input, animator, camera rig, clip speeds) inside this scene.
            CharacterAnimationSetup.SetupPlayerInScene(CharacterAnimationSetup.MeasureClipSpeeds());
            player.transform.SetPositionAndRotation(spawn, Quaternion.identity);

            LogEmptyReferences(player, character, camGo);
            if (!animator.runtimeAnimatorController || !player.GetComponent<PlayerAnimator>().animator)
            {
                Debug.LogError("[Zero_Point] The MovementTest player was not wired up (no Animator Controller). Run Zero_Point > Setup Character Movement (All) first.");
                return null;
            }
            return player;
        }

        /// <summary>Copies component values from SampleScene's Player, UE_Character and Main Camera, so both scenes play the same.</summary>
        static void CopyTuningFromSampleScene(Scene target, GameObject player, GameObject character, GameObject cam)
        {
            if (!File.Exists(SampleScenePath))
            {
                Debug.LogWarning("[Zero_Point] SampleScene not found; the MovementTest player uses default values.");
                return;
            }
            Scene sample = EditorSceneManager.OpenScene(SampleScenePath, OpenSceneMode.Additive);
            try
            {
                GameObject srcPlayer = null, srcCam = null;
                foreach (var root in sample.GetRootGameObjects())
                {
                    if (root.GetComponent<PlayerMotor>()) srcPlayer = root;
                    var rig = root.GetComponentInChildren<PlayerCameraRig>(true);
                    if (rig) srcCam = rig.gameObject;
                }
                if (!srcPlayer) { Debug.LogWarning("[Zero_Point] No Player in SampleScene; using default values."); return; }
                var srcFeet = srcPlayer.GetComponentInChildren<FootPlacementIK>(true);
                GameObject srcCharacter = srcFeet ? srcFeet.gameObject : null;

                int copied = 0;
                copied += Copy<CharacterController>(srcPlayer, player);
                copied += Copy<PlayerInputReader>(srcPlayer, player);
                copied += Copy<PlayerMotor>(srcPlayer, player);
                copied += Copy<PlayerDebugHUD>(srcPlayer, player);
                copied += Copy<PlayerAnimator>(srcPlayer, player);
                if (srcCharacter)
                {
                    copied += Copy<FootPlacementIK>(srcCharacter, character);
                    copied += Copy<CharacterRootMotion>(srcCharacter, character);
                }
                if (srcCam)
                {
                    copied += Copy<Camera>(srcCam, cam);
                    copied += Copy<PlayerCameraRig>(srcCam, cam);
                }
                Debug.Log($"[Zero_Point] Copied tuned values from SampleScene on {copied} component(s).");
            }
            finally
            {
                SceneManager.SetActiveScene(target);
                // Closing the scene clears any copied reference that pointed into it; SetupPlayerInScene re-links them.
                EditorSceneManager.CloseScene(sample, true);
            }
        }

        static int Copy<T>(GameObject from, GameObject to) where T : Component
        {
            var src = from.GetComponent<T>();
            var dst = to.GetComponent<T>();
            if (!src || !dst) return 0;
            EditorUtility.CopySerialized(src, dst);
            return 1;
        }

        /// <summary>Lists reference fields left empty on the player's scripts, so a missed link shows up in the log.</summary>
        static void LogEmptyReferences(params GameObject[] objects)
        {
            var empty = new List<string>();
            foreach (var go in objects)
            foreach (var comp in go.GetComponents<MonoBehaviour>())
            {
                if (!comp) continue;
                var it = new SerializedObject(comp).GetIterator();
                while (it.NextVisible(true))
                    if (it.propertyType == SerializedPropertyType.ObjectReference && it.name != "m_Script" && !it.objectReferenceValue)
                        empty.Add($"{comp.GetType().Name}.{it.propertyPath}");
            }
            Debug.Log("[Zero_Point] Empty reference fields on the player: " + (empty.Count == 0 ? "none" : string.Join(", ", empty)));
        }

        static void BuildLighting()
        {
            var sunGo = new GameObject("Sun");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.3f;
            sun.color = new Color(1f, 0.96f, 0.9f);
            sun.shadows = LightShadows.Soft;
            sunGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            RenderSettings.sun = sun;

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.55f, 0.6f, 0.7f);
            RenderSettings.ambientEquatorColor = new Color(0.4f, 0.42f, 0.45f);
            RenderSettings.ambientGroundColor = new Color(0.2f, 0.2f, 0.2f);
            if (!RenderSettings.skybox)
                RenderSettings.skybox = AssetDatabase.GetBuiltinExtraResource<Material>("Default-Skybox.mat");
        }

        // ------------------------------------------------------------------ helpers

        static Transform Group(string name, Transform parent)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

        static GameObject Box(string name, Transform parent, Vector3 center, Vector3 size, Quaternion rotation, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(center, rotation);
            go.AddComponent<MeshFilter>().sharedMesh = BoxMesh(size);
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            go.AddComponent<BoxCollider>().size = size;
            return go;
        }

        /// <summary>Box mesh with UVs in metres, so the grid texture is 1 m per cell on any size.</summary>
        static Mesh BoxMesh(Vector3 size)
        {
            Vector3 h = size * 0.5f;
            var verts = new List<Vector3>(24);
            var normals = new List<Vector3>(24);
            var uvs = new List<Vector2>(24);
            var tris = new List<int>(36);

            void Face(Vector3 n, Vector3 u)
            {
                Vector3 v = Vector3.Cross(u, n);
                float hn = Mathf.Abs(Vector3.Dot(n, h));
                float hu = Mathf.Abs(Vector3.Dot(u, h));
                float hv = Mathf.Abs(Vector3.Dot(v, h));
                Vector3 c = n * hn;
                int start = verts.Count;
                Vector3[] corners =
                {
                    c - u * hu - v * hv,
                    c - u * hu + v * hv,
                    c + u * hu + v * hv,
                    c + u * hu - v * hv,
                };
                foreach (var p in corners)
                {
                    verts.Add(p);
                    normals.Add(n);
                    uvs.Add(new Vector2(Vector3.Dot(p, u), Vector3.Dot(p, v)));
                }
                tris.Add(start); tris.Add(start + 1); tris.Add(start + 2);
                tris.Add(start); tris.Add(start + 2); tris.Add(start + 3);
            }

            Face(Vector3.up, Vector3.right);
            Face(Vector3.down, Vector3.right);
            Face(Vector3.right, Vector3.forward);
            Face(Vector3.left, Vector3.forward);
            Face(Vector3.forward, Vector3.right);
            Face(Vector3.back, Vector3.right);

            var mesh = new Mesh { name = $"Box {size.x:0.##}x{size.y:0.##}x{size.z:0.##}" };
            mesh.SetVertices(verts);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            return mesh;
        }

        static void Label(Transform parent, string text, Vector3 position, float scale = 1f)
        {
            var go = new GameObject("Label " + text);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            var tm = go.AddComponent<TextMesh>();
            tm.text = text;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.fontSize = 64;
            tm.characterSize = 0.05f * scale;
            tm.color = Color.white;
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font)
            {
                tm.font = font;
                go.GetComponent<MeshRenderer>().sharedMaterial = font.material;
            }
        }

        static Material GetOrCreateMaterial(string name, Color color, Texture2D tex)
        {
            string path = $"{MatFolder}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat) return mat;

            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader) shader = Shader.Find("Standard");
            mat = new Material(shader);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (tex)
            {
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
                if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
            }
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.15f);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        static Texture2D GetOrCreateGridTexture()
        {
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(GridPath);
            if (existing) return existing;

            const int size = 512;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                bool major = x < 3 || x >= size - 3 || y < 3 || y >= size - 3;
                bool minor = Mathf.Abs(x - size / 2) < 2 || Mathf.Abs(y - size / 2) < 2;
                byte v = major ? (byte)70 : minor ? (byte)160 : (byte)225;
                px[y * size + x] = new Color32(v, v, v, 255);
            }
            tex.SetPixels32(px);
            tex.Apply();
            File.WriteAllBytes(GridPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(GridPath);
            if (AssetImporter.GetAtPath(GridPath) is TextureImporter importer)
            {
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.anisoLevel = 8;
                importer.mipmapEnabled = true;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(GridPath);
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            if (!string.IsNullOrEmpty(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        static void AddToBuildSettings(string path)
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (scenes.Exists(s => s.path == path)) return;
            scenes.Insert(0, new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
