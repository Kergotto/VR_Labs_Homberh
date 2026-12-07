using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Перевірка відновлення якоря після перезапуску:
// «Перезапустити сцену» – сцена завантажується заново в тій самій XR-сесії (усі об'єкти створюються з нуля);
// «Перезапустити Play Mode» – вихід із Play і новий запуск (у редакторі через SimulatorRuntime, у збірці – як сцена)
public class PlayModeRestart : MonoBehaviour
{
    public const string ReplayKey = "VRLabs.ReplayAfterStop";
    public Button sceneButton;
    public Button playButton;

    void Start()
    {
        sceneButton.onClick.AddListener(ReloadScene);
        playButton.onClick.AddListener(RestartPlayMode);
    }

    void ReloadScene()
    {
        sceneButton.interactable = playButton.interactable = false;
        EventLog.Add("Перезапуск сцени…", EventLog.Warn);
        var scene = SceneManager.GetActiveScene();
#if UNITY_EDITOR
        // сцена може бути не додана до Build Settings – у редакторі завантажуємо за шляхом
        UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(scene.path,
            new LoadSceneParameters(LoadSceneMode.Single));
#else
        SceneManager.LoadScene(scene.buildIndex);
#endif
    }

    void RestartPlayMode()
    {
#if UNITY_EDITOR
        sceneButton.interactable = playButton.interactable = false;
        EventLog.Add("Перезапуск Play Mode…", EventLog.Warn);
        UnityEditor.EditorPrefs.SetBool(ReplayKey, true);
        UnityEditor.EditorApplication.isPlaying = false;
#else
        ReloadScene();
#endif
    }
}
