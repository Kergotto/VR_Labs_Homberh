using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

// Snap-зона (Socket Interactor) для деталі певного типу: приймає лише свою деталь, підсвічує стан слота
public class PartSocket : XRSocketInteractor
{
    [Header("Слот")]
    public PcPart.PartType accepts;
    public string slotName = "слот";
    public Renderer indicator;

    static readonly Color EmptyColor = new Color(1f, 0.7f, 0.15f);
    static readonly Color FilledColor = new Color(0.25f, 1f, 0.35f);
    MaterialPropertyBlock block;

    public bool Occupied => hasSelection;

    protected override void Start()
    {
        base.Start();
        SetIndicator(EmptyColor);
    }

    public bool Accepts(Component c)
    {
        var part = c ? c.GetComponentInParent<PcPart>() : null;
        return part && part.type == accepts;
    }

    public override bool CanHover(IXRHoverInteractable interactable) =>
        base.CanHover(interactable) && Accepts(interactable as Component);

    public override bool CanSelect(IXRSelectInteractable interactable) =>
        base.CanSelect(interactable) && Accepts(interactable as Component);

    protected override void OnSelectEntered(SelectEnterEventArgs args)
    {
        base.OnSelectEntered(args);
        var part = args.interactableObject.transform.GetComponent<PcPart>();
        EventLog.Add($"Встановлено: {part.displayName} → {slotName}", EventLog.Good);
        SetIndicator(FilledColor);
    }

    protected override void OnSelectExited(SelectExitEventArgs args)
    {
        base.OnSelectExited(args);
        var part = args.interactableObject.transform.GetComponent<PcPart>();
        if (part && !args.isCanceled) EventLog.Add($"Знято зі слота «{slotName}»: {part.displayName}", EventLog.Info);
        SetIndicator(EmptyColor);
    }

    void SetIndicator(Color c)
    {
        if (!indicator) return;
        block ??= new MaterialPropertyBlock();
        block.SetColor("_BaseColor", c);
        block.SetColor("_EmissionColor", c * 1.5f);
        indicator.SetPropertyBlock(block);
    }
}
