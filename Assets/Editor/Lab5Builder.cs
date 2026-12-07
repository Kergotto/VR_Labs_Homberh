using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.UI;

// ЛР5: планшет із ЛР3 + вкладка «Телеметрія» (GET JSON з мок-сервера і API НБУ), POST-звіт візарду, рядок мережевого статусу
public static class Lab5Builder
{
    public const string ScenePath = "Assets/Lab5/Scenes/Lab5_Network.unity";
    const float Px = 0.0006f;
    const float ScreenH = 760;    // екран планшета вищий за ЛР3: унизу рядок мережевого статусу

    [MenuItem("VR Labs/ЛР5 – зібрати сцену з мережевим модулем")]
    public static void Build()
    {
        // Мок-сервер працює по HTTP (без TLS) – дозволяємо незахищені з'єднання
        PlayerSettings.insecureHttpOption = InsecureHttpOption.AlwaysAllowed;

        Lab2Builder.EnsureTeleportLayer();
        BuildKit.EnsureFolder("Assets/Lab5/Scenes");
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        WorkshopBuilder.Lighting();
        var w = WorkshopBuilder.Build();
        w.zone.AddComponent<InspectionZone>().indicator = w.matRenderer;

        new GameObject("XR Interaction Manager").AddComponent<XRInteractionManager>();
        new GameObject("EventSystem", typeof(EventSystem), typeof(XRUIInputModule));
        var rig = Lab2Builder.BuildRig(new Vector3(0f, 0f, -0.45f));
        var head = rig.GetComponentInChildren<Camera>(true).transform;
        Lab2Builder.BuildTeleport(w);
        Lab2Builder.BuildParts();
        Lab2Builder.BuildSockets(w.pcCase);
        Lab2Builder.BuildPanels(Help);
        Lab3Builder.BuildCard(head);
        Lab3Builder.AddInfoSources(w.pcCase);

        var api = new GameObject("Мережа").AddComponent<ApiClient>();
        BuildTablet(head, w.pcCase, api);

        EditorSceneManager.SaveScene(scene, ScenePath);
        BuildKit.AddSceneToBuild(ScenePath);
        AssetDatabase.SaveAssets();
        Debug.Log($"ЛР5: сцену збережено {ScenePath}");
    }

    const string Help = "<b>ЛР5 · REST API і телеметрія</b>\n<size=75%>" +
                        "Спершу запустіть Server/start_server.bat\n" +
                        "Y/B або кнопка меню – планшет\n" +
                        "Телеметрія – дані стенду (GET кожні 2 с)\n" +
                        "Візард – після підсумку звіт іде на сервер (POST)\n" +
                        "Повільно / Обрив / HTTP 500 – стани мережі</size>";

    static void BuildTablet(Transform head, Transform pcCase, ApiClient api)
    {
        var root = new GameObject("Планшет");
        var frameMat = BuildKit.Mat("Tablet_Frame", new Color(0.13f, 0.14f, 0.16f), 0.6f, 0.2f);
        BuildKit.Box("Корпус_планшета", root.transform, new Vector3(0, 0, 0.006f), new Vector3(1000 * Px + 0.03f, ScreenH * Px + 0.03f, 0.01f), frameMat, false);

        var canvas = UiKit.WorldCanvas("Екран", root.transform, new Vector2(1000, ScreenH), Px);
        var screen = UiKit.Img(UiKit.Stretch(canvas.transform, "Фон").gameObject, UiKit.Panel, true, false).transform;
        UiKit.Label(screen, "Заголовок", "<b>Планшет техніка</b>  <size=70%><color=#9FB3C8>ЛР5</color></size>", 30, 14, 340, 50, 32);
        var tabs = new[]
        {
            UiKit.Button(screen, "Вкладка_телеметрія", "Телеметрія", 360, 14, 180, 52, size: 24),
            UiKit.Button(screen, "Вкладка_форма", "Форма", 550, 14, 130, 52, size: 24),
            UiKit.Button(screen, "Вкладка_візард", "Візард", 690, 14, 130, 52, size: 24),
            UiKit.Button(screen, "Вкладка_довідка", "Довідка", 830, 14, 140, 52, size: 24),
        };
        UiKit.Box(screen, "Розділювач", 30, 78, 940, 2, new Color(1, 1, 1, 0.12f));

        var sockets = pcCase.GetComponentsInChildren<PartSocket>(true);
        var telemetryPage = UiKit.Rect(screen, "Сторінка_телеметрія", 0, 90, 1000, 610);
        var formPage = UiKit.Rect(screen, "Сторінка_форма", 0, 90, 1000, 610);
        var wizardPage = UiKit.Rect(screen, "Сторінка_візард", 0, 90, 1000, 610);
        var helpPage = UiKit.Rect(screen, "Сторінка_довідка", 0, 90, 1000, 610);
        BuildDashboard(telemetryPage, api);
        var fields = Lab3Builder.BuildForm(formPage, sockets);
        var wizard = Lab3Builder.BuildWizard(wizardPage, sockets.First(s => s.accepts == PcPart.PartType.Cpu));
        BuildReportRow(wizardPage, wizard, api);
        BuildHelp(helpPage);
        BuildStatusBar(screen, api);
        Lab3Builder.BuildKeyboard(screen, fields, ScreenH + 12);

        var menu = new GameObject("Керування_планшетом").AddComponent<TabletMenu>();
        menu.tablet = root;
        menu.head = head;
        menu.pages = new[] { telemetryPage.gameObject, formPage.gameObject, wizardPage.gameObject, helpPage.gameObject };
        menu.tabs = tabs;
        var presses = menu.gameObject.AddComponent<UiPressLog>();
        presses.root = root.transform;
        presses.ignore = screen.Find("Клавіатура");
        menu.gameObject.AddComponent<PokePriority>().screen = (RectTransform)canvas.transform;
        root.transform.SetPositionAndRotation(new Vector3(0.1f, 1.45f, 0.55f), Quaternion.Euler(20, 0, 0));
    }

