using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Attachment;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.UI;

// ЛР3: просторовий інтерфейс – планшет з вкладками (форма, візард, довідка), картки деталей при наведенні, віртуальна клавіатура
public static class Lab3Builder
{
    public const string ScenePath = "Assets/Lab3/Scenes/Lab3_SpatialUI.unity";
    const float Px = 0.0006f;   // 1 піксель канви = 0.6 мм (планшет 60 × 42 см)

    [MenuItem("VR Labs/ЛР3 – зібрати сцену з просторовим UI")]
    public static void Build()
    {
        Lab2Builder.EnsureTeleportLayer();
        BuildKit.EnsureFolder("Assets/Lab3/Scenes");
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        WorkshopBuilder.Lighting();
        var w = WorkshopBuilder.Build();
        w.zone.AddComponent<InspectionZone>().indicator = w.matRenderer;

        new GameObject("XR Interaction Manager").AddComponent<XRInteractionManager>();
        var events = new GameObject("EventSystem", typeof(EventSystem), typeof(XRUIInputModule));
        var rig = Lab2Builder.BuildRig(new Vector3(0f, 0f, -0.45f));   // далі від столу: планшет відкривається перед ним
        var head = rig.GetComponentInChildren<Camera>(true).transform;
        Lab2Builder.BuildTeleport(w);
        Lab2Builder.BuildParts();
        Lab2Builder.BuildSockets(w.pcCase);
        Lab2Builder.BuildPanels(Help);

        BuildCard(head);
        AddInfoSources(w.pcCase);
        BuildTablet(head, w.pcCase);

        EditorSceneManager.SaveScene(scene, ScenePath);
        BuildKit.AddSceneToBuild(ScenePath);
        AssetDatabase.SaveAssets();
        Debug.Log($"ЛР3: сцену збережено {ScenePath}");
    }

    const string Help = "<b>ЛР3 · Просторовий інтерфейс</b>\n<size=75%>" +
                        "Кнопка меню або Y/B – відкрити/закрити планшет\n" +
                        "Промінь + тригер – натискання на планшеті\n" +
                        "Дотик кінчиком контролера – poke-натискання\n" +
                        "Наведіть промінь на деталь – з'явиться картка\n" +
                        "Планшет відкривається перед поглядом</size>";

    // Характеристики для карток (доповнюють опис деталі)
    static string Specs(PcPart p) => p.type switch
    {
        PcPart.PartType.Ram => "DDR5 · 16 ГБ · 5600 МТ/с · CL36\nСлот: DIMM (2 шт. для двоканального режиму)",
        PcPart.PartType.Gpu => "PCIe 4.0 x16 · 8 ГБ GDDR6 · TDP 170 Вт\nСлот: верхній PCIe x16, кріплення гвинтом",
        PcPart.PartType.Cpu => "LGA 1700 · 6 ядер / 12 потоків · 65 Вт\nСлот: сокет, орієнтація за трикутною міткою",
        PcPart.PartType.Psu => "ATX · 650 Вт · 80+ Gold\nМісце: нижній відсік корпусу, вентилятор донизу",
        _ => p.description,
    };

    public static void AddInfoSources(Transform pcCase)
    {
        foreach (var part in Object.FindObjectsByType<PcPart>(FindObjectsSortMode.None))
        {
            var src = part.gameObject.AddComponent<InfoSource>();
            src.title = part.displayName;
            src.specs = Specs(part);
        }
        // Корпус – статичний об'єкт: картка за наведенням через XRSimpleInteractable (лише тверді колайдери, без тригерів слотів)
        var simple = pcCase.gameObject.AddComponent<XRSimpleInteractable>();
        simple.colliders.Clear();
        simple.colliders.AddRange(pcCase.GetComponentsInChildren<Collider>(true).Where(c => !c.isTrigger));
        var cs = pcCase.gameObject.AddComponent<InfoSource>();
        cs.title = "Корпус ATX Mid-Tower";
        cs.specs = "Плата ATX · 7 слотів розширення · відсік БЖ знизу\nЛіва бічна кришка знята для складання";
    }

    public static void BuildCard(Transform head)
    {
        var c = UiKit.WorldCanvas("Картка_деталі", null, new Vector2(640, 250), 0.0007f);
        var rt = (RectTransform)c.transform;
        rt.pivot = new Vector2(0.5f, 0f);    // картка «стоїть» на точці над об'єктом
        c.gameObject.AddComponent<CanvasGroup>();
        Object.DestroyImmediate(c.GetComponent<TrackedDeviceGraphicRaycaster>());   // картка не клікабельна
        var bg = UiKit.Img(UiKit.Stretch(rt, "Фон").gameObject, UiKit.Panel, true, false);
        UiKit.Box(bg.transform, "Смуга", 0, 0, 8, 250, UiKit.Accent);
        var card = c.gameObject.AddComponent<InfoCard>();
        card.title = UiKit.Label(bg.transform, "Назва", "Деталь", 28, 14, 590, 46, 32);
        card.title.fontStyle = FontStyles.Bold;
        card.body = UiKit.Label(bg.transform, "Опис", "", 28, 64, 590, 176, 23, TextAlignmentOptions.TopLeft);
        card.head = head;
    }

