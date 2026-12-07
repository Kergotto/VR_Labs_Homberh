using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

// Побудова елементів UI (кнопки, перемикачі, слайдери, поля) з коду; координати – від лівого верхнього кута, у пікселях канви
public static class UiKit
{
    public static readonly Color Panel = new Color(0.05f, 0.07f, 0.1f, 0.94f);
    public static readonly Color Control = new Color(0.16f, 0.2f, 0.27f);
    public static readonly Color Accent = new Color(0.2f, 0.55f, 0.95f);
    public static readonly Color Field = new Color(0.12f, 0.15f, 0.2f);
    public static readonly Color Muted = new Color(0.62f, 0.7f, 0.78f);

    static Sprite Builtin(string name) => AssetDatabase.GetBuiltinExtraResource<Sprite>($"UI/Skin/{name}.psd");
    static Sprite Rounded => Builtin("UISprite");

    // Канва у світовому просторі з рейкастером для XR-променя та poke
    public static Canvas WorldCanvas(string name, Transform parent, Vector2 size, float scale)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(TrackedDeviceGraphicRaycaster));
        go.transform.SetParent(parent, false);
        var c = go.GetComponent<Canvas>();
        c.renderMode = RenderMode.WorldSpace;
        go.GetComponent<CanvasScaler>().dynamicPixelsPerUnit = 2f;
        var rt = (RectTransform)go.transform;
        rt.sizeDelta = size;
        rt.localScale = Vector3.one * scale;
        return c;
    }

    public static RectTransform Rect(Transform parent, string name, float x, float y, float w, float h)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 1);
        rt.anchoredPosition = new Vector2(x, -y);
        rt.sizeDelta = new Vector2(w, h);
        return rt;
    }

    public static RectTransform Stretch(Transform parent, string name, float inset = 0)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(inset, inset);
        rt.offsetMax = new Vector2(-inset, -inset);
        return rt;
    }

    public static Image Img(GameObject go, Color c, bool rounded = true, bool raycast = true)
    {
        var img = go.AddComponent<Image>();
        img.color = c;
        if (rounded)
        {
            img.sprite = Rounded;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 0.5f;   // більший радіус заокруглення
        }
        img.raycastTarget = raycast;
        return img;
    }

    public static Image Box(Transform parent, string name, float x, float y, float w, float h, Color c)
        => Img(Rect(parent, name, x, y, w, h).gameObject, c, true, false);

    public static TextMeshProUGUI Label(Transform parent, string name, string text, float x, float y, float w, float h,
        float size = 26, TextAlignmentOptions align = TextAlignmentOptions.MidlineLeft, Color? color = null)
        => Text(Rect(parent, name, x, y, w, h), text, size, align, color);

    public static TextMeshProUGUI Text(RectTransform rt, string text, float size, TextAlignmentOptions align, Color? color = null)
    {
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.font = BuildKit.Font();
        t.text = text;
        t.fontSize = size;
        t.alignment = align;
        t.color = color ?? Color.white;
        t.raycastTarget = false;
        t.textWrappingMode = TextWrappingModes.Normal;
        return t;
    }

    // Колірні стани: підсвічування при наведенні променя/пальця і натисканні
    public static ColorBlock Tint(bool keepDisabled = false)
    {
        var cb = ColorBlock.defaultColorBlock;
        cb.normalColor = new Color(0.82f, 0.82f, 0.82f);
        cb.highlightedColor = Color.white;
        cb.pressedColor = new Color(0.6f, 0.6f, 0.6f);
        cb.selectedColor = new Color(0.82f, 0.82f, 0.82f);
        cb.disabledColor = keepDisabled ? Color.white : new Color(0.45f, 0.45f, 0.45f, 0.6f);
        cb.fadeDuration = 0.08f;
        return cb;
    }

    public static Button Button(Transform parent, string name, string label, float x, float y, float w, float h,
        Color? color = null, float size = 26, bool keepDisabled = false)
    {
        var rt = Rect(parent, name, x, y, w, h);
        var b = rt.gameObject.AddComponent<Button>();
        b.targetGraphic = Img(rt.gameObject, color ?? Control);
        b.colors = Tint(keepDisabled);
        Text(Stretch(rt, "Текст", 8), label, size, TextAlignmentOptions.Center);
        return b;
    }

    public static Toggle Toggle(Transform parent, string name, string label, float x, float y, float w, float h = 50)
    {
        var rt = Rect(parent, name, x, y, w, h);
        var t = rt.gameObject.AddComponent<Toggle>();
        var bg = Rect(rt, "Рамка", 0, (h - 40) / 2, 40, 40);
        t.targetGraphic = Img(bg.gameObject, Field);
        t.colors = Tint();
        var mark = Stretch(bg, "Позначка", 4);
        var mi = Img(mark.gameObject, Accent, false, false);
        mi.sprite = Builtin("Checkmark");
        t.graphic = mi;
        Label(rt, "Підпис", label, 52, 0, w - 52, h, 24);
        // увесь рядок клікабельний, не лише квадратик
        Img(rt.gameObject, new Color(0, 0, 0, 0), false);
        return t;
    }

    public static Slider Slider(Transform parent, string name, float x, float y, float w, float h, float min, float max)
    {
        var rt = Rect(parent, name, x, y, w, h);
        var s = rt.gameObject.AddComponent<Slider>();
        var bg = Stretch(rt, "Фон");
        bg.anchorMin = new Vector2(0, 0.35f);
        bg.anchorMax = new Vector2(1, 0.65f);
        Img(bg.gameObject, Field);
        var area = Stretch(rt, "Заповнення");
        area.anchorMin = new Vector2(0, 0.35f);
        area.anchorMax = new Vector2(1, 0.65f);
        area.offsetMin = new Vector2(10, 0);
        area.offsetMax = new Vector2(-10, 0);
        var fill = Stretch(area, "Смуга");
        fill.sizeDelta = new Vector2(10, 0);
        Img(fill.gameObject, Accent, true, false);
        var handleArea = Stretch(rt, "Область_повзунка");
        handleArea.offsetMin = new Vector2(18, 0);
        handleArea.offsetMax = new Vector2(-18, 0);
        var handle = Stretch(handleArea, "Повзунок");
        handle.anchorMax = new Vector2(0, 1);
        handle.sizeDelta = new Vector2(36, 0);
        var hi = Img(handle.gameObject, Color.white, false);
        hi.sprite = Builtin("Knob");
        s.fillRect = fill;
        s.handleRect = handle;
        s.targetGraphic = hi;
        s.colors = Tint();
        s.minValue = min;
        s.maxValue = max;
        s.wholeNumbers = true;
        return s;
    }

    public static TMP_InputField Input(Transform parent, string name, float x, float y, float w, float h, string placeholder,
        TMP_InputField.ContentType type = TMP_InputField.ContentType.Standard, int limit = 24)
    {
        var rt = Rect(parent, name, x, y, w, h);
        var img = Img(rt.gameObject, Field);
        var area = Stretch(rt, "Область_тексту", 0);
        area.offsetMin = new Vector2(14, 4);
        area.offsetMax = new Vector2(-14, -4);
        area.gameObject.AddComponent<RectMask2D>();
        var ph = Text(Stretch(area, "Підказка"), placeholder, 24, TextAlignmentOptions.MidlineLeft, Muted);
        ph.fontStyle = FontStyles.Italic;
        var txt = Text(Stretch(area, "Текст"), "", 26, TextAlignmentOptions.MidlineLeft);
        txt.textWrappingMode = TextWrappingModes.NoWrap;
        var f = rt.gameObject.AddComponent<TMP_InputField>();
        f.targetGraphic = img;
        f.textViewport = area;
        f.textComponent = txt;
        f.placeholder = ph;
        f.fontAsset = BuildKit.Font();
        f.pointSize = 26;
        f.contentType = type;
        f.characterLimit = limit;
        f.colors = Tint();
        return f;
    }
}
