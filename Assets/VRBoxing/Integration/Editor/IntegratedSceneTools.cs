using System;
using System.IO;
using System.Linq;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEditor.XR.OpenXR.Features;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features.Interactions;
using UnityEngine.XR.OpenXR.Features.MetaQuestSupport;
using VRBoxing.Duy;
using VRBoxing.Khoa;
using VRBoxing.Phung;

namespace VRBoxing.Integration.Editor
{
    public static class IntegratedSceneTools
    {
        private const string Root = "Assets/VRBoxing/Integration";
        internal const string ScenePath = Root + "/BoxingIntegrated.unity";
        private const string ActionsPath = Root + "/BoxingTracking.inputactions";
        private const string Menu = "VR Boxing/Integration/";
        private const string TouchPlusLayout = "<" + nameof(MetaQuestTouchPlusControllerProfile.QuestTouchPlusController) + ">";
        private const string TouchLayout = "<" + nameof(OculusTouchControllerProfile.OculusTouchController) + ">";
        private static readonly string[] CombatLayers = { "PlayerGlove", "EnemyGlove", "PlayerHitBox", "EnemyHitBox" };

        [MenuItem(Menu + "Open Integrated Scene")]
        public static void OpenScene()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(ScenePath);
        }

        public static void CreateScene()
        {
            if (File.Exists(ScenePath)) throw new InvalidOperationException("The integrated scene already exists.");
            foreach (string layer in CombatLayers) Layer(layer);
            InputActionAsset actions = CreateActions();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            Transform arena = new GameObject("Arena").transform;
            Material floorMaterial = MakeMaterial("Canvas", new Color(.12f, .20f, .30f));
            Material rope = MakeMaterial("Rope", new Color(.72f, .80f, .90f));
            Material blue = MakeMaterial("Player", new Color(.08f, .42f, .86f));
            Material red = MakeMaterial("Opponent", new Color(.80f, .16f, .13f));
            Material skin = MakeMaterial("OpponentHead", new Color(.88f, .61f, .42f));
            Transform ringFloor = MakeRing(arena, floorMaterial, rope, red);

            GameObject systems = new GameObject("Khoa Match Systems");
            GameManager match = systems.AddComponent<GameManager>();
            match.settings.RoundSeconds = 45f;
            match.settings.RestSeconds = 8f;
            match.settings.ResetHealthBetweenRounds = true;
            systems.AddComponent<MatchAudio>().gameManager = match;
            UIManager ui = systems.AddComponent<UIManager>();
            ui.gameManager = match;
            ui.desktopControlsHint = PlayerTracking.DesktopControlsHint;
            ui.panelDistance = .75f;
            ui.panelWidth = .82f;
            ui.xrSelectAction = Reference("Select");

            Transform rig = new GameObject("XR Origin").transform;
            Transform offset = Child("Camera Offset", rig, Vector3.zero);
            Transform head = Child("Main Camera", offset, Vector3.up * 1.7f);
            head.gameObject.tag = "MainCamera";
            Camera camera = head.gameObject.AddComponent<Camera>();
            head.gameObject.AddComponent<AudioListener>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.035f, .053f, .085f);
            camera.nearClipPlane = .035f;
            camera.farClipPlane = 35f;
            camera.fieldOfView = 66f;
            XROrigin origin = rig.gameObject.AddComponent<XROrigin>();
            origin.Camera = camera;
            origin.CameraFloorOffsetObject = offset.gameObject;
            origin.RequestedTrackingOriginMode = XROrigin.TrackingOriginMode.Floor;
            ui.viewCamera = camera;

            Fighter player = MakeFighter("Player", match, FighterSide.Player);
            HitBox playerHead = MakeHitBox("HeadHitBox", player.transform, new Vector3(0, 1.7f, 0),
                player, HitZone.Head, "PlayerHitBox", null);
            HitBox playerBody = MakeHitBox("BodyHitBox", player.transform, new Vector3(0, 1.24f, 0),
                player, HitZone.Body, "PlayerHitBox", null);

