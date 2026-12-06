using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Створення деталей із префабів: клавіші 1–4, R – прибрати створені
public class PartSpawner : MonoBehaviour
{
    public GameObject[] prefabs;
    public Transform spawnPoint;
    public int maxSpawned = 25;

    readonly List<GameObject> spawned = new List<GameObject>();

    void Update()
    {
        var kb = Keyboard.current;
        if (kb == null) return;

        if (kb.digit1Key.wasPressedThisFrame) Spawn(0);
        if (kb.digit2Key.wasPressedThisFrame) Spawn(1);
        if (kb.digit3Key.wasPressedThisFrame) Spawn(2);
        if (kb.digit4Key.wasPressedThisFrame) Spawn(3);
        if (kb.rKey.wasPressedThisFrame) Clear();
    }

    public void Spawn(int index)
    {
        if (index < 0 || index >= prefabs.Length || !prefabs[index]) return;
        if (spawned.Count >= maxSpawned)
        {
            EventLog.Add("Досягнуто ліміт деталей, натисніть R", EventLog.Warn);
            return;
        }

        Vector2 offset = Random.insideUnitCircle * 0.12f;
        Vector3 pos = spawnPoint.position + new Vector3(offset.x, 0f, offset.y);
        Quaternion rot = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
        GameObject go = Instantiate(prefabs[index], pos, rot);
        spawned.Add(go);

        var part = go.GetComponent<PcPart>();
        EventLog.Add($"Створено з префаба: {(part ? part.displayName : go.name)}");
    }

    public void Clear()
    {
        foreach (var go in spawned)
            if (go) Destroy(go);
        spawned.Clear();
        EventLog.Add("Створені деталі прибрано");
    }
}
