using System.Collections.Generic;
using UnityEngine;

// Зона-тригер (антистатичний килимок): рахує деталі, що лежать на ній
[RequireComponent(typeof(Collider))]
public class InspectionZone : MonoBehaviour
{
    public string zoneName = "антистатичний килимок";
    public Renderer indicator;
    public Color idleColor = new Color(0.12f, 0.22f, 0.45f);
    public Color activeColor = new Color(0.15f, 0.55f, 0.25f);

    readonly HashSet<PcPart> inside = new HashSet<PcPart>();
    MaterialPropertyBlock block;

    void Awake()
    {
        GetComponent<Collider>().isTrigger = true;
        block = new MaterialPropertyBlock();
        UpdateIndicator();
    }

    void OnTriggerEnter(Collider other)
    {
        var part = other.GetComponentInParent<PcPart>();
        if (!part || !inside.Add(part)) return;
        part.SetHighlight(new Color(0.3f, 1f, 0.4f));
        EventLog.Add($"{part.displayName} покладено на {zoneName} (деталей: {inside.Count})", EventLog.Good);
        UpdateIndicator();
    }

    void OnTriggerExit(Collider other)
    {
        var part = other.GetComponentInParent<PcPart>();
        if (!part || !inside.Remove(part)) return;
        part.SetHighlight(null);
        EventLog.Add($"{part.displayName} знято з зони (деталей: {inside.Count})");
        UpdateIndicator();
    }

    void UpdateIndicator()
    {
        if (!indicator) return;
        block.SetColor("_BaseColor", inside.Count > 0 ? activeColor : idleColor);
        indicator.SetPropertyBlock(block);
    }
}
