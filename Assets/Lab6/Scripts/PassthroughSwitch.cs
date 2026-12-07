using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Passthrough: відео реального оточення як шар під віртуальною сценою (OVRPassthroughLayer, underlay).
// Камера завжди очищає кадр прозорим кольором (альфа = 0), тож крізь порожні пікселі видно реальну кімнату.
// На шоломі passthrough вмикається зі стартом сцени. У редакторі (Meta XR Simulator) – вимкнений на старті:
// на ПК з GTX 1050 шар passthrough зупиняє оновлення в'юпорту симулятора, а саму кімнату показують площини Scene API
public class PassthroughSwitch : MonoBehaviour
{
    public Camera cam;
    public Toggle toggle;
    public Slider opacity;
    public TMP_Text status;
    public bool startOnInEditor;

    OVRPassthroughLayer layer;
    float nextRefresh;

    static bool InEditor => Application.isEditor;

    void Start()
    {
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0, 0, 0, 0);
        opacity.onValueChanged.AddListener(v => { if (layer) layer.textureOpacity = v; });
        bool on = !InEditor || startOnInEditor;
        toggle.SetIsOnWithoutNotify(on);
        toggle.onValueChanged.AddListener(Set);
        Apply(on);
    }

    public void Set(bool on)
    {
        Apply(on);
        if (!on) EventLog.Add("Passthrough вимкнено – видно лише віртуальні об'єкти");
        else if (InEditor) EventLog.Add("Passthrough увімкнено: у симуляторі на цьому ПК в'юпорт зупиниться", EventLog.Warn);
        else EventLog.Add("Passthrough увімкнено – змішана реальність");
    }

    void Apply(bool on)
    {
        var ovr = OVRManager.instance;
        if (!ovr) return;
        ovr.isInsightPassthroughEnabled = on;
        if (on && !layer)
        {
            layer = ovr.gameObject.AddComponent<OVRPassthroughLayer>();
            layer.textureOpacity = opacity.value;
        }
        if (layer) layer.hidden = !on;
    }

    void Update()
    {
        if (OVRManager.IsInsightPassthroughInitialized()) MrReady.PassthroughUsed = true;

        if (Time.unscaledTime < nextRefresh) return;
        nextRefresh = Time.unscaledTime + 0.5f;
        string state;
        if (!toggle.isOn)
            state = InEditor ? "<color=#FFC04D>вимкнено в симуляторі</color> (вмикається на шоломі)" : "вимкнено";
        else if (OVRManager.HasInsightPassthroughInitFailed()) state = "<color=#FF7070>помилка ініціалізації</color>";
        else if (!OVRManager.IsInsightPassthroughInitialized()) state = "<color=#FFC04D>ініціалізація…</color>";
        else state = "<color=#73E68C>працює</color>";
        var c = cam.backgroundColor;
        status.text = $"Стан: {state}   ·   фон камери RGBA({c.r:0.##}, {c.g:0.##}, {c.b:0.##}, {c.a:0})";
    }
}
