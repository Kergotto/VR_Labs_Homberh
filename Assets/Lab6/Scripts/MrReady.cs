using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.XR;

// Очікування готовності XR-сесії: до її старту запити до якорів і сцени повертають помилку
public static class MrReady
{
    public static async Task WaitAsync(float minSeconds = 1f)
    {
        while (!XRSettings.isDeviceActive || !OVRPlugin.initialized || Time.timeSinceLevelLoad < minSeconds)
        {
            await Task.Yield();
            if (!Application.isPlaying) return;
        }
    }

    // Простір відстеження XR Origin (Camera Offset) – у ньому OpenXR повертає пози якорів
    public static Transform TrackingSpace
    {
        get
        {
            var cam = Camera.main;
            return cam ? cam.transform.parent : null;
        }
    }

    // У цьому запуску Play Mode passthrough хоча б раз ініціалізувався. Meta XR Simulator працює всередині
    // процесу редактора і після такої сесії не звільняє swapchain passthrough, тож наступна XR-сесія
    // у тому самому процесі не створюється – SimulatorRuntime перезапускає редактор перед новим Play
    public static bool PassthroughUsed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetState() => PassthroughUsed = false;

    public static string Short(System.Guid id) => id.ToString().Substring(0, 8);

    public static string Fmt(Vector3 v) => $"({v.x:0.00}; {v.y:0.00}; {v.z:0.00})";
}