    // ---------- Дашборд ----------
    static void BuildDashboard(RectTransform p, ApiClient api)
    {
        var d = p.gameObject.AddComponent<TelemetryDashboard>();
        d.api = api;
        d.bench = UiKit.Label(p, "Стенд", "Стенд: очікування даних…", 30, 0, 600, 40, 22, color: UiKit.Muted);
        d.updated = UiKit.Label(p, "Оновлено", "", 620, 0, 350, 40, 20, TextAlignmentOptions.MidlineRight, UiKit.Muted);

        string[] names = { "Температура CPU", "Температура GPU", "Навантаження CPU", "Вентилятор CPU", "Споживання" };
        d.tiles = new SensorTile[names.Length];
        for (int i = 0; i < names.Length; i++)
            d.tiles[i] = Tile(p, $"Датчик_{i + 1}", names[i], 30 + (i % 3) * 320, 48 + (i / 3) * 166, true);
        d.rateTile = Tile(p, "Курс_НБУ", "Курс НБУ (реальний API)", 670, 214, false);

        UiKit.Label(p, "Звіти_підпис", "Останні звіти на сервері (GET /api/reports)", 30, 384, 940, 34, 21, color: UiKit.Muted);
        d.reports = UiKit.Label(p, "Звіти", "", 30, 418, 940, 110, 21, TextAlignmentOptions.TopLeft);

        d.refreshButton = UiKit.Button(p, "Кнопка_оновити", "Оновити", 30, 540, 160, 60, UiKit.Accent, 24);
        d.autoToggle = UiKit.Toggle(p, "Перемикач_авто", "Авто 2 с", 210, 545, 170);
        d.autoToggle.isOn = true;
        d.slowToggle = UiKit.Toggle(p, "Перемикач_повільно", "Повільно", 390, 545, 175);
        d.slowToggle.isOn = false;
        d.offlineToggle = UiKit.Toggle(p, "Перемикач_обрив", "Обрив", 575, 545, 150);
        d.offlineToggle.isOn = false;
        d.serverErrorToggle = UiKit.Toggle(p, "Перемикач_500", "HTTP 500", 735, 545, 200);
        d.serverErrorToggle.isOn = false;
    }

