using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Filtering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// ЛР4: взаємодія руками – XR Origin з відстеженням рук, щипок для захоплення,
// об'ємні poke-кнопки, тумблери і слайдер на пульті, складання вузла «материнська плата + CPU + 2 × DDR5»
public static class Lab4Builder
{
    public const string ScenePath = "Assets/Lab4/Scenes/Lab4_Hands.unity";
    public const string HandsDemo = "Assets/Samples/XR Interaction Toolkit/3.7.0/Hands Interaction Demo";

    const float TableTop = 1.0f;                                   // стіл стенда для роботи стоячи
    static readonly Vector3 TablePos = new Vector3(0f, 0f, -0.2f);
    static readonly Vector3 BoardPos = new Vector3(0f, 1.42f, -0.07f);   // центр материнської плати (лицем до -Z)
    static readonly Vector3 PanelPos = new Vector3(0.76f, 1.3f, -0.14f);  // пульт праворуч і нижче: друга рука не зачіпає його під час складання
    static readonly Vector3 RigPos = new Vector3(0.2f, 0f, -1.0f);

    static Material dark, steel, pcb, slotMat, gold, white, red, green, orange, ledOff, fanMat, acrylic;

    [MenuItem("VR Labs/ЛР4 – зібрати сцену з руками")]
    public static void Build()
    {
        Lab2Builder.EnsureTeleportLayer();
        BuildKit.EnsureFolder("Assets/Lab4/Scenes");
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        WorkshopBuilder.Lighting();
        WorkshopBuilder.Build();
        Mats();

        new GameObject("XR Interaction Manager").AddComponent<XRInteractionManager>();
        BuildRig(RigPos);

        var root = BuildKit.Empty("Стенд складання (ЛР4)", null, Vector3.zero).transform;
        BuildTable(root);
        var stand = BuildStand(root);
        BuildParts(root, stand);
        BuildControlPanel(root, stand);
        BuildPanels();

        EditorSceneManager.SaveScene(scene, ScenePath);
        BuildKit.AddSceneToBuild(ScenePath);
        AssetDatabase.SaveAssets();
        Debug.Log($"ЛР4: сцену збережено {ScenePath}");
    }

    static void Mats()
    {
        dark = BuildKit.Mat("Stand_Dark", new Color(0.09f, 0.1f, 0.12f), 0.5f);
        steel = BuildKit.Mat("Steel_Frame", new Color(0.3f, 0.32f, 0.35f), 0.5f, 0.4f);
        pcb = BuildKit.Mat("PCB_Green", new Color(0.05f, 0.33f, 0.16f), 0.55f);
        slotMat = BuildKit.Mat("Slot_Black", new Color(0.09f, 0.09f, 0.1f), 0.4f);
        gold = BuildKit.Mat("Gold", new Color(0.93f, 0.72f, 0.28f), 0.8f, 0.6f);
        white = BuildKit.Mat("Button_White", new Color(0.85f, 0.85f, 0.88f), 0.4f);
        red = BuildKit.Mat("Button_Red", new Color(0.8f, 0.2f, 0.15f), 0.4f);
        green = BuildKit.Mat("Button_Green", new Color(0.2f, 0.7f, 0.3f), 0.4f);
        orange = BuildKit.Mat("Button_Orange", new Color(0.95f, 0.55f, 0.1f), 0.4f);
        ledOff = BuildKit.Mat("LED_Status", new Color(0.3f, 0.3f, 0.3f), 0.8f, 0f, Color.black);
        fanMat = BuildKit.Mat("Fan_Black", new Color(0.03f, 0.03f, 0.035f), 0.3f);
        acrylic = BuildKit.Mat("Stand_Acrylic", new Color(0.16f, 0.18f, 0.22f), 0.85f);
    }

    static GameObject BuildRig(Vector3 pos)
    {
        // XR Origin з семплу XRI Hands: руки (XR Hands) + контролери, перемикання через XRInputModalityManager
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(HandsDemo + "/Prefabs/XR Origin Hands (XR Rig).prefab");
        var rig = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        rig.transform.position = pos;
        WorkshopBuilder.SetupCamera(rig.GetComponentInChildren<Camera>(true));
        return rig;
    }

