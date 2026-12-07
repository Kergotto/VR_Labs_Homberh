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

    // ЛР6: Meta XR Simulator завантажується в процес редактора і після сесії з passthrough не звільняє його
    // swapchain – наступна XR-сесія в тому самому процесі не створюється (vkCreateDevice / XR_ERROR_RUNTIME_FAILURE).
    // Тому новий Play після такої сесії виконується у свіжому процесі: редактор перезапускається і сам входить у Play
    const string NeedsRestartKey = "VRLabs.XrNeedsRestart";    // SessionState – лише для поточного процесу
    const string AutoPlayKey = "VRLabs.AutoPlayAfterRestart";  // EditorPrefs – переживає перезапуск

    static SimulatorRuntime()
    {
        Apply();
        // вікно привітання Meta XR SDK відкривається при кожному старті редактора й перекриває Game view
        EditorUserSettings.SetConfigValue("Welcome.ShowOnLaunch", "false");
        if (EditorPrefs.GetBool(AutoPlayKey, false))
        {
            EditorPrefs.SetBool(AutoPlayKey, false);
            PlayLater(3);
        }
        EditorApplication.playModeStateChanged += s =>
        {
            if (s == PlayModeStateChange.ExitingPlayMode && MrReady.PassthroughUsed)
                SessionState.SetBool(NeedsRestartKey, true);
            // кнопка «Перезапустити Play Mode» – після виходу з Play запускаємо його знову
            if (s == PlayModeStateChange.EnteredEditMode && EditorPrefs.GetBool(PlayModeRestart.ReplayKey, false))
            {
                EditorPrefs.SetBool(PlayModeRestart.ReplayKey, false);
                if (SessionState.GetBool(NeedsRestartKey, false)) RestartWhenIdle();
                else PlayLater(1.5);
            }
            if (s != PlayModeStateChange.ExitingEditMode) return;
            if (SessionState.GetBool(NeedsRestartKey, false))
            {
                EditorApplication.isPlaying = false;
                RestartWhenIdle();
                return;
            }
            Apply();
            StartFrontend();
        };
        // passthrough може запустити будь-який скрипт сцени, тому стежимо за самим станом OVRPlugin
        EditorApplication.update += () =>
        {
            if (EditorApplication.isPlaying && !SessionState.GetBool(NeedsRestartKey, false) &&
                (MrReady.PassthroughUsed || OVRManager.IsInsightPassthroughInitialized()))
                SessionState.SetBool(NeedsRestartKey, true);
        };
    }

    static void PlayLater(double seconds)
    {
        double at = EditorApplication.timeSinceStartup + seconds;
        void Tick()
        {
            if (EditorApplication.timeSinceStartup < at || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            EditorApplication.update -= Tick;
            EditorApplication.isPlaying = true;
        }
        EditorApplication.update += Tick;
    }

    // Збереження сцен і перезапуск неможливі, поки редактор ще переходить між режимами – чекаємо на кінець переходу
    static void RestartWhenIdle()
    {
        double at = EditorApplication.timeSinceStartup + 0.5;
        void Tick()
        {
            if (EditorApplication.timeSinceStartup < at || EditorApplication.isPlayingOrWillChangePlaymode ||
                EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            EditorApplication.update -= Tick;
            RestartEditorAndPlay();
        }
        EditorApplication.update += Tick;
    }

    [MenuItem("VR Labs/Перезапустити редактор і Play")]
    public static void RestartEditorAndPlay()
    {
        if (!UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        UnityEngine.Debug.LogWarning("Meta XR Simulator: після сесії з passthrough нова XR-сесія потребує свіжого процесу – перезапуск редактора і Play");
        EditorPrefs.SetBool(AutoPlayKey, true);
        EditorApplication.OpenProject(Directory.GetParent(UnityEngine.Application.dataPath).FullName);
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

    static string AsciiHome => Directory.Exists(@"D:\") ? @"D:\xrsim_home" : @"C:\xrsim_home";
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
            string home = AsciiHome;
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
