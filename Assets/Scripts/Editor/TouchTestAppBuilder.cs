using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Soroka.EditorTools
{
    /// <summary>Menu command that installs the touch test as its own app, next to the game.</summary>
    internal static class TouchTestAppBuilder
    {
        private const string TestAppId = "com.hadarbel.soroka.touchtest";
        private const string TestAppName = "SorokaRehabTest";
        private const string ApkPath = "Builds/SorokaRehabTest.apk";

        [MenuItem("Soroka/2. Build and run touch test on headset")]
        private static void BuildAndRun()
        {
            if (!File.Exists(TouchTestSceneBuilder.ScenePath))
            {
                EditorUtility.DisplayDialog("Soroka", "Create the touch test scene first (menu item 1).", "OK");
                return;
            }
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            {
                EditorUtility.DisplayDialog("Soroka", "Switch to Android first: File > Build Profiles > Android > Switch Platform.", "OK");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            string gameId = PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android);
            string gameName = PlayerSettings.productName;
            if (gameId == TestAppId)
            {
                EditorUtility.DisplayDialog("Soroka",
                    "The project still has the test app's name, from a build that stopped halfway. " +
                    "In GitHub Desktop, discard the change to ProjectSettings/ProjectSettings.asset, then try again.", "OK");
                return;
            }

            BuildReport report;
            try
            {
                PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, TestAppId);
                PlayerSettings.productName = TestAppName;

                Directory.CreateDirectory(Path.GetDirectoryName(ApkPath));
                report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { TouchTestSceneBuilder.ScenePath },
                    locationPathName = ApkPath,
                    target = BuildTarget.Android,
                    targetGroup = BuildTargetGroup.Android,
                    options = BuildOptions.AutoRunPlayer
                });
            }
            finally
            {
                PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, gameId);
                PlayerSettings.productName = gameName;
                AssetDatabase.SaveAssets();
            }

            bool ok = report.summary.result == BuildResult.Succeeded;
            EditorUtility.DisplayDialog("Soroka", ok
                ? $"The test app was built. On the headset it is called {TestAppName}.\n\n" +
                  "To hear its sounds, quit it and open it again from the headset's app library."
                : "The test app was not built. The red lines in the Console say why.", "OK");
        }
    }
}
