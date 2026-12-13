using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class FlowerAndroid
{
    public static void Build()
    {
        var args = Environment.GetCommandLineArgs();
        int key = Array.IndexOf(args, "-buildOutput");
        if (key < 0 || key + 1 >= args.Length || !args[key + 1].EndsWith(".apk", StringComparison.OrdinalIgnoreCase))
            throw new BuildFailedException("Expected -buildOutput path/to/FlowerSpatialDemo.apk");
        BuildApk(args[key + 1]);
    }

    public static void BuildApk(string output)
    {
        string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        if (scenes.Length != 1 || scenes[0] != "Assets/Scenes/FlowerDemo.unity" ||
            EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android || EditorUserBuildSettings.buildAppBundle)
            throw new BuildFailedException("Expected Android APK and only FlowerDemo enabled.");
        output = Path.GetFullPath(output);
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
            scenes = scenes, locationPathName = output, target = BuildTarget.Android,
            options = BuildOptions.Development
        });
        Debug.Log($"[Flower] {report.summary.result} {output} {report.summary.totalSize} bytes");
        if (report.summary.result != BuildResult.Succeeded)
            throw new BuildFailedException("Flower build failed. See Editor log.");
    }
}