    static void BuildTable(Transform root)
    {
        var t = BuildKit.Empty("Стіл_стенда", root, TablePos).transform;
        BuildKit.Box("Стільниця", t, new Vector3(0, TableTop - 0.02f, 0), new Vector3(1.9f, 0.04f, 0.5f), dark).isStatic = true;
        for (int i = 0; i < 4; i++)
        {
            float x = (i % 2 == 0 ? -1 : 1) * 0.9f, z = (i < 2 ? -1 : 1) * 0.2f;
            BuildKit.Box($"Ніжка_{i + 1}", t, new Vector3(x, (TableTop - 0.04f) / 2, z), new Vector3(0.04f, TableTop - 0.04f, 0.04f), steel).isStatic = true;
        }
    }

    // Вертикальний тестовий стенд: акрилова панель, материнська плата, сокет CPU і два слоти DIMM, вентилятор, RGB-підсвітка
    static StandController BuildStand(Transform root)
    {
        var s = BuildKit.Empty("Тестовий_стенд", root, Vector3.zero).transform;
        float plateZ = BoardPos.z + 0.012f;
        BuildKit.Box("Опора", s, new Vector3(0, (TableTop + BoardPos.y - 0.2f) / 2, plateZ + 0.03f),
            new Vector3(0.06f, BoardPos.y - 0.2f - TableTop, 0.04f), steel);
        BuildKit.Box("Основа", s, new Vector3(0, TableTop + 0.01f, plateZ + 0.03f), new Vector3(0.3f, 0.02f, 0.16f), steel);
        BuildKit.Box("Панель_стенда", s, new Vector3(0.05f, BoardPos.y, plateZ), new Vector3(0.5f, 0.42f, 0.008f), acrylic);

        // Материнська плата лицем до користувача (-Z)
        var b = BuildKit.Empty("Материнська_плата", s, BoardPos).transform;
        BuildKit.Box("Текстоліт", b, Vector3.zero, new Vector3(0.244f, 0.305f, 0.0016f), pcb);
        const float face = -0.0008f;
        BuildKit.Box("Сокет_рамка", b, new Vector3(-0.02f, 0.06f, face - 0.002f), new Vector3(0.05f, 0.05f, 0.004f), dark, false);
        BuildKit.Box("Сокет_контакти", b, new Vector3(-0.02f, 0.06f, face - 0.0005f), new Vector3(0.038f, 0.038f, 0.001f), gold, false);
        BuildKit.Box("Радіатор_VRM", b, new Vector3(-0.02f, 0.115f, face - 0.008f), new Vector3(0.07f, 0.02f, 0.016f), dark, false);
        for (int i = 0; i < 2; i++)
            BuildKit.Box($"Слот_DIMM_{i + 1}", b, new Vector3(0.045f + i * 0.012f, 0.045f, face - 0.004f), new Vector3(0.006f, 0.137f, 0.008f), slotMat, false);
        BuildKit.Box("Слот_PCIe_x16", b, new Vector3(-0.035f, -0.04f, face - 0.004f), new Vector3(0.089f, 0.007f, 0.008f), slotMat, false);
        BuildKit.Box("Чипсет", b, new Vector3(0.04f, -0.09f, face - 0.004f), new Vector3(0.04f, 0.04f, 0.008f), dark, false);

        // RGB-смуги по краях плати
        var rgbL = BuildKit.Box("RGB_ліва", s, BoardPos + new Vector3(-0.135f, 0, 0.004f), new Vector3(0.006f, 0.3f, 0.004f), ledOff, false);
        var rgbB = BuildKit.Box("RGB_нижня", s, BoardPos + new Vector3(0, -0.165f, 0.004f), new Vector3(0.26f, 0.006f, 0.004f), ledOff, false);

        // Вентилятор 92 мм праворуч від плати
        var fanPos = new Vector3(0.22f, BoardPos.y + 0.09f, BoardPos.z - 0.01f);
        BuildKit.Box("Рамка_вентилятора", s, fanPos + new Vector3(0, 0, 0.006f), new Vector3(0.095f, 0.095f, 0.012f), fanMat, false);
        var fan = BuildKit.Empty("Крильчатка", s, fanPos + new Vector3(0, 0, -0.002f)).transform;
        BuildKit.DiscZ("Маточина", fan, Vector3.zero, 0.035f, 0.01f, dark);
        for (int i = 0; i < 7; i++)
        {
            var blade = BuildKit.Box($"Лопать_{i + 1}", fan, Vector3.zero, new Vector3(0.012f, 0.04f, 0.002f), white, false);
            blade.transform.localRotation = Quaternion.Euler(0, 0, i * 360f / 7f);
            blade.transform.localPosition = blade.transform.localRotation * new Vector3(0, 0.025f, 0);
            blade.transform.localRotation *= Quaternion.Euler(0, 20f, 0);
        }
        var fanText = Text3D("Оберти_текст", s, fanPos + new Vector3(0, -0.07f, 0), "50%", 0.25f, new Vector2(0.1f, 0.03f));

        // Індикатор стану і текст над платою
        var led = BuildKit.Prim(PrimitiveType.Sphere, "Індикатор_стану", s, BoardPos + new Vector3(-0.2f, 0.185f, -0.01f), Vector3.one * 0.02f, ledOff, false);
        var status = Text3D("Статус", s, BoardPos + new Vector3(0.0f, 0.185f, -0.01f), "", 0.16f, new Vector2(0.34f, 0.035f));
        status.alignment = TextAlignmentOptions.Left;

        // Монтажні пази (Socket Interactor) з такими ж орієнтаціями, як у корпусі (ЛР2)
        var hover = Lab2Builder.TransparentMat("Socket_Hover", new Color(0.3f, 0.8f, 1f, 0.35f));
        var flashMat = Lab2Builder.TransparentMat("Snap_Flash", new Color(0.3f, 1f, 0.4f, 0.45f));
        var dot = BuildKit.Mat("Slot_Indicator", Color.white, 0.5f, 0f, Color.white * 0.6f);
        PartSocket Socket(string name, Vector3 local, Quaternion rot, PcPart.PartType type, string label, float radius, Vector3 flashSize)
        {
            var go = BuildKit.Empty(name, b, local, rot);
            var col = go.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = radius;
            var ps = go.AddComponent<PartSocket>();
            ps.accepts = type;
            ps.slotName = label;
            ps.interactableHoverMeshMaterial = hover;
            ps.interactableCantHoverMeshMaterial = hover;
            ps.recycleDelayTime = 0.5f;
            var ind = BuildKit.Prim(PrimitiveType.Sphere, "Індикатор", b, local + new Vector3(0, 0, -0.012f) + (type == PcPart.PartType.Ram ? new Vector3(0, 0.08f, 0) : new Vector3(0.03f, 0.03f, 0)),
                Vector3.one * 0.01f, dot, false);
            ps.indicator = ind.GetComponent<Renderer>();
            go.AddComponent<SocketHint>();
            // спалах навколо деталі в момент фіксації
            var flash = BuildKit.Box("Спалах", b, local + new Vector3(0, 0, -flashSize.z / 2), flashSize, flashMat, false);
            if (type == PcPart.PartType.Ram) flash.transform.localPosition = new Vector3(local.x, local.y, face - 0.008f - flashSize.z / 2);
            go.AddComponent<SnapFeedback>().flash = flash.GetComponent<Renderer>();
            return ps;
        }
        var sockets = new[]
        {
            Socket("Slot_CPU", new Vector3(-0.02f, 0.06f, face - 0.001f), Quaternion.Euler(-90f, 0f, 0f), PcPart.PartType.Cpu, "сокет процесора", 0.04f, new Vector3(0.05f, 0.05f, 0.012f)),
            Socket("Slot_RAM_1", new Vector3(0.045f, 0.045f, face - 0.008f), Quaternion.LookRotation(Vector3.left, Vector3.back), PcPart.PartType.Ram, "слот DIMM 1", 0.045f, new Vector3(0.012f, 0.145f, 0.04f)),
            Socket("Slot_RAM_2", new Vector3(0.057f, 0.045f, face - 0.008f), Quaternion.LookRotation(Vector3.left, Vector3.back), PcPart.PartType.Ram, "слот DIMM 2", 0.045f, new Vector3(0.012f, 0.145f, 0.04f)),
        };

        var ctrl = s.gameObject.AddComponent<StandController>();
        ctrl.sockets = sockets;
        ctrl.statusLed = led.GetComponent<Renderer>();
        ctrl.statusText = status;
        ctrl.rgb = new[] { rgbL.GetComponent<Renderer>(), rgbB.GetComponent<Renderer>() };
        ctrl.fan = fan;
        ctrl.fanText = fanText;
        return ctrl;
    }