    static SensorTile Tile(Transform p, string name, string title, float x, float y, bool bar)
    {
        var bg = UiKit.Box(p, name, x, y, 300, 150, UiKit.Field);
        var t = bg.gameObject.AddComponent<SensorTile>();
        t.group = bg.gameObject.AddComponent<CanvasGroup>();
        t.title = UiKit.Label(bg.transform, "Назва", title, 16, 8, 270, 34, 20, color: UiKit.Muted);
        t.value = UiKit.Label(bg.transform, "Значення", "–", 16, 44, 270, 58, 42);
        t.value.fontStyle = FontStyles.Bold;
        if (bar)
        {
            var track = UiKit.Box(bg.transform, "Шкала", 16, 114, 268, 14, new Color(1, 1, 1, 0.1f));
            var fill = UiKit.Stretch(track.transform, "Заповнення");
            fill.anchorMax = new Vector2(0, 1);
            t.barFill = fill;
            t.barImage = UiKit.Img(fill.gameObject, new Color(0.3f, 0.8f, 0.45f), true, false);
        }
        else UiKit.Label(bg.transform, "Джерело", "bank.gov.ua · NBUStatService", 16, 108, 270, 30, 17, color: UiKit.Muted);
        return t;
    }

    // Під кнопкою «Далі» візарду – стан надсилання звіту і кнопка повтору
    static void BuildReportRow(RectTransform p, QuizWizard wizard, ApiClient api)
    {
        var s = p.gameObject.AddComponent<WizardReportSender>();
        s.api = api;
        s.wizard = wizard;
        s.status = UiKit.Label(p, "Звіт_статус", "", 30, 552, 720, 52, 21);
        s.retryButton = UiKit.Button(p, "Кнопка_повторити", "Повторити", 770, 548, 200, 56, new Color(0.6f, 0.35f, 0.12f), 24);
    }

    // ---------- Рядок мережевого статусу ----------
    static void BuildStatusBar(Transform screen, ApiClient api)
    {
        var bar = UiKit.Box(screen, "Рядок_стану", 14, ScreenH - 58, 972, 46, new Color(0.02f, 0.03f, 0.05f, 0.9f)).transform;
        var v = bar.gameObject.AddComponent<NetworkStatusView>();
        v.api = api;
        var knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");

        v.dot = UiKit.Img(UiKit.Rect(bar, "Індикатор", 16, 11, 24, 24).gameObject, Color.gray, false, false);
        v.dot.sprite = knob;

        // Обертовий індикатор: сектор кола з «дірою» посередині, обертається навколо центру
        var sp = UiKit.Rect(bar, "Завантаження", 14, 9, 28, 28);
        sp.pivot = new Vector2(0.5f, 0.5f);
        sp.anchoredPosition = new Vector2(28, -23);
        var arc = UiKit.Img(sp.gameObject, new Color(0.25f, 0.6f, 1f), false, false);
        arc.sprite = knob;
        arc.type = Image.Type.Filled;
        arc.fillMethod = Image.FillMethod.Radial360;
        arc.fillAmount = 0.7f;
        var hole = UiKit.Img(UiKit.Stretch(sp, "Отвір", 6).gameObject, new Color(0.02f, 0.03f, 0.05f), false, false);
        hole.sprite = knob;
        v.spinner = sp;

        v.message = UiKit.Label(bar, "Повідомлення", "", 54, 0, 640, 46, 20);
        v.message.textWrappingMode = TextWrappingModes.NoWrap;
        v.message.overflowMode = TextOverflowModes.Ellipsis;
        v.counters = UiKit.Label(bar, "Лічильники", "", 700, 0, 256, 46, 18, TextAlignmentOptions.MidlineRight, UiKit.Muted);
    }

    static void BuildHelp(RectTransform p)
    {
        UiKit.Label(p, "Довідка", "<b>Мережа</b>\n" +
            "• Сервер: <b>Server/start_server.bat</b> → http://127.0.0.1:8085\n" +
            "• Телеметрія: GET /api/telemetry кожні 2 с, курс USD – GET до API НБУ\n" +
            "• Візард: після підсумку звіт (час, помилки, ідентифікатори) – POST /api/reports\n" +
            "• Рядок унизу: завантаження (обертається), успіх (зелений), помилка (червоний)\n" +
            "• Повільно – затримка 2 с, Обрив – закритий порт, HTTP 500 – помилка сервера\n\n" +
            "<b>Керування</b>\n" +
            "• Кнопка меню або Y/B – відкрити або закрити планшет\n" +
            "• Промінь контролера + тригер – кнопки і перемикачі; кінчик контролера – poke",
            30, 10, 940, 560, 24, TextAlignmentOptions.TopLeft);
    }

    [MenuItem("VR Labs/ЛР5 – відкрити сцену і запустити")]
    public static void OpenAndPlay()
    {
        EditorSceneManager.OpenScene(ScenePath);
        EditorApplication.isPlaying = true;
    }
}
