using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class AndroidCliBuilder
{
    public static void BuildReleaseApk()
    {
        EditorUserBuildSettings.buildAppBundle = false;
        string[] scenes = EditorBuildSettings.scenes
            .Where(s => s.enabled)
            .Select(s => s.path)
            .ToArray();

        string outputPath = @"C:\Users\ADMIN\Downloads\Do_An_Chuyen_Nganh\GameNoiTu2DMobile.apk";
        BuildPlayerOptions opts = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = outputPath,
            target = BuildTarget.Android,
            options = BuildOptions.None
        };

        BuildReport report = BuildPipeline.BuildPlayer(opts);
        BuildSummary summary = report.summary;
        Debug.Log($"[AndroidCliBuilder] Result={summary.result} Size={summary.totalSize} Errors={summary.totalErrors} Warnings={summary.totalWarnings}");

        if (summary.result != BuildResult.Succeeded)
            EditorApplication.Exit(1);
    }
}