    // ---------- Планшет ----------
    static void BuildTablet(Transform head, Transform pcCase)
    {
        var root = new GameObject("Планшет");
        // Корпус планшета; переставляється повторним відкриттям (кнопкою меню) – перед поглядом
        var frameMat = BuildKit.Mat("Tablet_Frame", new Color(0.13f, 0.14f, 0.16f), 0.6f, 0.2f);
        BuildKit.Box("Корпус_планшета", root.transform, new Vector3(0, 0, 0.006f), new Vector3(1000 * Px + 0.03f, 700 * Px + 0.03f, 0.01f), frameMat, false);

        var canvas = UiKit.WorldCanvas("Екран", root.transform, new Vector2(1000, 700), Px);
        var screen = UiKit.Img(UiKit.Stretch(canvas.transform, "Фон").gameObject, UiKit.Panel, true, false).transform;
        UiKit.Label(screen, "Заголовок", "<b>Планшет техніка</b>  <size=70%><color=#9FB3C8>ЛР3</color></size>", 30, 14, 400, 50, 32);
        var tabs = new[]
        {
            UiKit.Button(screen, "Вкладка_форма", "Форма", 480, 14, 160, 52),
            UiKit.Button(screen, "Вкладка_візард", "Візард", 650, 14, 160, 52),
            UiKit.Button(screen, "Вкладка_довідка", "Довідка", 820, 14, 150, 52),
        };
        UiKit.Box(screen, "Розділювач", 30, 78, 940, 2, new Color(1, 1, 1, 0.12f));

        var sockets = pcCase.GetComponentsInChildren<PartSocket>(true);
        var formPage = UiKit.Rect(screen, "Сторінка_форма", 0, 90, 1000, 610);
        var wizardPage = UiKit.Rect(screen, "Сторінка_візард", 0, 90, 1000, 610);
        var helpPage = UiKit.Rect(screen, "Сторінка_довідка", 0, 90, 1000, 610);
        var fields = BuildForm(formPage, sockets);
        BuildWizard(wizardPage, sockets.First(s => s.accepts == PcPart.PartType.Cpu));
        BuildHelp(helpPage);
        BuildKeyboard(screen, fields);

        var menu = new GameObject("Керування_планшетом").AddComponent<TabletMenu>();
        menu.tablet = root;
        menu.head = head;
        menu.pages = new[] { formPage.gameObject, wizardPage.gameObject, helpPage.gameObject };
        menu.tabs = tabs;
        var presses = menu.gameObject.AddComponent<UiPressLog>();
        presses.root = root.transform;
        presses.ignore = screen.Find("Клавіатура");
        menu.gameObject.AddComponent<PokePriority>().screen = (RectTransform)canvas.transform;
        root.transform.SetPositionAndRotation(new Vector3(0.1f, 1.45f, 0.55f), Quaternion.Euler(20, 0, 0));
    }

    public static TMP_InputField[] BuildForm(RectTransform p, PartSocket[] sockets)
    {
        var f = p.gameObject.AddComponent<AssemblyForm>();
        UiKit.Label(p, "Назва_підпис", "Назва конфігурації", 30, 10, 270, 52);
        f.nameField = UiKit.Input(p, "Поле_назва", 310, 10, 420, 52, "напр. Ігровий ПК");
        UiKit.Label(p, "Бюджет_підпис", "Бюджет, грн", 30, 74, 270, 52);
        f.budgetField = UiKit.Input(p, "Поле_бюджет", 310, 74, 220, 52, "35000", TMP_InputField.ContentType.IntegerNumber, 6);

        UiKit.Label(p, "RAM_підпис", "Оперативна пам'ять", 30, 142, 270, 52);
        f.ramSlider = UiKit.Slider(p, "Слайдер_RAM", 310, 142, 480, 52, 0, 4);
        f.ramValue = UiKit.Label(p, "RAM_значення", "16 ГБ", 810, 142, 160, 52, 26);
        UiKit.Label(p, "БЖ_підпис", "Блок живлення", 30, 206, 270, 52);
        f.psuSlider = UiKit.Slider(p, "Слайдер_БЖ", 310, 206, 480, 52, 8, 24);
        f.psuValue = UiKit.Label(p, "БЖ_значення", "650 Вт", 810, 206, 160, 52, 26);

        f.gpuToggle = UiKit.Toggle(p, "Перемикач_GPU", "Дискретна відеокарта", 30, 276, 320);
        f.liquidToggle = UiKit.Toggle(p, "Перемикач_СРО", "Рідинне охолодження", 360, 276, 310);
        f.hintsToggle = UiKit.Toggle(p, "Перемикач_підказки", "Підказки слотів", 690, 276, 280);

        f.costValue = UiKit.Label(p, "Вартість", "Орієнтовна вартість:", 30, 344, 940, 44, 26);
        f.saveButton = UiKit.Button(p, "Кнопка_зберегти", "Зберегти", 30, 402, 200, 62, new Color(0.15f, 0.55f, 0.28f));
        f.resetButton = UiKit.Button(p, "Кнопка_скинути", "Скинути", 248, 402, 200, 62, new Color(0.6f, 0.35f, 0.12f));
        f.status = UiKit.Label(p, "Статус", "", 470, 396, 500, 74, 22);
        f.sockets = sockets;
        return new[] { f.nameField, f.budgetField };
    }

