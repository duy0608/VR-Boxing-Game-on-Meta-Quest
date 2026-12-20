using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace VRBoxing.Khoa.Editor
{
    public static class KhoaProjectTools
    {
        private const string DemoPath = "Assets/VRBoxing/Khoa/Scenes/KhoaDemo.unity";

        [MenuItem("VR Boxing/Khoa/Open Demo Scene")]
        public static void OpenDemo()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(DemoPath);
        }

        [MenuItem("VR Boxing/Khoa/Add Match Systems To Current Scene")]
        public static void AddSystems()
        {
            if (Object.FindFirstObjectByType<GameManager>() != null)
            {
                EditorUtility.DisplayDialog("VR Boxing", "Scene đã có GameManager của Khoa.", "OK");
                return;
            }
            GameObject root = new GameObject("Khoa Match Systems");
            Undo.RegisterCreatedObjectUndo(root, "Add Khoa Match Systems");
            GameManager manager = Undo.AddComponent<GameManager>(root);
            UIManager ui = Undo.AddComponent<UIManager>(root);
            ui.gameManager = manager;
            ui.viewCamera = Camera.main;
            MatchAudio audio = Undo.AddComponent<MatchAudio>(root);
            audio.gameManager = manager;
            Selection.activeGameObject = root;
            EditorSceneManager.MarkSceneDirty(root.scene);
        }

        [MenuItem("VR Boxing/Khoa/Build Windows Demo")]
        public static void BuildWindows()
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64))
            {
                if (Application.isBatchMode)
                    throw new System.InvalidOperationException("Windows Build Support is unavailable.");
                EditorUtility.DisplayDialog("Thiếu công cụ build",
                    "Cài Windows Build Support cho Unity Editor trong Unity Hub rồi thử lại.", "OK");
                return;
            }
            string output = Path.GetFullPath("Builds/Windows/VRBoxing-Khoa.exe");
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = new[] { DemoPath },
                locationPathName = output,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result == BuildResult.Succeeded)
            {
                Debug.Log("Khoa demo built: " + output);
                if (!Application.isBatchMode) EditorUtility.RevealInFinder(output);
            }
            else throw new System.InvalidOperationException("Build failed: " + report.summary.result);
        }

        [MenuItem("VR Boxing/Khoa/Export Khoa Unity Package")]
        public static void ExportPackage()
        {
            string path = EditorUtility.SaveFilePanel("Xuất phần của Khoa", "", "Khoa-VR-Boxing", "unitypackage");
            if (string.IsNullOrEmpty(path)) return;
            AssetDatabase.ExportPackage("Assets/VRBoxing/Khoa", path, ExportPackageOptions.Recurse);
        }
    }
}
