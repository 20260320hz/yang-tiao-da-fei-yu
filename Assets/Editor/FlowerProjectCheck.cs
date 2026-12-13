using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Unity.XR.CoreUtils.Editor;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.SceneManagement;

internal static class FlowerProjectCheck
{
    const string Request = "Logs/FlowerCheck.request";
    const string Report = "Logs/FlowerCheck.txt";

    [InitializeOnLoadMethod]
    static void CheckOnceOnRequest()
    {
        if (File.Exists(Request))
            EditorApplication.update += WaitForScene;
    }

    static void WaitForScene()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating ||
            string.IsNullOrEmpty(SceneManager.GetActiveScene().path)) return;
        EditorApplication.update -= WaitForScene;
        File.Delete(Request);
        Run();
    }

    [MenuItem("Tools/Flower/Check Android Project")]
    public static void Run()
    {
        var scene = SceneManager.GetActiveScene();
        var lines = new List<string> {
            "Unity " + Application.unityVersion,
            "Target " + EditorUserBuildSettings.activeBuildTarget,
            "App " + PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android),
            "Scene " + scene.path,
            "Roots " + string.Join(", ", scene.GetRootGameObjects().Select(go => go.name)),
            "Pipeline " + UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline,
            "Compilation failed " + EditorUtility.scriptCompilationFailed
        };
        try
        {
            // Core Utils 2.x exposes the Project Validation window's query internally.
            var flags = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static;
            var all = (Dictionary<BuildTargetGroup,List<BuildValidationRule>>)
                typeof(BuildValidator).GetProperty("PlatformRules", flags).GetValue(null);
            var android = all[BuildTargetGroup.Android];
            foreach (var group in android.GroupBy(r => r.Category))
                lines.Add($"Rules {group.Key}: {group.Count()}");
            var failures = new HashSet<BuildValidationRule>();
            typeof(BuildValidator).GetMethod("GetCurrentValidationIssues", flags)
                .Invoke(null, new object[]{failures, BuildTargetGroup.Android});
            foreach (var rule in failures)
                lines.Add((rule.Error ? "Required " : "Advice ") + rule.Category + " " + rule.Message);
            lines.Add("Android validation errors " + failures.Count(r => r.Error));
        }
        catch (Exception e) { lines.Add("Validation unavailable " + e.GetBaseException()); }
        Directory.CreateDirectory("Logs");
        File.WriteAllLines(Report, lines);
        Debug.Log("Flower project check saved to " + Report);
    }
}