    public static QuizWizard BuildWizard(RectTransform p, PartSocket cpuSocket)
    {
        var q = p.gameObject.AddComponent<QuizWizard>();
        q.stepLabel = UiKit.Label(p, "Крок", "Крок 1 з 6", 30, 6, 180, 36, 22, color: UiKit.Muted);
        UiKit.Box(p, "Прогрес_фон", 210, 18, 760, 12, UiKit.Field);
        var fill = UiKit.Stretch(p.Find("Прогрес_фон"), "Прогрес");
        fill.anchorMax = new Vector2(1f / 6f, 1f);
        UiKit.Img(fill.gameObject, UiKit.Accent, true, false);
        q.progressFill = fill;

        q.title = UiKit.Label(p, "Назва_кроку", "", 30, 46, 940, 50, 32);
        q.title.fontStyle = FontStyles.Bold;
        q.body = UiKit.Label(p, "Текст_кроку", "", 30, 100, 940, 130, 25, TextAlignmentOptions.TopLeft);
        q.options = new UnityEngine.UI.Button[3];
        for (int i = 0; i < 3; i++)
        {
            q.options[i] = UiKit.Button(p, $"Варіант_{i + 1}", "", 30, 236 + i * 70, 940, 60, size: 24, keepDisabled: true);
            q.options[i].GetComponentInChildren<TextMeshProUGUI>().alignment = TextAlignmentOptions.MidlineLeft;
        }
        q.feedback = UiKit.Label(p, "Відгук", "", 30, 446, 720, 100, 22, TextAlignmentOptions.TopLeft);
        q.nextButton = UiKit.Button(p, "Кнопка_далі", "Далі", 770, 470, 200, 62, UiKit.Accent);
        q.cpuSocket = cpuSocket;
        return q;
    }

    static void BuildHelp(RectTransform p)
    {
        UiKit.Label(p, "Довідка", "<b>Керування</b>\n" +
            "• Кнопка меню або Y/B – відкрити або закрити планшет\n" +
            "• Промінь контролера + тригер – натискання кнопок, перемикачів, слайдерів\n" +
            "• Кінчик контролера до екрана – пряме poke-натискання\n" +
            "• Закрити й відкрити знову – планшет стане перед поглядом\n" +
            "• Наведіть промінь на деталь або корпус – картка з характеристиками\n\n" +
            "<b>Вкладки</b>\n" +
            "• Форма – параметри збірки, перевірка, збереження і скидання\n" +
            "• Візард – тест із трьох питань і практичного кроку",
            30, 10, 940, 560, 25, TextAlignmentOptions.TopLeft);
    }

    // Клавіатура під екраном – з'являється, коли вибрано поле форми
    public static void BuildKeyboard(Transform screen, TMP_InputField[] fields, float top = 712)
    {
        var kbRect = UiKit.Rect(screen, "Клавіатура", 0, top, 1000, 330);
        UiKit.Img(kbRect.gameObject, UiKit.Panel, true, false);
        var rows = new[] { "1234567890", "йцукенгшщзхї", "фівапролджє'", "ячсмитьбю" };
        const float key = 72, gap = 6;
        for (int r = 0; r < rows.Length; r++)
        {
            string row = rows[r];
            int n = row.Length + (r == 0 ? 1 : 0);
            float x0 = (1000 - n * (key + gap) + gap) / 2;
            for (int i = 0; i < row.Length; i++)
                UiKit.Button(kbRect, $"Клавіша_{row[i]}", row[i].ToString(), x0 + i * (key + gap), 14 + r * 62, key, 54, size: 28);
            if (r == 0)
                UiKit.Button(kbRect, "Клавіша_назад", VirtualKeyboard.Backspace, x0 + row.Length * (key + gap), 14, key, 54, new Color(0.45f, 0.25f, 0.2f), 28);
        }
        UiKit.Button(kbRect, "Клавіша_стерти", VirtualKeyboard.Clear, 100, 262, 180, 54, new Color(0.45f, 0.25f, 0.2f));
        UiKit.Button(kbRect, "Клавіша_пробіл", VirtualKeyboard.Space, 290, 262, 420, 54);
        UiKit.Button(kbRect, "Клавіша_готово", VirtualKeyboard.Done, 720, 262, 180, 54, new Color(0.15f, 0.55f, 0.28f));

        var kb = screen.gameObject.AddComponent<VirtualKeyboard>();
        kb.fields = fields;
        kb.panel = kbRect.gameObject;
    }

    [MenuItem("VR Labs/ЛР3 – відкрити сцену і запустити")]
    public static void OpenAndPlay()
    {
        EditorSceneManager.OpenScene(ScenePath);
        EditorApplication.isPlaying = true;
    }
}
