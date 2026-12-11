using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>Builds the configured Android XR player as a standalone APK from enabled build scenes.</summary>
public static class PlaytestApkBuilder
{
    public static void Build()
    {
        string outputPath = GetArgument("-buildOutput");
        BuildAtPath(outputPath);
    }

    public static void BuildAtPath(string outputPath)
    {
        if (string.IsNullOrWhiteSpace(outputPath))
            throw new InvalidOperationException("Unity build CLI did not provide -buildOutput.");
        if (!outputPath.EndsWith(".apk", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException($"Expected an APK output path, got '{outputPath}'.");

        string[] scenes = EditorBuildSettings.scenes
            .Where(scene => scene.enabled && !string.IsNullOrWhiteSpace(scene.path))
            .Select(scene => scene.path)
            .ToArray();
        if (scenes.Length == 0)
            throw new InvalidOperationException("No enabled scenes are configured in Build Settings.");

        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outputPath)));
        EditorUserBuildSettings.buildAppBundle = false;
        EditorUserBuildSettings.exportAsGoogleAndroidProject = false;
        EditorUserBuildSettings.development = false;

        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = outputPath,
            target = BuildTarget.Android,
            targetGroup = BuildTargetGroup.Android,
            options = BuildOptions.None
        });

        if (report.summary.result != BuildResult.Succeeded)
            throw new InvalidOperationException($"Android APK build ended with {report.summary.result}.");

        Debug.Log($"Playtest APK built: {Path.GetFullPath(outputPath)} ({report.summary.totalSize / (1024f * 1024f):F1} MiB)");
    }

    private static string GetArgument(string key)
    {
        var args = Environment.GetCommandLineArgs();
        for (int index = 0; index < args.Length - 1; index++)
            if (args[index] == key)
                return args[index + 1];
        return null;
    }
}
