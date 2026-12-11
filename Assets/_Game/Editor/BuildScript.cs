using System;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>Makes the Android builds: a quick one for tests and the signed ones for the store.</summary>
public static class BuildScript
{
    public const string ReleaseApk = "Builds/LastSignal.apk";
    private const string ReleaseAab = "Builds/LastSignal.aab";

    /// <summary>Test build for a phone. It is signed with the debug key, so it is not for the store.</summary>
    [MenuItem("Tools/Last Signal/Build test APK")]
    public static void BuildTestApk()
    {
        bool built = Build("Builds/LastSignal-test.apk", false);
        if (Application.isBatchMode) EditorApplication.Exit(built ? 0 : 1);
    }

    /// <summary>The AAB is for Google Play, the APK is for installing on a phone by hand.</summary>
    public static void BuildSigned(string keyPath, string password)
    {
        PlayerSettings.Android.useCustomKeystore = true;
        PlayerSettings.Android.keystoreName = keyPath;
        PlayerSettings.Android.keystorePass = password;
        PlayerSettings.Android.keyaliasName = ReleaseWindow.Alias;
        PlayerSettings.Android.keyaliasPass = password;
        try
        {
            if (!Build(ReleaseAab, true) || !Build(ReleaseApk, false))
                throw new Exception("The build failed. Is the password correct? See the Console.");
        }
        finally
        {
            // The project settings are in Git: leave no path and no password there.
            PlayerSettings.Android.keystorePass = "";
            PlayerSettings.Android.keyaliasPass = "";
            PlayerSettings.Android.keystoreName = "";
            PlayerSettings.Android.keyaliasName = "";
            PlayerSettings.Android.useCustomKeystore = false;
            AssetDatabase.SaveAssets();
        }
    }

    private static bool Build(string path, bool bundle)
    {
        EditorUserBuildSettings.buildAppBundle = bundle;
        BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = EditorBuildSettingsScene.GetActiveSceneList(EditorBuildSettings.scenes),
            locationPathName = path,
            target = BuildTarget.Android,
        });
        EditorUserBuildSettings.buildAppBundle = false;
        Debug.Log($"BUILD DONE {path}: {report.summary.result}, errors: {report.summary.totalErrors}");
        return report.summary.result == BuildResult.Succeeded;
    }
}
