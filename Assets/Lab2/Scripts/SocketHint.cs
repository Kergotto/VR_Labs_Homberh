using UnityEngine;

// Підказка для snap-зони: повідомляє, якщо до слота піднесли деталь іншого типу
[RequireComponent(typeof(PartSocket))]
public class SocketHint : MonoBehaviour
{
    PartSocket socket;
    float nextHint;

    void Awake() => socket = GetComponent<PartSocket>();

    void OnTriggerEnter(Collider other)
    {
        if (!enabled) return;   // підказки вимкнено у формі ЛР3
        var part = other.GetComponentInParent<PcPart>();
        if (!part || socket.Accepts(part) || socket.Occupied || Time.time < nextHint) return;
        nextHint = Time.time + 2f;
        EventLog.Add($"{part.displayName} не підходить до слота «{socket.slotName}»", EventLog.Warn);
    }
}
