using System.Linq;
using UnityEditor;
using UnityEditor.PackageManager.UI;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features.Interactions;
using UnityEngine.XR.OpenXR.Features.MetaQuestSupport;

// Налаштування XR для ЛР2+: OpenXR для ПК (симулятор) та Android (Quest), профіль контролерів Touch, Starter Assets XRI
public static class XrSetup
{
    [MenuItem("VR Labs/ЛР2 – налаштувати XR")]
    public static void Setup()
    {
        Lab1Builder.Setup();
        ImportSample("com.unity.xr.interaction.toolkit", "Starter Assets");
        ConfigureLoader(BuildTargetGroup.Standalone);
        ConfigureLoader(BuildTargetGroup.Android);
        ConfigureFeatures(BuildTargetGroup.Standalone);
        ConfigureFeatures(BuildTargetGroup.Android);
        RunInBackground();
        AssetDatabase.SaveAssets();
        Debug.Log("ЛР2: XR налаштовано");
    }

    // Сцена не призупиняється, коли фокус у вікні симулятора
    public static void RunInBackground() => PlayerSettings.runInBackground = true;

    public static void ImportSample(string package, string name)
    {
        var s = Sample.FindByPackage(package, null).First(x => x.displayName == name);
        if (!s.isImported)
            s.Import(Sample.ImportOptions.OverridePreviousImports | Sample.ImportOptions.HideImportWindow);
        Debug.Log($"Sample {name}: {s.importPath}");
    }

    static void ConfigureLoader(BuildTargetGroup group)
    {
        if (!EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.k_SettingsKey, out XRGeneralSettingsPerBuildTarget perTarget))
        {
            BuildKit.EnsureFolder("Assets/XR");
            perTarget = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
            AssetDatabase.CreateAsset(perTarget, "Assets/XR/XRGeneralSettingsPerBuildTarget.asset");
            EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey, perTarget, true);
        }
        if (!perTarget.HasSettingsForBuildTarget(group)) perTarget.CreateDefaultSettingsForBuildTarget(group);
        if (!perTarget.HasManagerSettingsForBuildTarget(group)) perTarget.CreateDefaultManagerSettingsForBuildTarget(group);
        var settings = perTarget.SettingsForBuildTarget(group);
        settings.InitManagerOnStart = true;
        XRPackageMetadataStore.AssignLoader(settings.Manager, typeof(OpenXRLoader).FullName, group);
        EditorUtility.SetDirty(perTarget);
    }

    static void ConfigureFeatures(BuildTargetGroup group)
    {
        UnityEditor.XR.OpenXR.Features.FeatureHelpers.RefreshFeatures(group);
        var s = OpenXRSettings.GetSettingsForBuildTargetGroup(group);
        if (s == null) { Debug.LogError("OpenXR settings missing for " + group); return; }
        var touch = s.GetFeature<OculusTouchControllerProfile>();
        if (touch) touch.enabled = true;
        if (group == BuildTargetGroup.Android)
        {
            var quest = s.GetFeature<MetaQuestFeature>();
            if (quest) quest.enabled = true;
        }
        EditorUtility.SetDirty(s);
    }
}
