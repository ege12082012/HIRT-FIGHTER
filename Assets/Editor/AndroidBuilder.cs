using System.IO;
using UnityEditor;
using UnityEngine;

namespace HirtAvcisi.Editor
{
    public static class AndroidBuilder
    {
        [MenuItem("Hirt Avcisi/Build Android APK")]
        public static void Build()
        {
            HirtAvcisiSceneBuilder.BuildScene();

            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, "com.hirtavcisi.oyun");
            EditorUserBuildSettings.buildAppBundle = false;

            Directory.CreateDirectory("Builds/Android");
            var report = BuildPipeline.BuildPlayer(
                new[] { "Assets/Scenes/MainArena.unity" },
                "Builds/Android/HirtAvcisi3D.apk",
                BuildTarget.Android,
                BuildOptions.None);

            if (report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded)
                EditorUtility.RevealInFinder("Builds/Android/HirtAvcisi3D.apk");
            else
                Debug.LogError("APK olusturulamadi, Console'daki hatalara bak.");
        }
    }
}
