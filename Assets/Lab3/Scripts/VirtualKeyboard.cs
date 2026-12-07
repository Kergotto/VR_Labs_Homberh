using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Віртуальна клавіатура на планшеті: вводить текст у вибране поле форми (у шоломі фізичної клавіатури немає)
public class VirtualKeyboard : MonoBehaviour
{
    public const string Backspace = "←", Space = "Пробіл", Done = "Готово", Clear = "Стерти";

    public TMP_InputField[] fields;
    public GameObject panel;

    static readonly Color FieldOn = new Color(0.2f, 0.45f, 0.8f);
    static readonly Color FieldOff = new Color(0.12f, 0.15f, 0.2f);

    TMP_InputField target;

    void Awake()
    {
        foreach (var b in panel.GetComponentsInChildren<Button>(true))
        {
            string key = b.GetComponentInChildren<TMP_Text>().text;
            b.onClick.AddListener(() => Press(key));
        }
        foreach (var f in fields)
        {
            var field = f;
            f.shouldHideSoftKeyboard = true;   // системну клавіатуру не відкриваємо
            f.onSelect.AddListener(_ => Focus(field));
        }
        panel.SetActive(false);
    }

    public void Focus(TMP_InputField f)
    {
        target = f;
        foreach (var x in fields) x.image.color = x == f ? FieldOn : FieldOff;
        panel.SetActive(true);
    }

    public void Close()
    {
        target = null;
        foreach (var x in fields) x.image.color = FieldOff;
        panel.SetActive(false);
    }

    void Press(string key)
    {
        if (key == Done) { Close(); return; }
        if (!target) return;
        string t = target.text;
        if (key == Backspace) t = t.Length > 0 ? t.Substring(0, t.Length - 1) : t;
        else if (key == Clear) t = "";
        else
        {
            string ch = key == Space ? " " : t.Length == 0 ? key.ToUpper() : key;
            bool numeric = target.contentType == TMP_InputField.ContentType.IntegerNumber;
            if (numeric && !char.IsDigit(ch[0])) return;   // у числове поле – лише цифри
            if (target.characterLimit > 0 && t.Length >= target.characterLimit) return;
            t += ch;
        }
        target.text = t;
    }
}
