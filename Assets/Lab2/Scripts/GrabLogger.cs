using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

// Журнал захоплення (взято / відпущено / кинуто) і підсвітка деталі під променем контролера
[RequireComponent(typeof(XRGrabInteractable), typeof(PcPart))]
public class GrabLogger : MonoBehaviour
{
    public float throwSpeed = 1.2f;   // м/с, з якої відпускання вважається кидком
    public Color hoverTint = new Color(0.35f, 0.75f, 1f);
    public bool handTracking;          // ЛР4: у журналі вказується рука і спосіб захоплення (щипок)

    XRGrabInteractable grab;
    PcPart part;
    Rigidbody body;
    Renderer[] renderers;
    MaterialPropertyBlock block;
    int hovers;

    void Awake()
    {
        grab = GetComponent<XRGrabInteractable>();
        part = GetComponent<PcPart>();
        body = GetComponent<Rigidbody>();
        renderers = GetComponentsInChildren<Renderer>();
        block = new MaterialPropertyBlock();
    }

    void OnEnable()
    {
        grab.selectEntered.AddListener(OnGrab);
        grab.selectExited.AddListener(OnRelease);
        grab.hoverEntered.AddListener(OnHoverIn);
        grab.hoverExited.AddListener(OnHoverOut);
    }

    void OnDisable()
    {
        grab.selectEntered.RemoveListener(OnGrab);
        grab.selectExited.RemoveListener(OnRelease);
        grab.hoverEntered.RemoveListener(OnHoverIn);
        grab.hoverExited.RemoveListener(OnHoverOut);
    }

    void OnHoverIn(HoverEnterEventArgs args)
    {
        if (args.interactorObject is XRSocketInteractor) return;
        if (++hovers == 1) Highlight(true);
    }

    void OnHoverOut(HoverExitEventArgs args)
    {
        if (args.interactorObject is XRSocketInteractor) return;
        if (--hovers <= 0) { hovers = 0; Highlight(false); }
    }

    // Колір кожного матеріалу змішується з блакитним, поки на деталь наведено промінь або руку
    void Highlight(bool on)
    {
        foreach (var r in renderers)
        {
            if (!on) { r.SetPropertyBlock(null); continue; }
            var c = r.sharedMaterial && r.sharedMaterial.HasProperty("_BaseColor") ? r.sharedMaterial.GetColor("_BaseColor") : Color.gray;
            block.SetColor("_BaseColor", Color.Lerp(c, hoverTint, 0.5f));
            r.SetPropertyBlock(block);
        }
    }

    void OnGrab(SelectEnterEventArgs args)
    {
        if (args.interactorObject is XRSocketInteractor) return;
        EventLog.Add($"Взято: {part.displayName}{HowGrabbed(args.interactorObject)}", EventLog.Info);
    }

    string HowGrabbed(IXRSelectInteractor interactor)
    {
        if (!handTracking) return "";
        string hand = interactor.handedness == InteractorHandedness.Left ? "лівої" : "правої";
        bool far = interactor is NearFarInteractor nf && nf.selectionRegion.Value == NearFarInteractor.Region.Far;
        return $" – щипком {hand} руки ({(far ? "здалеку, променем" : "зблизька")})";
    }

    void OnRelease(SelectExitEventArgs args)
    {
        if (args.interactorObject is XRSocketInteractor || args.isCanceled) return;
        StartCoroutine(ReportRelease());
    }

    IEnumerator ReportRelease()
    {
        yield return new WaitForFixedUpdate();   // чекаємо, поки застосується швидкість кидка
        if (grab.isSelected) yield break;          // одразу потрапила в сокет
        float v = body.linearVelocity.magnitude;
        if (v > throwSpeed)
            EventLog.Add($"Кинуто: {part.displayName} ({v:0.0} м/с)", EventLog.Warn);
        else
            EventLog.Add($"Відпущено: {part.displayName}", EventLog.Info);
    }
}
