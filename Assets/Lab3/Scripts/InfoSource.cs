using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

// Дані для спливаючої картки: показується при наведенні променя/руки, залишається, поки об'єкт виділено (взято)
[RequireComponent(typeof(XRBaseInteractable))]
public class InfoSource : MonoBehaviour
{
    public string title = "Об'єкт";
    [TextArea(3, 8)] public string specs;

    XRBaseInteractable interactable;
    Renderer[] renderers;
    int hovers;
    string state;

    void Awake()
    {
        interactable = GetComponent<XRBaseInteractable>();
        renderers = GetComponentsInChildren<Renderer>();
    }

    void OnEnable()
    {
        interactable.hoverEntered.AddListener(OnHoverIn);
        interactable.hoverExited.AddListener(OnHoverOut);
        interactable.selectEntered.AddListener(OnSelectIn);
        interactable.selectExited.AddListener(OnSelectOut);
    }

    void OnDisable()
    {
        interactable.hoverEntered.RemoveListener(OnHoverIn);
        interactable.hoverExited.RemoveListener(OnHoverOut);
        interactable.selectEntered.RemoveListener(OnSelectIn);
        interactable.selectExited.RemoveListener(OnSelectOut);
    }

    public string Body => state == null ? specs : $"{specs}\n<color=#7FD4FF>{state}</color>";

    // Межі всіх мешів – над ними розміщується картка
    public Bounds Bounds()
    {
        var b = new Bounds(transform.position, Vector3.zero);
        foreach (var r in renderers)
            if (r.enabled) b.Encapsulate(r.bounds);
        return b;
    }

    void OnHoverIn(HoverEnterEventArgs args)
    {
        if (args.interactorObject is XRSocketInteractor) return;
        hovers++;
        InfoCard.Instance?.Show(this);
    }

    void OnHoverOut(HoverExitEventArgs args)
    {
        if (args.interactorObject is XRSocketInteractor) return;
        hovers = Mathf.Max(0, hovers - 1);
        if (hovers == 0 && !HeldByHand()) InfoCard.Instance?.Hide(this);
    }

    void OnSelectIn(SelectEnterEventArgs args)
    {
        if (args.interactorObject is PartSocket socket)
            SetState($"Встановлено: {socket.slotName}");
        else
        {
            SetState("У руці");
            InfoCard.Instance?.Show(this);
        }
    }

    void OnSelectOut(SelectExitEventArgs args)
    {
        SetState(null);
        if (hovers == 0) InfoCard.Instance?.Hide(this);
    }

    bool HeldByHand()
    {
        foreach (var i in interactable.interactorsSelecting)
            if (i is not XRSocketInteractor) return true;
        return false;
    }

    void SetState(string s)
    {
        state = s;
        InfoCard.Instance?.Refresh(this);
    }
}
