using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// Тестовий стенд: перевірка зібраного вузла, повернення деталей на полицю, підсвітка і вентилятор (керуються з пульта)
public class StandController : MonoBehaviour
{
    public PartSocket[] sockets;
    public XRGrabInteractable[] parts;
    public Renderer statusLed;
    public TMP_Text statusText;
    public Renderer[] rgb;
    public Transform fan;
    public TMP_Text fanText;

    bool rgbOn, fanOn;
    float fanSpeed = 0.5f, hue;
    readonly List<Pose> startPoses = new();
    MaterialPropertyBlock block;

    void Start()
    {
        block = new MaterialPropertyBlock();
        foreach (var p in parts) startPoses.Add(new Pose(p.transform.position, p.transform.rotation));
        foreach (var s in sockets)
        {
            s.selectEntered.AddListener(_ => OnSocketChanged());
            s.selectExited.AddListener(_ => OnSocketChanged());
        }
        SetRgb(false);
        SetStatus(new Color(0.3f, 0.3f, 0.3f), "Встановіть процесор і 2 модулі пам'яті");
    }

    void OnSocketChanged()
    {
        int n = sockets.Count(s => s.Occupied);
        SetStatus(new Color(1f, 0.7f, 0.15f), $"Встановлено {n} з {sockets.Length}");
    }

    // Кнопка «Перевірити»: усі слоти зайняті – вузол зібрано
    public void Check()
    {
        var empty = sockets.Where(s => !s.Occupied).Select(s => s.slotName).ToArray();
        if (empty.Length == 0)
        {
            SetStatus(new Color(0.25f, 1f, 0.35f), "Вузол зібрано правильно");
            EventLog.Add("Перевірка: вузол зібрано правильно (процесор + 2 × DDR5)", EventLog.Good);
        }
        else
        {
            SetStatus(new Color(1f, 0.3f, 0.3f), "Не встановлено: " + string.Join(", ", empty));
            EventLog.Add("Перевірка: не встановлено – " + string.Join(", ", empty), EventLog.Bad);
        }
    }

    // Кнопка «Розібрати»: зняти всі деталі зі слотів і повернути на полицю
    public void ResetParts() => StartCoroutine(ResetRoutine());

    IEnumerator ResetRoutine()
    {
        var manager = FindFirstObjectByType<XRInteractionManager>();
        foreach (var s in sockets) s.socketActive = false;   // щоб слот одразу не підхопив деталь знову
        for (int i = 0; i < parts.Length; i++)
        {
            var g = parts[i];
            if (g.isSelected) manager.CancelInteractableSelection((IXRSelectInteractable)g);
            var rb = g.GetComponent<Rigidbody>();
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.position = startPoses[i].position;
            rb.rotation = startPoses[i].rotation;
            g.transform.SetPositionAndRotation(startPoses[i].position, startPoses[i].rotation);
        }
        yield return new WaitForSeconds(0.3f);
        foreach (var s in sockets) s.socketActive = true;
        SetStatus(new Color(0.3f, 0.3f, 0.3f), "Деталі повернуто на полицю");
        EventLog.Add("Вузол розібрано: деталі на полиці", EventLog.Info);
    }

    public void SetRgb(bool on)
    {
        rgbOn = on;
        if (!on) Paint(rgb, new Color(0.08f, 0.08f, 0.1f), Color.black);
    }

    public void SetFan(bool on) => fanOn = on;

    public void SetFanSpeed(float v)
    {
        fanSpeed = v;
        if (fanText) fanText.text = $"{v * 100f:0}%";
    }

    void Update()
    {
        if (fan && fanOn) fan.Rotate(0f, 0f, fanSpeed * 1440f * Time.deltaTime, Space.Self);
        if (rgbOn)
        {
            hue = (hue + Time.deltaTime * 0.25f) % 1f;
            var c = Color.HSVToRGB(hue, 0.9f, 1f);
            Paint(rgb, c, c * 2.5f);
        }
    }

    void SetStatus(Color c, string msg)
    {
        Paint(new[] { statusLed }, c, c * 2f);
        if (statusText) statusText.text = msg;
    }

    void Paint(Renderer[] rs, Color c, Color emission)
    {
        foreach (var r in rs)
        {
            if (!r) continue;
            block.SetColor("_BaseColor", c);
            block.SetColor("_EmissionColor", emission);
            r.SetPropertyBlock(block);
        }
    }
}