            Transform left = Child("LeftHand", offset, new Vector3(-.26f, 1.33f, .22f));
            Transform right = Child("RightHand", offset, new Vector3(.26f, 1.33f, .22f));
            PunchDetector leftPunch = MakePlayerGlove(left, offset, head, player.matchBridge, HandSide.Left, blue);
            PunchDetector rightPunch = MakePlayerGlove(right, offset, head, player.matchBridge, HandSide.Right, blue);

            Fighter enemy = MakeFighter("Enemy_AI", match, FighterSide.Enemy);
            enemy.resetSpawnPose = true;
            enemy.transform.SetPositionAndRotation(new Vector3(0, 0, .98f), Quaternion.Euler(0, 180f, 0));
            Transform anatomy = Child("Anatomy", enemy.transform, Vector3.zero);
            MakeHitBox("HeadHitBox", anatomy, new Vector3(0, 1.7f, 0), enemy, HitZone.Head, "EnemyHitBox", skin);
            MakeHitBox("BodyHitBox", anatomy, new Vector3(0, 1.21f, 0), enemy, HitZone.Body, "EnemyHitBox", red);
            Primitive("Hips", PrimitiveType.Capsule, anatomy, new Vector3(0, .73f, 0), new Vector3(.32f, .26f, .26f), floorMaterial);
            Primitive("LeftFoot", PrimitiveType.Capsule, anatomy, new Vector3(-.13f, .36f, 0), new Vector3(.16f, .34f, .18f), floorMaterial);
            Primitive("RightFoot", PrimitiveType.Capsule, anatomy, new Vector3(.13f, .36f, 0), new Vector3(.16f, .34f, .18f), floorMaterial);
            Glove enemyGlove = MakeGlove("StrikingGlove", anatomy, new Vector3(.20f, 1.32f, .25f),
                enemy.matchBridge, HandSide.Right, "EnemyGlove", "PlayerHitBox", red);
            Primitive("GuardGlove", PrimitiveType.Sphere, anatomy, new Vector3(-.20f, 1.44f, .24f), Vector3.one * .16f, red);
            EnemyAI ai = enemy.gameObject.AddComponent<EnemyAI>();
            ai.aiFighter = enemy;
            ai.player = player;
            ai.playerHead = playerHead;
            ai.playerBody = playerBody;
            ai.strikingGlove = enemyGlove;
            ai.ringFloor = ringFloor;

            HeightCalibrator calibrator = rig.gameObject.AddComponent<HeightCalibrator>();
            calibrator.floor = rig;
            calibrator.head = head;
            calibrator.opponentAnatomy = anatomy;
            PlayerTracking tracking = rig.gameObject.AddComponent<PlayerTracking>();
            tracking.actions = actions;
            tracking.head = head;
            tracking.leftAnchor = left;
            tracking.rightAnchor = right;
            tracking.leftPunch = leftPunch;
            tracking.rightPunch = rightPunch;
            tracking.player = player;
            tracking.headHitBox = playerHead;
            tracking.bodyHitBox = playerBody;
            tracking.calibrator = calibrator;
            rig.gameObject.AddComponent<BoxingModels>().Configure(ai, anatomy, tracking);

