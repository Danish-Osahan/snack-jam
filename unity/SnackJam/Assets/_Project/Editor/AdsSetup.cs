using System;
using System.IO;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEngine;
#if UNITY_IOS
using UnityEditor.iOS.Xcode;
#endif

/// <summary>
/// Google Mobile Ads settings and the iOS tracking prompt's framework. BuildScript calls Ensure() before every build.
/// The app IDs are Google's test IDs; replace them with the real AdMob app IDs before release (docs/ads/README.md).
/// </summary>
public static class AdsSetup
{
    const string AssetPath = "Assets/GoogleMobileAds/Resources/GoogleMobileAdsSettings.asset";

    [MenuItem("Snack Jam/Ads settings")]
    public static void Ensure()
    {
        var s = AssetDatabase.LoadAssetAtPath<ScriptableObject>(AssetPath);
        if (s == null)
        {
            var type = Type.GetType("GoogleMobileAds.Editor.GoogleMobileAdsSettings, GoogleMobileAds.Editor");
            Directory.CreateDirectory(Path.GetDirectoryName(AssetPath));
            s = ScriptableObject.CreateInstance(type);
            AssetDatabase.CreateAsset(s, AssetPath);
        }
        var so = new SerializedObject(s);
        void Default(string key, string value)
        {
            var p = so.FindProperty(key);
            if (string.IsNullOrEmpty(p.stringValue)) p.stringValue = value;
        }
        Default("adMobIOSAppId", "ca-app-pub-3940256099942544~1458002511");
        Default("adMobAndroidAppId", "ca-app-pub-3940256099942544~3347511713");
        Default("userTrackingUsageDescription", "Lets ads in Snack Jam fit what you like. The game plays the same either way.");
        so.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssets();
    }

    [PostProcessBuild]
    static void LinkTracking(BuildTarget target, string path)
    {
#if UNITY_IOS
        if (target != BuildTarget.iOS) return;
        var file = PBXProject.GetPBXProjectPath(path);
        var project = new PBXProject();
        project.ReadFromFile(file);
        project.AddFrameworkToProject(project.GetUnityFrameworkTargetGuid(), "AppTrackingTransparency.framework", true);
        project.WriteToFile(file);
#endif
    }
}
