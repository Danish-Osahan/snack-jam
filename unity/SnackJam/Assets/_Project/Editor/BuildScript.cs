using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Headless builds. Output goes to unity/Builds/ (git-ignored).
///   Unity -batchmode -quit -projectPath unity/SnackJam -executeMethod BuildScript.IOSSimulator
///   Unity -batchmode -quit -projectPath unity/SnackJam -executeMethod BuildScript.IOSDevice
/// Each writes an Xcode project with CocoaPods (Google ads): open or build Unity-iPhone.xcworkspace, not the .xcodeproj.
/// </summary>
public static class BuildScript
{
    [MenuItem("Snack Jam/Build iOS (Simulator)")]
    public static void IOSSimulator() => IOS(true);

    [MenuItem("Snack Jam/Build iOS (Device)")]
    public static void IOSDevice() => IOS(false);

    static void IOS(bool simulator)
    {
        AdsSetup.Ensure();
        PlayerSettings.iOS.sdkVersion = simulator ? iOSSdkVersion.SimulatorSDK : iOSSdkVersion.DeviceSDK;
        PlayerSettings.iOS.targetOSVersionString = "15.0";
        PlayerSettings.iOS.appleEnableAutomaticSigning = true;
        var path = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Builds", simulator ? "iOS-Simulator" : "iOS-Device"));
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { "Assets/_Project/Scenes/Main.unity" },
            locationPathName = path,
            target = BuildTarget.iOS,
            options = BuildOptions.None,
        });
        Debug.Log($"[Build] {report.summary.result} {path} {report.summary.totalSize / 1e6:0.0} MB in {report.summary.totalTime}");
        if (Application.isBatchMode) EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
    }
}
