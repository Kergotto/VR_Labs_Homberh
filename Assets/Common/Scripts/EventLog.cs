using System.Collections.Generic;
using TMPro;
using UnityEngine;

// Журнал подій на екрані: останні повідомлення про колізії, тригери, дії користувача
public class EventLog : MonoBehaviour
{
    public static EventLog Instance { get; private set; }

    public static readonly Color Info = new Color(0.85f, 0.9f, 1f);
    public static readonly Color Good = new Color(0.45f, 1f, 0.55f);
    public static readonly Color Warn = new Color(1f, 0.75f, 0.3f);
    public static readonly Color Bad = new Color(1f, 0.45f, 0.45f);

    public TMP_Text text;
    public int maxLines = 7;

    readonly Queue<string> lines = new Queue<string>();

    void Awake()
    {
        Instance = this;
        if (text) text.text = "";
    }

    public static void Add(string message) => Add(message, Info);

    public static void Add(string message, Color color)
    {
        Debug.Log("[EventLog] " + message);
        if (Instance) Instance.Push(message, color);
    }

    void Push(string message, Color color)
    {
        string hex = ColorUtility.ToHtmlStringRGB(color);
        lines.Enqueue($"<color=#{hex}>[{Time.time:0.0} с] {message}</color>");
        while (lines.Count > maxLines) lines.Dequeue();
        if (text) text.text = string.Join("\n", lines);
    }
}
