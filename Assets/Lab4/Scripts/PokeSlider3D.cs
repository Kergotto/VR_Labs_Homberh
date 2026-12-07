using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

// Об'ємний слайдер: повзунок рухається вздовж напрямної за кінчиком вказівного пальця (poke),
// поки палець торкається напрямної. Локальна вісь X – напрямна, -Z – до користувача
public class PokeSlider3D : MonoBehaviour
{
    public string label = "Слайдер";
    public Transform knob;
    public Renderer knobRenderer;
    public float length = 0.2f;           // довжина напрямної, м
    public float halfHeight = 0.025f;     // допуск по вертикалі
    public float touchDepth = 0.02f;      // наскільки близько до напрямної має бути палець
    [Range(0, 1)] public float value = 0.5f;
    public UnityEvent<float> onValueChanged = new();

    XRPokeInteractor[] pokers;
    bool touching;
    float lastLogged = -1f;
    MaterialPropertyBlock block;

    void Start()
    {
        pokers = FindObjectsByType<XRPokeInteractor>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        Apply();
        onValueChanged.Invoke(value);
    }

    void Update()
    {
        bool now = false;
        foreach (var p in pokers)
        {
            if (!p || !p.isActiveAndEnabled) continue;
            // позиція кінчика пальця в координатах слайдера
            Vector3 tip = transform.InverseTransformPoint(p.GetAttachTransform(null).position);
            if (Mathf.Abs(tip.x) > length / 2 + 0.02f || Mathf.Abs(tip.y) > halfHeight || tip.z < -touchDepth || tip.z > 0.03f)
                continue;
            now = true;
            float v = Mathf.Clamp01(tip.x / length + 0.5f);
            if (!Mathf.Approximately(v, value))
            {
                value = v;
                Apply();
                onValueChanged.Invoke(value);
            }
            break;
        }
        if (now != touching)
        {
            touching = now;
            Highlight(touching);
            // у журнал – значення після того, як палець відпустив повзунок
            if (!touching && Mathf.Abs(value - lastLogged) > 0.01f)
            {
                lastLogged = value;
                EventLog.Add($"Слайдер «{label}»: {value * 100f:0}% – пальцем", EventLog.Info);
            }
        }
    }

    public void SetValue(float v)
    {
        value = Mathf.Clamp01(v);
        lastLogged = value;
        Apply();
        onValueChanged.Invoke(value);
    }

    void Apply()
    {
        if (knob) knob.localPosition = new Vector3((value - 0.5f) * length, 0f, knob.localPosition.z);
    }

    void Highlight(bool on)
    {
        if (!knobRenderer) return;
        block ??= new MaterialPropertyBlock();
        block.SetColor("_BaseColor", on ? new Color(0.35f, 0.75f, 1f) : new Color(0.85f, 0.85f, 0.88f));
        knobRenderer.SetPropertyBlock(block);
    }
}
