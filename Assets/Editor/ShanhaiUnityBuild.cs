using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>命令行一键准备入口场景并构建 Windows 学习版。</summary>
public static class ShanhaiUnityBuild
{
    private const string ScenePath = "Assets/Scenes/Main.unity";

    public static void PrepareScene()
    {
        Directory.CreateDirectory("Assets/Scenes");
        if (!File.Exists(ScenePath))
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorSceneManager.SaveScene(scene, ScenePath);
        }
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    public static void BuildWindows()
    {
        BuildWindowsInternal(BuildOptions.Development);
    }

    public static void BuildWindowsRelease()
    {
        BuildWindowsInternal(BuildOptions.None);
    }

    private static void BuildWindowsInternal(BuildOptions buildOptions)
    {
        PrepareScene();
        PlayerSettings.defaultScreenWidth = 1280;
        PlayerSettings.defaultScreenHeight = 720;
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.resizableWindow = true;
        PlayerSettings.runInBackground = true;
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Standalone, ScriptingImplementation.Mono2x);

        string output = Path.GetFullPath(Path.Combine("Build", "ShanhaiUnity.exe"));
        Directory.CreateDirectory(Path.GetDirectoryName(output) ?? "Build");
        var options = new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = output,
            target = BuildTarget.StandaloneWindows64,
            options = buildOptions,
        };
        BuildReport report = BuildPipeline.BuildPlayer(options);
        BuildSummary summary = report.summary;
        Debug.Log($"[SHANHAI-BUILD] {summary.result} errors={summary.totalErrors} warnings={summary.totalWarnings} " +
                  $"size={summary.totalSize} output={output}");
        EditorApplication.Exit(summary.result == BuildResult.Succeeded ? 0 : 1);
    }
}
