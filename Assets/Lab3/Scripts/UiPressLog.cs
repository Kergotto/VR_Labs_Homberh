using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.UI;

// Журнал натискань на планшеті зі способом взаємодії: промінь (Ray) чи дотик (Poke)
public class UiPressLog : MonoBehaviour
{
    public Transform root;     // планшет
    public Transform ignore;   // клавіатура – окремі клавіші не логуємо

    XRUIInputModule module;

    void OnEnable()
    {
        module = FindAnyObjectByType<XRUIInputModule>();
        if (module) module.pointerClick += OnClick;
    }

    void OnDisable()
    {
        if (module) module.pointerClick -= OnClick;
    }

    void OnClick(GameObject go, PointerEventData data)
    {
        if (!go || !go.transform.IsChildOf(root) || (ignore && go.transform.IsChildOf(ignore))) return;
        var control = go.GetComponentInParent<Selectable>();
        if (!control) return;

        string label = control is TMP_InputField || control is Slider ? control.name : control.GetComponentInChildren<TMP_Text>()?.text ?? control.name;
        if (label.Length > 32) label = label.Substring(0, 30) + "…";
        string how = "миша";
        if (data is TrackedDeviceEventData tracked)
            how = tracked.interactor is XRPokeInteractor ? "дотиком (poke)" : "променем";
        EventLog.Add($"Планшет: «{label}» – {how}");
    }
}
