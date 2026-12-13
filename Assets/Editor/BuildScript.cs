using UnityEditor;
using System;
using System.Linq;

public static class BuildScript
{
    [MenuItem("Build/Build Windows")]
    public static void BuildWindows()
    {
        string[] scenes = EditorBuildSettings.scenes
            .Where(s => s.enabled)
            .Select(s => s.path)
            .ToArray();

        string buildPath = "Builds/Windows/HorrorSurvival.exe";
        Console.WriteLine($"[BuildScript] Starting Windows build to {buildPath} with scenes: {string.Join(", ", scenes)}");

        BuildPlayerOptions buildPlayerOptions = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = buildPath,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        };

        var report = BuildPipeline.BuildPlayer(buildPlayerOptions);
        if (report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded)
        {
            Console.WriteLine($"[BuildScript] Windows build succeeded! Size: {report.summary.totalSize} bytes");
        }
        else
        {
            Console.WriteLine($"[BuildScript] Windows build failed with {report.summary.totalErrors} errors");
            EditorApplication.Exit(1);
        }
    }

    [MenuItem("Build/Build WebGL")]
    public static void BuildWebGL()
    {
        string[] scenes = EditorBuildSettings.scenes
            .Where(s => s.enabled)
            .Select(s => s.path)
            .ToArray();

        string buildPath = "Builds/WebGL";
        Console.WriteLine($"[BuildScript] Starting WebGL build to {buildPath} with scenes: {string.Join(", ", scenes)}");

        BuildPlayerOptions buildPlayerOptions = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = buildPath,
            target = BuildTarget.WebGL,
            options = BuildOptions.None
        };

        var report = BuildPipeline.BuildPlayer(buildPlayerOptions);
        if (report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded)
        {
            Console.WriteLine($"[BuildScript] WebGL build succeeded! Size: {report.summary.totalSize} bytes");
        }
        else
        {
            Console.WriteLine($"[BuildScript] WebGL build failed with {report.summary.totalErrors} errors");
            EditorApplication.Exit(1);
        }
    }
}
