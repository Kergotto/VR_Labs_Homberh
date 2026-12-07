using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Filtering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

// Об'ємна кнопка або тумблер, що натискається вказівним пальцем (poke): ковпачок рухається за пальцем,
// подія спрацьовує, коли палець дотиснув кнопку до упору (XRPokeFilter)
[RequireComponent(typeof(XRSimpleInteractable), typeof(XRPokeFilter))]
public class PokeButton3D : MonoBehaviour
{
    public string label = "Кнопка";
    public Transform cap;                 // рухома частина
    public float travel = 0.012f;         // хід кнопки, м
    public bool toggle;                   // true – тумблер з фіксацією стану
    public bool isOn;
    public Renderer led;                  // індикатор стану тумблера
    public Transform lever;               // важіль тумблера (нахиляється)

    public UnityEvent onPressed = new();
    public UnityEvent<bool> onToggled = new();

    static readonly Color LedOn = new Color(0.3f, 1f, 0.4f), LedOff = new Color(0.25f, 0.05f, 0.05f);
    XRSimpleInteractable interactable;
    XRPokeFilter filter;
    MaterialPropertyBlock block;

    void Awake()
    {
        interactable = GetComponent<XRSimpleInteractable>();
        filter = GetComponent<XRPokeFilter>();
        interactable.selectEntered.AddListener(OnSelect);
        ShowState();
    }

    void OnSelect(SelectEnterEventArgs args)
    {
        // кнопку можна натиснути лише пальцем, не променем
        if (args.interactorObject is not XRPokeInteractor) return;
        string hand = args.interactorObject.handedness == InteractorHandedness.Left ? "лівою" : "правою";
        if (toggle)
        {
            isOn = !isOn;
            ShowState();
            EventLog.Add($"Тумблер «{label}»: {(isOn ? "увімкнено" : "вимкнено")} – пальцем {hand} руки", EventLog.Info);
            onToggled.Invoke(isOn);
        }
        else
        {
            EventLog.Add($"Натиснуто «{label}» – пальцем {hand} руки", EventLog.Info);
            onPressed.Invoke();
        }
    }

    public void SetState(bool on)
    {
        isOn = on;
        ShowState();
        onToggled.Invoke(on);
    }

    void ShowState()
    {
        if (led)
        {
            block ??= new MaterialPropertyBlock();
            var c = isOn ? LedOn : LedOff;
            block.SetColor("_BaseColor", c);
            block.SetColor("_EmissionColor", isOn ? c * 2f : Color.black);
            led.SetPropertyBlock(block);
        }
        if (lever) lever.localRotation = Quaternion.Euler(isOn ? -25f : 25f, 0f, 0f);
    }

    // Ковпачок слідує за глибиною натискання (0 – вільна, 1 – до упору)
    void Update()
    {
        if (!cap) return;
        var data = filter.pokeStateData?.Value ?? default;
        float depth = data.target == transform ? data.interactionStrength : 0f;
        var p = cap.localPosition;
        p.z = Mathf.Lerp(-travel, 0f, depth);
        cap.localPosition = p;
    }
}
