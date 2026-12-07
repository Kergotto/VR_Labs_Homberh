using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using UnityEditor;

// Вибір Meta XR Simulator як OpenXR-середовища для Play Mode (без зміни системних налаштувань Windows)
[InitializeOnLoad]
public static class SimulatorRuntime
{
    const string PrefKey = "VRLabs.UseMetaSimulator";
    const string MenuPath = "VR Labs/Запуск у Meta XR Simulator";

    static SimulatorRuntime()
    {
        Apply();
        EditorApplication.playModeStateChanged += s =>
        {
            if (s != PlayModeStateChange.ExitingEditMode) return;
            Apply();
            StartFrontend();
        };
    }

    public static bool Enabled
    {
        get => EditorPrefs.GetBool(PrefKey, true);
        set { EditorPrefs.SetBool(PrefKey, value); Apply(); }
    }

    // Найновіша встановлена версія симулятора
    public static string JsonPath()
    {
        string root = @"C:\Program Files\MetaXRSimulator";
        if (!Directory.Exists(root)) return null;
        return Directory.GetFiles(root, "meta_openxr_simulator.json", SearchOption.AllDirectories)
            .OrderByDescending(p => p).FirstOrDefault();
    }

    static void Apply()
    {
        string json = Enabled ? JsonPath() : null;
        // ті самі змінні, що використовує перемикач «Play Mode OpenXR Runtime» пакета OpenXR (варіант Other)
        Environment.SetEnvironmentVariable("OTHER_XR_RUNTIME_JSON", json ?? "");
        Environment.SetEnvironmentVariable("XR_SELECTED_RUNTIME_JSON", json ?? "");
        Environment.SetEnvironmentVariable("XR_RUNTIME_JSON", json ?? "");
        var selector = Type.GetType("UnityEditor.XR.OpenXR.OpenXRRuntimeSelector, Unity.XR.OpenXR.Editor");
        selector?.GetMethod("RefreshRuntimeDetectorList", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)
            ?.Invoke(null, null);
    }

    // Вікно симулятора (MetaXRSimulator.exe) падає, якщо шлях профілю Windows містить кирилицю,
    // тому запускаємо його заздалегідь з ASCII-профілем лише для цього процесу
    public static void StartFrontend()
    {
        string json = Enabled ? JsonPath() : null;
        if (json == null || Process.GetProcessesByName("MetaXRSimulator").Length > 0) return;
        string dir = Path.GetDirectoryName(json);
        var psi = new ProcessStartInfo(Path.Combine(dir, "MetaXRSimulator.exe"))
        {
            UseShellExecute = false,
            WorkingDirectory = dir
        };
        string profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (profile.Any(c => c > 127))
        {
            string home = Directory.Exists(@"D:\") ? @"D:\xrsim_home" : @"C:\xrsim_home";
            string p = Path.Combine(home, "Profile");
            var env = psi.EnvironmentVariables;
            env["USERPROFILE"] = p;
            env["HOMEDRIVE"] = p.Substring(0, 2);
            env["HOMEPATH"] = p.Substring(2);
            env["APPDATA"] = Path.Combine(home, "Roaming");
            env["LOCALAPPDATA"] = Path.Combine(home, "Local");
            env["TEMP"] = env["TMP"] = Path.Combine(home, "Temp");
            foreach (var d in new[] { "Profile", "Roaming", "Local", "Temp" })
                Directory.CreateDirectory(Path.Combine(home, d));
        }
        Process.Start(psi);
        UnityEngine.Debug.Log("Meta XR Simulator: вікно симулятора запущено");
    }

    [MenuItem("VR Labs/Відкрити вікно Meta XR Simulator")]
    static void StartFrontendMenu() => StartFrontend();

    [MenuItem(MenuPath)]
    static void Toggle() => Enabled = !Enabled;

    [MenuItem(MenuPath, true)]
    static bool ToggleValidate()
    {
        Menu.SetChecked(MenuPath, Enabled);
        return true;
    }
}
