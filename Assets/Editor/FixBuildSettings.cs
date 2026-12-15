using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering.Universal;

public static class FixBuildSettings
{
    public static int Run()
    {
        // 1. Disable Screen Space Ambient Occlusion on Mobile_Renderer
        var mobileRenderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Assets/Settings/Mobile_Renderer.asset");
        if (mobileRenderer != null)
        {
            var ssaoFeature = mobileRenderer.rendererFeatures.Find(f => f.name.Contains("ScreenSpaceAmbientOcclusion") || f.name.Contains("SSAO"));
            if (ssaoFeature != null)
            {
                ssaoFeature.SetActive(false);
                EditorUtility.SetDirty(mobileRenderer);
                Debug.Log("Disabled SSAO on Mobile_Renderer");
            }
            else
            {
                Debug.Log("No SSAO feature found on Mobile_Renderer");
            }
        }

        // 2. Ensure Mobile_RPAsset is the active render pipeline by setting quality to Mobile
        QualitySettings.SetQualityLevel(0, true); // Mobile quality level
        Debug.Log("Set quality to Mobile (level 0)");

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes();
        
        Debug.Log("Build settings fixed successfully");
        return 1;
    }
}