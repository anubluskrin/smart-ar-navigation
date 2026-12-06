using System;
using System.IO;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class BuildKosMvp
{
    const string ScenePath = "Assets/Scenes/KosDemo.unity";
    const string OutputPath = "Build/SmartARNavigation-KosMVP.apk";

    [MenuItem("Smart AR/Build Android MVP APK")]
    public static void Build()
    {
        if (!File.Exists(ScenePath))
            KosMvpSetup.CreateScene();

        string androidPlayerRoot = Path.Combine(
            Path.GetDirectoryName(EditorApplication.applicationContentsPath) ?? "",
            "Data", "PlaybackEngines", "AndroidPlayer");
        if (!Directory.Exists(androidPlayerRoot))
            androidPlayerRoot = Path.Combine(EditorApplication.applicationContentsPath, "PlaybackEngines", "AndroidPlayer");

        string jdkPath = Path.Combine(androidPlayerRoot, "OpenJDK");
        string sdkPath = Path.Combine(androidPlayerRoot, "SDK");
        string ndkPath = Path.Combine(androidPlayerRoot, "NDK", "android-ndk-r27c");
        if (!Directory.Exists(ndkPath))
            ndkPath = Path.Combine(androidPlayerRoot, "NDK");

        if (Directory.Exists(jdkPath))
            AndroidExternalToolsSettings.jdkRootPath = jdkPath;
        if (Directory.Exists(sdkPath))
            AndroidExternalToolsSettings.sdkRootPath = sdkPath;
        if (Directory.Exists(ndkPath))
            AndroidExternalToolsSettings.ndkRootPath = ndkPath;

        EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);

        string appId = PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android);
        if (string.IsNullOrWhiteSpace(appId) || appId.StartsWith("com.UnityTechnologies") ||
            appId.StartsWith("com.unity.template."))
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.smartar.navigation.kosmvp");

        PlayerSettings.companyName = "Smart AR";
        PlayerSettings.productName = "Smart AR Navigation";
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        if ((int)PlayerSettings.Android.minSdkVersion < 26)
            PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)26;
        EditorUserBuildSettings.buildAppBundle = false;

        string dir = Path.GetDirectoryName(OutputPath);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);

        var options = new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = OutputPath,
            target = BuildTarget.Android,
            options = BuildOptions.None
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result != BuildResult.Succeeded)
            throw new Exception("Build APK gagal: " + report.summary.result + ", errors: " + report.summary.totalErrors);

        Debug.Log("[Smart AR] APK selesai: " + report.summary.outputPath + " (" + (report.summary.totalSize / (1024 * 1024)) + " MB)");
    }

    public static void BuildBatch()
    {
        try
        {
            Build();
            EditorApplication.Exit(0);
        }
        catch (Exception ex)
        {
            Debug.LogException(ex);
            EditorApplication.Exit(1);
        }
    }
}
