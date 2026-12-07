using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Плитка дашборду: назва датчика, значення, шкала з кольором стану; при втраті зв'язку дані тьмяніють
public class SensorTile : MonoBehaviour
{
    public TMP_Text title, value;
    public RectTransform barFill;
    public Image barImage;
    public CanvasGroup group;

    static readonly Color Ok = new Color(0.3f, 0.8f, 0.45f);
    static readonly Color Warn = new Color(1f, 0.72f, 0.2f);
    static readonly Color Crit = new Color(0.95f, 0.3f, 0.3f);

    float target, shown;

    public void Show(SensorDto s)
    {
        title.text = s.name;
        string num = s.max >= 1000 ? s.value.ToString("0") : s.value.ToString("0.0");   // оберти – цілим числом
        value.text = $"{num} <size=60%>{s.unit}</size>";
        target = Mathf.InverseLerp(s.min, s.max, s.value);
        if (barImage) barImage.color = s.state == "critical" ? Crit : s.state == "warning" ? Warn : Ok;
        SetStale(false);
    }

    public void SetStale(bool stale) => group.alpha = stale ? 0.4f : 1f;

    // Шкала плавно доїжджає до нового значення
    void Update()
    {
        if (!barFill) return;
        shown = Mathf.MoveTowards(shown, target, Time.unscaledDeltaTime * 1.5f);
        barFill.anchorMax = new Vector2(shown, 1f);
    }
}
