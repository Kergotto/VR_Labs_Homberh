using UnityEditor;
using UnityEngine;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features.Interactions;

// Налаштування для ЛР4: пакет XR Hands, семпли рук і OpenXR-функції відстеження рук
public static class Lab4Setup
{
    [MenuItem("VR Labs/ЛР4 – налаштувати відстеження рук")]
    public static void Setup()
    {
        XrSetup.ImportSample("com.unity.xr.hands", "HandVisualizer");
        XrSetup.ImportSample("com.unity.xr.interaction.toolkit", "Hands Interaction Demo");
        ConfigureFeatures(BuildTargetGroup.Standalone);
        ConfigureFeatures(BuildTargetGroup.Android);
        AssetDatabase.SaveAssets();
        Debug.Log("ЛР4: відстеження рук налаштовано");
    }

    static void ConfigureFeatures(BuildTargetGroup group)
    {
        UnityEditor.XR.OpenXR.Features.FeatureHelpers.RefreshFeatures(group);
        var s = OpenXRSettings.GetSettingsForBuildTargetGroup(group);
        foreach (var f in s.GetFeatures())
        {
            // Hand Tracking Subsystem (XR_EXT_hand_tracking), Meta Hand Tracking Aim, Hand Interaction Profile
            string n = f.GetType().Name;
            if (n == "HandTracking" || n == "MetaHandTrackingAim" || n == "HandInteractionProfile")
                f.enabled = true;
            Debug.Log($"ЛР4 feature {group}: {n} = {f.enabled}");
        }
        EditorUtility.SetDirty(s);
    }
}