    // Полиця з деталями ліворуч від стенда; деталі беруться щипком (зблизька або променем)
    static void BuildParts(Transform root, StandController stand)
    {
        var shelf = BuildKit.Empty("Полиця_деталей", root, new Vector3(-0.42f, 0f, -0.2f)).transform;
        float y = 1.3f;
        BuildKit.Box("Полиця", shelf, new Vector3(0, y - 0.01f, 0), new Vector3(0.3f, 0.02f, 0.22f), steel);
        BuildKit.Box("Стійка", shelf, new Vector3(0, (TableTop + y - 0.02f) / 2, 0.08f), new Vector3(0.03f, y - 0.02f - TableTop, 0.03f), steel);
        var parts = BuildKit.Empty("Деталі", root, Vector3.zero).transform;
        var list = new[]
        {
            Grab(PcModels.CpuPath, parts, new Vector3(-0.36f, y + 0.001f, -0.22f), new Vector3(0f, 0f, 0f)),
            Grab(PcModels.RamPath, parts, new Vector3(-0.47f, y + 0.004f, -0.25f), new Vector3(90f, 0f, 0f)),
            Grab(PcModels.RamPath, parts, new Vector3(-0.47f, y + 0.004f, -0.16f), new Vector3(90f, 0f, 0f)),
        };
        stand.parts = list;
    }

