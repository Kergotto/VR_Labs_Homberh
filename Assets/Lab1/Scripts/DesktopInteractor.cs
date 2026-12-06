using UnityEngine;
using UnityEngine.InputSystem;

// Взаємодія мишею у звичайному вікні Game:
// ЛКМ – штовхнути об'єкт, F – взяти/покласти, ЛКМ з об'єктом у руці – кинути, коліщатко – відстань
[RequireComponent(typeof(Camera))]
public class DesktopInteractor : MonoBehaviour
{
    [Tooltip("Швидкість, яку отримує легка деталь від поштовху, м/с")]
    public float pushSpeed = 1.8f;
    public float throwSpeed = 5f;
    public float maxDistance = 4f;
    public float maxPickMass = 5f;
    public LayerMask mask = ~0;

    Camera cam;
    Rigidbody held;
    float holdDistance;
    float savedDamping;

    void Awake() => cam = GetComponent<Camera>();

    void Update()
    {
        var kb = Keyboard.current;
        var mouse = Mouse.current;
        if (kb == null || mouse == null) return;

        Ray ray = cam.ScreenPointToRay(mouse.position.ReadValue());

        if (kb.fKey.wasPressedThisFrame)
        {
            if (held) Release(Vector3.zero, "покладено");
            else TryPick(ray);
        }

        if (held)
        {
            holdDistance = Mathf.Clamp(holdDistance + mouse.scroll.ReadValue().y * 0.001f, 0.35f, 2f);
            if (mouse.leftButton.wasPressedThisFrame)
                Release(ray.direction * throwSpeed, "кинуто");
        }
        else if (mouse.leftButton.wasPressedThisFrame && Physics.Raycast(ray, out RaycastHit hit, maxDistance, mask))
        {
            var rb = hit.rigidbody;
            if (rb && !rb.isKinematic)
            {
                // імпульс пропорційний масі (обмежений), тож легкі й важкі предмети рухаються правдоподібно
                float impulse = Mathf.Clamp(rb.mass * pushSpeed, 0.02f, 3f);
                rb.AddForceAtPosition(ray.direction * impulse, hit.point, ForceMode.Impulse);
                EventLog.Add($"Поштовх: {NameOf(rb)}");
            }
        }
    }

    void FixedUpdate()
    {
        if (!held || Mouse.current == null) return;
        // утримання через швидкість, а не телепорт – об'єкт не проходить крізь стіни
        Ray ray = cam.ScreenPointToRay(Mouse.current.position.ReadValue());
        Vector3 target = ray.origin + ray.direction * holdDistance;
        held.linearVelocity = (target - held.position) * 12f;
        held.angularVelocity *= 0.8f;
    }

    void TryPick(Ray ray)
    {
        if (!Physics.Raycast(ray, out RaycastHit hit, maxDistance, mask)) return;
        var rb = hit.rigidbody;
        if (!rb || rb.isKinematic || rb.mass > maxPickMass) return;

        held = rb;
        holdDistance = Mathf.Clamp(hit.distance, 0.35f, 2f);
        held.useGravity = false;
        savedDamping = held.angularDamping;
        held.angularDamping = 5f;
        EventLog.Add($"Взято: {NameOf(rb)}");
    }

    void Release(Vector3 velocity, string verb)
    {
        held.useGravity = true;
        held.angularDamping = savedDamping;
        held.linearVelocity = velocity;
        EventLog.Add($"{NameOf(held)}: {verb}");
        held = null;
    }

    static string NameOf(Rigidbody rb)
    {
        var part = rb.GetComponent<PcPart>();
        return part ? part.displayName : rb.name;
    }
}
