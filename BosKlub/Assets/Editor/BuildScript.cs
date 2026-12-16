using System.IO;
using UnityEditor;
using UnityEngine;

public static class BuildScript
{
    public static void BuildAndroid()
    {
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.rian.bosklub");
        PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Android, new Texture2D[0]);
        PlayerSettings.bundleVersion = "1.0.0";

        string projectRoot = Directory.GetParent(Application.dataPath).FullName;
        string outDir = Path.Combine(projectRoot, "build", "Android");
        Directory.CreateDirectory(outDir);
        string apk = Path.Combine(outDir, "BosKlub.apk");

        var options = new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Scenes/Main.unity" },
            locationPathName = apk,
            target = BuildTarget.Android,
            options = BuildOptions.None
        };

        var report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
        {
            Debug.LogError("Build gagal: " + report.summary.result);
            EditorApplication.Exit(1);
        }
        Debug.Log("Build sukses: " + apk);
    }
}
