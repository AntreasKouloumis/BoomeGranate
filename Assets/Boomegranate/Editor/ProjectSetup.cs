using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Boomegranate
{
    /// <summary>
    /// Runs once, when the project has no scene yet: creates the scene and sets the player options
    /// for a portrait phone game. Also adds the Boomegranate menu.
    /// </summary>
    [InitializeOnLoad]
    public static class ProjectSetup
    {
        const string ScenePath = "Assets/Boomegranate/Main.unity", Apk = "Builds/Boomegranate.apk", Id = "com.boomegranate.game";

        static ProjectSetup()
        {
            if (!File.Exists(ScenePath)) EditorApplication.delayCall += Apply;
        }

        static void Apply()
        {
            if (File.Exists(ScenePath) || EditorApplication.isPlayingOrWillChangePlaymode) return;

            PlayerSettings.companyName = "Boomegranate";
            PlayerSettings.productName = "Boomegranate";
            PlayerSettings.bundleVersion = "0.1.2";
            PlayerSettings.Android.bundleVersionCode = 3;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, Id);
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, Id);
            // 64-bit needs IL2CPP, and current Android phones run only 64-bit apps.
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Boomegranate/Resources/Boomegranate/Art/icon.png");
            if (icon) PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);

            // The game builds its whole interface in code, so the scene stays empty.
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Boomegranate/Build and Run on Phone")]
        static void BuildAndRun() { Build(BuildOptions.AutoRunPlayer); }

        [MenuItem("Boomegranate/Build APK Only")]
        static void BuildOnly() { Build(BuildOptions.ShowBuiltPlayer); }

        /// <summary>Called by Controls/Build.ps1, which reads the exit code.</summary>
        public static void BuildFromControls() { EditorApplication.Exit(Build(BuildOptions.None) ? 0 : 1); }

        static bool Build(BuildOptions options)
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
            {
                if (!Application.isBatchMode) EditorUtility.DisplayDialog("Boomegranate", "Android Build Support is not installed for this Unity version.\n\n" +
                    "Unity Hub > Installs > gear icon on this version > Add modules > tick Android Build Support with both items under it > Install.", "OK");
                return false;
            }
            Apply();
            Directory.CreateDirectory("Builds");
            EditorUserBuildSettings.buildAppBundle = false;
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = Apk,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = options
            });
            if (report.summary.result != BuildResult.Succeeded) return false;
            Debug.Log("Boomegranate: APK saved to " + Path.GetFullPath(Apk));
            return true;
        }
    }
}