    static XRGrabInteractable Grab(string prefab, Transform parent, Vector3 pos, Vector3 euler)
    {
        var go = Lab2Builder.Grabbable(prefab, parent, pos, euler);
        go.GetComponent<GrabLogger>().handTracking = true;
        go.GetComponent<XRGrabInteractable>().throwOnDetach = false;   // відпущена біля слота деталь не відлітає
        return go.GetComponent<XRGrabInteractable>();
    }

    // Пульт: кнопки «Перевірити» і «Розібрати», тумблери «Підсвітка RGB» і «Вентилятор», слайдер «Оберти»
    static void BuildControlPanel(Transform root, StandController stand)
    {
        var p = BuildKit.Empty("Пульт_керування", root, PanelPos).transform;
        BuildKit.Box("Корпус_пульта", p, new Vector3(0, 0, 0.015f), new Vector3(0.3f, 0.34f, 0.03f), dark);
        BuildKit.Box("Опора_пульта", p, new Vector3(0, (TableTop - PanelPos.y) / 2 - 0.085f, 0.02f), new Vector3(0.04f, PanelPos.y - TableTop - 0.17f, 0.03f), steel);
        Text3D("Заголовок", p, new Vector3(0, 0.15f, -0.001f), "ПУЛЬТ СТЕНДА", 0.22f, new Vector2(0.28f, 0.03f));

        var check = Button(p, "Кнопка_Перевірити", new Vector3(-0.07f, 0.085f, 0), "Перевірити", green, false);
        UnityEventTools.AddPersistentListener(check.onPressed, stand.Check);
        var reset = Button(p, "Кнопка_Розібрати", new Vector3(0.07f, 0.085f, 0), "Розібрати", red, false);
        UnityEventTools.AddPersistentListener(reset.onPressed, stand.ResetParts);

        var rgb = Button(p, "Тумблер_RGB", new Vector3(-0.07f, -0.015f, 0), "Підсвітка RGB", white, true);
        UnityEventTools.AddPersistentListener(rgb.onToggled, stand.SetRgb);
        var fan = Button(p, "Тумблер_Вентилятор", new Vector3(0.07f, -0.015f, 0), "Вентилятор", white, true);
        UnityEventTools.AddPersistentListener(fan.onToggled, stand.SetFan);

        // Слайдер обертів вентилятора
        var sl = BuildKit.Empty("Слайдер_Оберти", p, new Vector3(0, -0.11f, 0)).transform;
        BuildKit.Box("Напрямна", sl, new Vector3(0, 0, -0.003f), new Vector3(0.22f, 0.008f, 0.006f), slotMat, false);
        var knob = BuildKit.Box("Повзунок", sl, new Vector3(0, 0, -0.01f), new Vector3(0.02f, 0.032f, 0.014f), white, false);
        Text3D("Підпис", sl, new Vector3(0, -0.035f, -0.001f), "Оберти вентилятора", 0.16f, new Vector2(0.24f, 0.02f));
        var slider = sl.gameObject.AddComponent<PokeSlider3D>();
        slider.label = "Оберти вентилятора";
        slider.knob = knob.transform;
        slider.knobRenderer = knob.GetComponent<Renderer>();
        slider.length = 0.2f;
        UnityEventTools.AddPersistentListener(slider.onValueChanged, stand.SetFanSpeed);
    }

