using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// One-time project setup, safe to re-run: URP, portrait phone settings, the main scene.
/// Run from the menu (Snack Jam > Project Setup) or headless:
///   Unity -batchmode -quit -projectPath unity/SnackJam -executeMethod ProjectSetup.Run
/// </summary>
public static class ProjectSetup
{
    const string Settings = "Assets/_Project/Settings";
    const string MainScene = "Assets/_Project/Scenes/Main.unity";

    [MenuItem("Snack Jam/Project Setup")]
    public static void Run()
    {
        // Render pipeline: URP asset + renderer, used for every quality level.
        var urpPath = $"{Settings}/SnackJamURP.asset";
        var urp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(urpPath);
        if (urp == null)
        {
            var renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
            AssetDatabase.CreateAsset(renderer, $"{Settings}/SnackJamRenderer.asset");
            urp = UniversalRenderPipelineAsset.Create(renderer);
            AssetDatabase.CreateAsset(urp, urpPath);
        }
        // A renderer made from script has no post-process data, which silently turns off bloom and grading.
        var rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>($"{Settings}/SnackJamRenderer.asset");
        if (rendererData.postProcessData == null)
        {
            rendererData.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>(
                "Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
            EditorUtility.SetDirty(rendererData);
        }
        GraphicsSettings.defaultRenderPipeline = urp;
        for (var i = 0; i < QualitySettings.names.Length; i++)
        {
            QualitySettings.SetQualityLevel(i, false);
            QualitySettings.renderPipeline = urp;
        }

        // Phone: portrait only.
        PlayerSettings.companyName = "Snack Jam";
        PlayerSettings.productName = "Snack Jam";
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
        PlayerSettings.allowedAutorotateToPortrait = true;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = false;
        PlayerSettings.allowedAutorotateToLandscapeRight = false;
        // Placeholder bundle id: change to your own reverse domain before any store upload.
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, "com.snackjam.game");
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.snackjam.game");

        // Main scene with a camera looking down at the lot, like the Blender board renders.
        if (!File.Exists(MainScene))
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var cam = Camera.main;
            cam.transform.SetPositionAndRotation(new Vector3(0, 11, -7.5f), Quaternion.Euler(56, 0, 0));
            cam.orthographic = true;
            cam.orthographicSize = 7.2f;
            cam.backgroundColor = new Color(0.23f, 0.21f, 0.31f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            EditorSceneManager.SaveScene(scene, MainScene);
        }
        // The level screen lives on one object in the main scene.
        var main = EditorSceneManager.OpenScene(MainScene, OpenSceneMode.Single);
        if (Object.FindFirstObjectByType<SnackJam.Game.SnackJamGame>() == null)
        {
            new GameObject("Game").AddComponent<SnackJam.Game.SnackJamGame>();
            EditorSceneManager.SaveScene(main);
        }
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(MainScene, true) };

        // Re-import the models so ModelLook's material fix-ups apply.
        AssetDatabase.ImportAsset("Assets/_Project/Resources/Models", ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);
        AssetDatabase.SaveAssets();
        Debug.Log("[ProjectSetup] done");
    }
}