            if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new IOException("Could not save integrated scene.");
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) }
                .Concat(EditorBuildSettings.scenes.Where(item => item.path != ScenePath)).ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log("Integrated scene saved: " + ScenePath);
        }

        [MenuItem(Menu + "Configure Quest Android")]
        public static void ConfigureQuest()
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
                throw new InvalidOperationException("Install Android Build Support, SDK/NDK Tools and OpenJDK for this Unity Editor first.");
            PlayerSettings.Android.forceInternetPermission = true;
            ConfigureOpenXR(BuildTargetGroup.Android);
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.ximi.vrboxing");
            if (PlayerSettings.Android.minSdkVersion < AndroidSdkVersions.AndroidApiLevel29)
                PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel29;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan });
            AssetDatabase.SaveAssets();
        }

        [MenuItem(Menu + "Enable Quest Link for Editor and PC")]
        public static void EnableQuestLink()
        {
            ConfigureOpenXR(BuildTargetGroup.Standalone);
            AssetDatabase.SaveAssets();
        }

        private static void ConfigureOpenXR(BuildTargetGroup group)
        {
            if (!EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.k_SettingsKey,
                out XRGeneralSettingsPerBuildTarget settings) || settings == null)
            {
                Directory.CreateDirectory("Assets/XR");
                AssetDatabase.Refresh();
                settings = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
                string path = AssetDatabase.GenerateUniqueAssetPath("Assets/XR/XRGeneralSettings.asset");
                AssetDatabase.CreateAsset(settings, path);
                EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey, settings, true);
            }

            if (!settings.HasManagerSettingsForBuildTarget(group)) settings.CreateDefaultManagerSettingsForBuildTarget(group);
            XRGeneralSettings general = settings.SettingsForBuildTarget(group);
            general.InitManagerOnStart = true;
            if (!XRPackageMetadataStore.AssignLoader(general.AssignedSettings, typeof(OpenXRLoader).FullName, group))
                throw new InvalidOperationException("Could not assign OpenXR loader to " + group);
            EditorUtility.SetDirty(general);
            EditorUtility.SetDirty(settings);
            FeatureHelpers.RefreshFeatures(group);
            OpenXRSettings xr = OpenXRSettings.GetSettingsForBuildTargetGroup(group);
            if (xr == null) throw new InvalidOperationException("OpenXR settings are unavailable for " + group);
            EnableFeature<OculusTouchControllerProfile>(xr);
            EnableFeature<MetaQuestTouchPlusControllerProfile>(xr);
            if (group == BuildTargetGroup.Android) EnableFeature<MetaQuestFeature>(xr);
            EditorUtility.SetDirty(xr);
        }

        private static void EnableFeature<T>(OpenXRSettings xr) where T : UnityEngine.XR.OpenXR.Features.OpenXRFeature
        {
            T feature = xr.GetFeature<T>();
            if (feature == null) throw new InvalidOperationException("OpenXR feature not found: " + typeof(T).Name);
            feature.enabled = true;
            EditorUtility.SetDirty(feature);
        }

        [MenuItem(Menu + "Build Integrated Windows")]
        public static void BuildWindows()
        {
            string path = Path.GetFullPath("Builds/Integrated-Windows/VRBoxing-Integrated.exe");
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                target = BuildTarget.StandaloneWindows64,
                locationPathName = path
            });
            if (report.summary.result != BuildResult.Succeeded) throw new BuildFailedException(report.summary.result.ToString());
            Debug.Log("Integrated Windows build: " + path);
        }

        [MenuItem(Menu + "Build Quest APK")]
        public static void BuildQuest()
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                throw new InvalidOperationException("Switch to Android in Build Profiles before building the Quest APK.");
            ConfigureQuest();
            string path = Path.GetFullPath("Builds/Quest/VRBoxing-Integrated.apk");
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            bool previousBundle = EditorUserBuildSettings.buildAppBundle;
            bool previousExport = EditorUserBuildSettings.exportAsGoogleAndroidProject;
            try
            {
                EditorUserBuildSettings.buildAppBundle = false;
                EditorUserBuildSettings.exportAsGoogleAndroidProject = false;
                BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { ScenePath },
                    target = BuildTarget.Android,
                    locationPathName = path
                });
                if (report.summary.result != BuildResult.Succeeded) throw new BuildFailedException(report.summary.result.ToString());
                Debug.Log("Integrated Quest build: " + path);
            }
            finally
            {
                EditorUserBuildSettings.buildAppBundle = previousBundle;
                EditorUserBuildSettings.exportAsGoogleAndroidProject = previousExport;
            }
        }

        private static InputActionAsset CreateActions()
        {
            InputActionAsset asset = ScriptableObject.CreateInstance<InputActionAsset>();
            InputActionMap map = asset.AddActionMap("Tracking");
            AddPose(map, "Head", "<XRHMD>", "centerEyePosition", "centerEyeRotation");
            AddPose(map, "Left", TouchPlusLayout + "{LeftHand}", "devicePosition", "deviceRotation", TouchLayout + "{LeftHand}");
            AddPose(map, "Right", TouchPlusLayout + "{RightHand}", "devicePosition", "deviceRotation", TouchLayout + "{RightHand}");
            InputAction select = map.AddAction("Select", InputActionType.Button);
            InputAction calibrate = map.AddAction("Calibrate", InputActionType.Button);
            InputAction move = map.AddAction("Move", InputActionType.Value, expectedControlLayout: "Vector2");
            foreach (string layout in new[] { TouchPlusLayout, TouchLayout })
            {
                move.AddBinding(layout + "{LeftHand}/thumbstick").WithProcessor("stickDeadzone(min=0.18,max=0.95)");
                select.AddBinding(layout + "{LeftHand}/primaryButton");
                select.AddBinding(layout + "{RightHand}/primaryButton");
                calibrate.AddBinding(layout + "{RightHand}/secondaryButton");
            }
            AddHaptic(map, "Left");
            AddHaptic(map, "Right");
            File.WriteAllText(ActionsPath, asset.ToJson());
            UnityEngine.Object.DestroyImmediate(asset);
            AssetDatabase.ImportAsset(ActionsPath, ImportAssetOptions.ForceSynchronousImport);
            return AssetDatabase.LoadAssetAtPath<InputActionAsset>(ActionsPath);
        }

        private static void AddPose(InputActionMap map, string name, string layout, string position, string rotation, string fallback = null)
        {
            AddBinding(map, name + "Position", InputActionType.Value, "Vector3", layout, position, fallback);
            AddBinding(map, name + "Rotation", InputActionType.Value, "Quaternion", layout, rotation, fallback);
            AddBinding(map, name + "Tracked", InputActionType.Button, "Button", layout, "isTracked", fallback);
        }

        private static void AddHaptic(InputActionMap map, string hand) => AddBinding(map, hand + "Haptic",
            InputActionType.PassThrough, "Haptic", TouchPlusLayout + "{" + hand + "Hand}", "haptic",
            TouchLayout + "{" + hand + "Hand}");

        private static void AddBinding(InputActionMap map, string name, InputActionType type, string control,
            string layout, string path, string fallback)
        {
            InputAction action = map.AddAction(name, type, layout + "/" + path, expectedControlLayout: control);
            if (fallback != null) action.AddBinding(fallback + "/" + path);
        }

        private static InputActionReference Reference(string name) => AssetDatabase.LoadAllAssetsAtPath(ActionsPath)
            .OfType<InputActionReference>().First(reference => reference.action.name == name);

        private static Fighter MakeFighter(string name, GameManager match, FighterSide side)
        {
            GameObject go = new GameObject(name);
            FighterBridge bridge = go.AddComponent<FighterBridge>();
            bridge.gameManager = match;
            bridge.side = side;
            Fighter fighter = go.AddComponent<Fighter>();
            fighter.matchBridge = bridge;
            return fighter;
        }

        private static HitBox MakeHitBox(string name, Transform parent, Vector3 position, Fighter fighter, HitZone zone,
            string layer, Material material)
        {
            Transform pivot = Child(name, parent, position);
            pivot.gameObject.layer = Layer(layer);
            bool head = zone == HitZone.Head;
            if (head) pivot.gameObject.AddComponent<SphereCollider>().radius = .14f;
            else
            {
                CapsuleCollider capsule = pivot.gameObject.AddComponent<CapsuleCollider>();
                capsule.radius = .19f;
                capsule.height = .60f;
            }
            pivot.GetComponent<Collider>().isTrigger = true;
            if (material != null)
                Primitive("Visual", head ? PrimitiveType.Sphere : PrimitiveType.Capsule, pivot, Vector3.zero,
                    head ? Vector3.one * .28f : new Vector3(.38f, .3f, .38f), material);
            HitBox box = pivot.gameObject.AddComponent<HitBox>();
            box.owner = fighter;
            box.zone = zone;
            return box;
        }

        private static Glove MakeGlove(string name, Transform parent, Vector3 position, FighterBridge owner,
            HandSide hand, string layer, string target, Material material)
        {
            Transform obj = Primitive(name, PrimitiveType.Sphere, parent, position, Vector3.one * .16f, material);
            obj.gameObject.layer = Layer(layer);
            Glove glove = obj.gameObject.AddComponent<Glove>();
            SphereCollider collider = obj.GetComponent<SphereCollider>();
            collider.isTrigger = true;
            Rigidbody body = obj.GetComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            glove.matchBridge = owner;
            glove.side = hand;
            glove.targetLayers = 1 << Layer(target);
            return glove;
        }

        private static PunchDetector MakePlayerGlove(Transform anchor, Transform space, Transform head, FighterBridge bridge,
            HandSide hand, Material material)
        {
            Glove glove = MakeGlove("Glove", anchor, Vector3.zero, bridge, hand, "PlayerGlove", "EnemyHitBox", material);
            glove.hapticAction = Reference(hand + "Haptic");
            PunchDetector detector = glove.gameObject.AddComponent<PunchDetector>();
            detector.glove = glove;
            detector.head = head;
            detector.trackingSpace = space;
            return detector;
        }

        private static int Layer(string name)
        {
            int layer = LayerMask.NameToLayer(name);
            if (layer < 0) throw new InvalidOperationException("Missing physics layer: " + name);
            return layer;
        }

        private static Transform Child(string name, Transform parent, Vector3 position)
        {
            Transform child = new GameObject(name).transform;
            child.SetParent(parent, false);
            child.localPosition = position;
            return child;
        }

        private static Transform Primitive(string name, PrimitiveType type, Transform parent, Vector3 position, Vector3 scale, Material material)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            go.GetComponent<Renderer>().sharedMaterial = material;
            return go.transform;
        }

        private static Material MakeMaterial(string name, Color color)
        {
            string folder = Root + "/Materials";
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder(Root, "Materials");
            string path = folder + "/" + name + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            material = new Material(Shader.Find("VRBoxing/Khoa/DemoColor")) { color = color, enableInstancing = true };
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static Transform MakeRing(Transform arena, Material floor, Material rope, Material corner)
        {
            Transform canvas = Primitive("Floor", PrimitiveType.Cube, arena, new Vector3(0, -.085f, .5f),
                new Vector3(5f, .16f, 5f), floor);
            for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
                Primitive("Corner", PrimitiveType.Cylinder, arena, new Vector3(x * 2.35f, .65f, .5f + z * 2.35f),
                    new Vector3(.12f, .7f, .12f), corner);
            for (int i = 0; i < 3; i++)
            {
                float y = .44f + i * .34f;
                Primitive("Far rope", PrimitiveType.Cube, arena, new Vector3(0, y, 2.85f), new Vector3(4.7f, .035f, .035f), rope);
                Primitive("Near rope", PrimitiveType.Cube, arena, new Vector3(0, y, -1.85f), new Vector3(4.7f, .035f, .035f), rope);
                Primitive("Left rope", PrimitiveType.Cube, arena, new Vector3(-2.35f, y, .5f), new Vector3(.035f, .035f, 4.7f), rope);
                Primitive("Right rope", PrimitiveType.Cube, arena, new Vector3(2.35f, y, .5f), new Vector3(.035f, .035f, 4.7f), rope);
            }
            for (int edge = -1; edge <= 1; edge += 2)
            {
                Primitive("Canvas sideline", PrimitiveType.Cube, arena, new Vector3(2.15f * edge, -.002f, .5f),
                    new Vector3(.018f, .006f, 4.3f), rope);
                Primitive("Canvas endline", PrimitiveType.Cube, arena, new Vector3(0f, -.002f, .5f + 2.15f * edge),
                    new Vector3(4.3f, .006f, .018f), rope);
            }
            return canvas;
        }
    }
}