    // Об'ємна кнопка: корінь – площина упору, колайдер виступає до користувача на хід кнопки
    static PokeButton3D Button(Transform panel, string name, Vector3 pos, string label, Material capMat, bool toggle)
    {
        const float travel = 0.012f;
        var go = BuildKit.Empty(name, panel, pos);
        var col = go.AddComponent<BoxCollider>();
        col.center = new Vector3(0, 0, -travel / 2 + 0.002f);
        col.size = new Vector3(0.05f, 0.05f, travel + 0.004f);
        var si = go.AddComponent<XRSimpleInteractable>();
        var filter = go.AddComponent<XRPokeFilter>();
        // палець рухається вздовж +Z (від користувача в пульт)
        filter.pokeConfiguration = new PokeThresholdDatumProperty(new PokeThresholdData
        {
            pokeDirection = PokeAxis.Z,
            enablePokeAngleThreshold = true,
            pokeAngleThreshold = 60f,
        });

        BuildKit.Box("Рамка", go.transform, new Vector3(0, 0, -0.002f), new Vector3(0.052f, 0.052f, 0.004f), steel, false);
        var cap = BuildKit.Empty("Ковпачок", go.transform, new Vector3(0, 0, -travel)).transform;
        var b = go.AddComponent<PokeButton3D>();
        b.label = label;
        b.cap = cap;
        b.travel = travel;
        b.toggle = toggle;
        if (toggle)
        {
            // клавіша-перемикач: корпус + важіль, що нахиляється, і світлодіод стану
            BuildKit.Box("Клавіша", cap, Vector3.zero, new Vector3(0.036f, 0.036f, 0.01f), dark, false);
            var lever = BuildKit.Empty("Важіль", cap, new Vector3(0, 0, -0.005f)).transform;
            BuildKit.Box("Ручка", lever, new Vector3(0, 0, -0.008f), new Vector3(0.012f, 0.012f, 0.018f), capMat, false);
            b.lever = lever;
            var led = BuildKit.Prim(PrimitiveType.Sphere, "Світлодіод", go.transform, new Vector3(0.022f, 0.022f, -0.004f), Vector3.one * 0.008f, ledOff, false);
            b.led = led.GetComponent<Renderer>();
        }
        else
        {
            BuildKit.DiscZ("Кнопка", cap, Vector3.zero, 0.04f, 0.012f, capMat);
            BuildKit.DiscZ("Обідок", go.transform, new Vector3(0, 0, -0.003f), 0.046f, 0.003f, steel);
        }
        Text3D("Підпис", go.transform, new Vector3(0, -0.037f, -0.001f), label, 0.16f, new Vector2(0.13f, 0.02f));
        return b;
    }

    static TextMeshPro Text3D(string name, Transform parent, Vector3 pos, string text, float size, Vector2 rect)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        var t = go.AddComponent<TextMeshPro>();
        t.font = BuildKit.Font();
        t.text = text;
        t.fontSize = size;
        t.color = Color.white;
        t.alignment = TextAlignmentOptions.Center;
        t.rectTransform.sizeDelta = rect;
        return t;
    }

    // Панелі: стан рук (ліворуч), журнал подій (над стендом), підказка (праворуч)
    static void BuildPanels()
    {
        var hands = Lab2Builder.WorldPanel("Панель_рук", new Vector3(-0.78f, 1.6f, -0.2f), -35f, new Vector2(560, 300), "", 26);
        hands.transform.parent.parent.gameObject.AddComponent<HandTrackingMonitor>().text = hands;

        var log = Lab2Builder.WorldPanel("Панель_журналу", new Vector3(0.05f, 1.73f, -0.02f), 0f, new Vector2(1000, 170), "", 24);
        log.alignment = TextAlignmentOptions.BottomLeft;
        var events = log.transform.parent.parent.gameObject.AddComponent<EventLog>();
        events.text = log;
        events.maxLines = 5;

        Lab2Builder.WorldPanel("Панель_підказки", new Vector3(1.12f, 1.62f, -0.3f), 40f, new Vector2(540, 280), Help, 26);
    }

    const string Help = "<b>ЛР4 · Взаємодія руками</b>\n<size=80%>" +
                        "Щипок (великий + вказівний) – взяти деталь\n" +
                        "Промінь із долоні + щипок – взяти здалеку\n" +
                        "Піднесіть деталь до слота і розведіть пальці\n" +
                        "Вказівним пальцем – кнопки, тумблери, слайдер\n" +
                        "«Перевірити» – чи зібрано вузол\n" +
                        "«Розібрати» – повернути деталі на полицю</size>";

    [MenuItem("VR Labs/ЛР4 – відкрити сцену і запустити")]
    public static void OpenAndPlay()
    {
        EditorSceneManager.OpenScene(ScenePath);
        EditorApplication.isPlaying = true;
    }
}
