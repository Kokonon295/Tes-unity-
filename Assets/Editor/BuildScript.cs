using System.IO;
using UnityEditor;
using UnityEngine;

public static class BuildScript
{
    public static void BuildAndroid()
    {
        string outDir = Path.Combine(Directory.GetCurrentDirectory(), "build", "Android");
        Directory.CreateDirectory(outDir);
        string apk = Path.Combine(outDir, "TesUnity.apk");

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
