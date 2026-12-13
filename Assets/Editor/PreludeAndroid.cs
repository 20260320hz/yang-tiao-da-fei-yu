using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class PreludeAndroid
{
    public static void Build()
    {
        var args = Environment.GetCommandLineArgs();
        int key = Array.IndexOf(args, "-buildOutput");
        if (key < 0 || key + 1 >= args.Length || !args[key + 1].EndsWith(".apk", StringComparison.OrdinalIgnoreCase))
            throw new BuildFailedException("Expected -buildOutput path/to/ReefSpatialDemo.apk");
        BuildApk(args[key + 1]);
    }

    public static void BuildApk(string output)
    {
        string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        if (scenes.Length != 1 || scenes[0] != "Assets/Scenes/FirstLight.unity" ||
            EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android || EditorUserBuildSettings.buildAppBundle)
            throw new BuildFailedException("Expected Android APK and only FirstLight enabled.");
        output = Path.GetFullPath(output);
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        bool practice = Array.IndexOf(Environment.GetCommandLineArgs(), "-practiceReef") >= 0;
        Debug.Log("[Prelude] Isolated practice = " + practice);
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
            scenes = scenes, locationPathName = output, target = BuildTarget.Android,
            extraScriptingDefines = practice ? new[] { "LUMA_PRACTICE" } : Array.Empty<string>(),
            options = BuildOptions.Development
        });
        Debug.Log($"[Prelude] {report.summary.result} {output} {report.summary.totalSize} bytes");
        if (report.summary.result != BuildResult.Succeeded)
            throw new BuildFailedException("Reef build failed. See Editor log.");
    }
}
