using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>Builds the Windows game used by Skrip/rerun.py, so changed rules can be tested with the same races.
/// Menu: Experiment > Build game. Command line: Unity.exe -batchmode -quit -projectPath . -executeMethod BuildGame.Build</summary>
public static class BuildGame
{
    [MenuItem("Experiment/Build game")]
    public static void Build()
    {
        string target = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Build", "Menu.exe"));
        var report = BuildPipeline.BuildPlayer(EditorBuildSettings.scenes, target, BuildTarget.StandaloneWindows64, BuildOptions.None);
        Debug.Log("Build " + report.summary.result + ": " + target);
        if (Application.isBatchMode) EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
    }

    [MenuItem("Experiment/Open experiment scene")]
    static void Open() => UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Experiment.unity");
}
