using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.XR.OpenXR.Features;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Attachment;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.UI;

// ЛР6 (варіант 6.2): змішана реальність – passthrough, площини Meta Scene API, системний блок на реальному столі,
// інформаційне вікно на просторовому якорі з відновленням після перезапуску
public static class Lab6Builder
{
    public const string ScenePath = "Assets/Lab6/Scenes/Lab6_MixedReality.unity";
    const float Px = 0.0006f;
    const float ScreenH = 830;

    [MenuItem("VR Labs/ЛР6 – налаштувати Meta XR (passthrough, сцена, якорі)")]
    public static void Setup()
    {
        // Набір функцій Meta XR для OpenXR: через нього OVRPlugin отримує доступ до сесії Unity OpenXR
        // (для обох платформ – інакше Meta SDK під час кожного відкриття проєкту показує запит)
        bool enabled = false;
        foreach (var group in new[] { BuildTargetGroup.Standalone, BuildTargetGroup.Android })
        {
            var fs = OpenXRFeatureSetManager.GetFeatureSetWithId(group, "com.meta.openxr.featureset.metaxr");
            if (fs != null && !fs.isEnabled)
            {
                fs.isEnabled = true;
                OpenXRFeatureSetManager.SetFeaturesFromEnabledFeatureSets(group);
            }
            if (group == BuildTargetGroup.Standalone) enabled = fs != null && fs.isEnabled;
        }
        var s = UnityEngine.XR.OpenXR.OpenXRSettings.GetSettingsForBuildTargetGroup(BuildTargetGroup.Standalone);
        foreach (var f in s.GetFeatures())
            if (f.GetType().Name == "MetaXRFeature") f.enabled = true;
        EditorUtility.SetDirty(s);

        var cfg = OVRProjectConfig.CachedProjectConfig;
        cfg.insightPassthroughSupport = OVRProjectConfig.FeatureSupport.Supported;
        cfg.sceneSupport = OVRProjectConfig.FeatureSupport.Supported;
        cfg.anchorSupport = OVRProjectConfig.AnchorSupport.Enabled;
        cfg.metaXrFeaturePromptDeclined = false;
        OVRProjectConfig.CommitProjectConfig(cfg);
        AssetDatabase.SaveAssets();
        Debug.Log($"ЛР6: Meta XR налаштовано (feature set: {enabled})");
    }

    [MenuItem("VR Labs/ЛР6 – зібрати сцену змішаної реальності")]
    public static void Build()
    {
        Setup();
        BuildKit.EnsureFolder("Assets/Lab6/Scenes");
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        Lighting();

        new GameObject("XR Interaction Manager").AddComponent<XRInteractionManager>();
        new GameObject("EventSystem", typeof(EventSystem), typeof(XRUIInputModule));
        var rig = Lab2Builder.BuildRig(Vector3.zero);
        var cam = rig.GetComponentInChildren<Camera>(true);
        // У MR-сцені немає віртуальної підлоги з колайдером – вимикаємо гравітацію рига, інакше він «падає»
        foreach (var gp in rig.GetComponentsInChildren<UnityEngine.XR.Interaction.Toolkit.Locomotion.Gravity.GravityProvider>(true))
            gp.useGravity = false;
        // Висота голови – від реальної підлоги (як і площини сцени)
        rig.GetComponent<Unity.XR.CoreUtils.XROrigin>().RequestedTrackingOriginMode =
            Unity.XR.CoreUtils.XROrigin.TrackingOriginMode.Floor;
        // Камера для MR: прозорий фон (альфа 0), без HDR і постобробки – інакше альфа-канал втрачається
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0, 0, 0, 0);
        cam.allowHDR = false;
        cam.GetUniversalAdditionalCameraData().renderPostProcessing = false;

        // OVRManager; passthrough і його шар (underlay) вмикає PassthroughSwitch під час запуску
        var mr = new GameObject("Змішана реальність (OVRManager)");
        var ovr = mr.AddComponent<OVRManager>();
        ovr.isInsightPassthroughEnabled = false;
        ovr.trackingOriginType = OVRManager.TrackingOrigin.FloorLevel;

        var scanner = mr.AddComponent<RoomScanner>();
        scanner.floorMat = PlaneMat("MR_Floor", new Color(0.3f, 0.9f, 0.45f, 0.22f));
        scanner.wallMat = PlaneMat("MR_Wall", new Color(0.35f, 0.6f, 1f, 0.16f));
        scanner.tableMat = PlaneMat("MR_Table", new Color(1f, 0.6f, 0.2f, 0.4f));
        scanner.otherMat = PlaneMat("MR_Other", new Color(0.7f, 0.7f, 0.7f, 0.18f));
        scanner.lineMat = LineMat();
        scanner.font = BuildKit.Font();

        var pc = BuildPc();
        var placement = mr.AddComponent<TablePlacement>();
        placement.scanner = scanner;
        placement.target = pc.transform;
        placement.grab = pc.GetComponent<XRGrabInteractable>();

        var window = BuildWindow(pc.transform, placement);
        BuildTablet(cam.transform, cam, scanner, placement);

        EditorSceneManager.SaveScene(scene, ScenePath);
        BuildKit.AddSceneToBuild(ScenePath);
        AssetDatabase.SaveAssets();
        Debug.Log($"ЛР6: сцену збережено {ScenePath}");
    }

    static void Lighting()
    {
        var sun = new GameObject("Сонце (Directional Light)").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.intensity = 1.1f;
        sun.color = new Color(1f, 0.97f, 0.92f);
        sun.shadows = LightShadows.None;   // тіней на реальних поверхнях немає – без площин-приймачів вони лише заважають
        sun.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        RenderSettings.skybox = null;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.7f, 0.72f, 0.78f);
        RenderSettings.ambientEquatorColor = new Color(0.55f, 0.55f, 0.57f);
        RenderSettings.ambientGroundColor = new Color(0.3f, 0.28f, 0.26f);
    }

    static Material PlaneMat(string name, Color c)
    {
        var m = Lab2Builder.TransparentMat(name, c);
        m.SetFloat("_Cull", 0f);   // видно з обох боків
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material LineMat()
    {
        const string path = "Assets/Common/Materials/MR_Line.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m)
        {
            m = new Material(Shader.Find("Sprites/Default"));
            AssetDatabase.CreateAsset(m, path);
        }
        return m;
    }

    // Системний блок, який можна взяти променем і поставити в інше місце столу
    static GameObject BuildPc()
    {
        var pc = (GameObject)PrefabUtility.InstantiatePrefab(PcModels.Load(PcModels.CasePath));
        pc.name = "Системний блок";
        var rb = pc.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;
        var g = pc.AddComponent<XRGrabInteractable>();
        g.movementType = XRBaseInteractable.MovementType.Kinematic;
        g.throwOnDetach = false;
        g.trackRotation = false;
        g.farAttachMode = InteractableFarAttachMode.Far;   // залишається на відстані, рухається за променем
        pc.transform.position = new Vector3(0, 0.75f, 1f);
        return pc;
    }

    // ---------- Інформаційне вікно на якорі ----------
    static AnchoredWindow BuildWindow(Transform pc, TablePlacement placement)
    {
        const float W = 620, H = 440;
        var root = new GameObject("Інфовікно (якір)");
        var rb = root.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;
        var frameMat = BuildKit.Mat("Tablet_Frame", new Color(0.13f, 0.14f, 0.16f), 0.6f, 0.2f);
        BuildKit.Box("Рамка", root.transform, new Vector3(0, 0, 0.006f), new Vector3(W * Px + 0.02f, H * Px + 0.02f, 0.01f), frameMat);
        // ручка під вікном – за неї зручно тягнути променем
        BuildKit.Box("Ручка", root.transform, new Vector3(0, -H * Px / 2 - 0.03f, 0.006f), new Vector3(0.12f, 0.018f, 0.018f),
            BuildKit.Mat("MR_Handle", new Color(0.9f, 0.9f, 0.9f), 0.5f));

        var canvas = UiKit.WorldCanvas("Екран", root.transform, new Vector2(W, H), Px);
        var s = UiKit.Img(UiKit.Stretch(canvas.transform, "Фон").gameObject, UiKit.Panel, true, false).transform;
        var badge = UiKit.Box(s, "Значок_якоря", 24, 22, 22, 22, new Color(0.45f, 0.5f, 0.58f));
        UiKit.Label(s, "Заголовок", "<b>Системний блок ПК</b>", 58, 10, 540, 46, 30);
        UiKit.Label(s, "Опис",
            "Корпус ATX Midi Tower · 420×450×210 мм\n" +
            "Слоти: процесор, 2× DIMM, PCIe x16, відсік БЖ\n" +
            "<color=#9FB3C8>Стоїть на реальному столі (якір TABLE)</color>",
            24, 60, 580, 110, 22, TextAlignmentOptions.TopLeft);
        UiKit.Box(s, "Розділювач", 24, 172, 572, 2, new Color(1, 1, 1, 0.12f));
        var status = UiKit.Label(s, "Статус", "", 24, 182, 572, 60, 21, TextAlignmentOptions.TopLeft);
        var details = UiKit.Label(s, "Деталі", "", 24, 244, 572, 96, 17, TextAlignmentOptions.TopLeft, UiKit.Muted);
        var pin = UiKit.Button(s, "Кнопка_закріпити", "Закріпити якорем", 24, 356, 230, 62, UiKit.Accent, 22);
        var near = UiKit.Button(s, "Кнопка_біля_ПК", "Біля ПК", 266, 356, 150, 62, size: 22);
        var erase = UiKit.Button(s, "Кнопка_стерти", "Стерти якір", 428, 356, 168, 62, new Color(0.62f, 0.22f, 0.22f), 22);

        var g = root.AddComponent<XRGrabInteractable>();
        g.movementType = XRBaseInteractable.MovementType.Kinematic;
        g.throwOnDetach = false;
        g.trackRotation = false;
        g.farAttachMode = InteractableFarAttachMode.Far;

        var link = new GameObject("Лінія_до_ПК").AddComponent<LineRenderer>();
        link.transform.SetParent(root.transform, false);
        link.positionCount = 2;
        link.widthMultiplier = 0.004f;
        link.sharedMaterial = LineMat();
        link.startColor = link.endColor = new Color(0.6f, 0.8f, 1f, 0.8f);

        var w = root.AddComponent<AnchoredWindow>();
        w.follow = pc;
        w.placement = placement;
        w.grab = g;
        w.pinButton = pin;
        w.eraseButton = erase;
        w.nearButton = near;
        w.status = status;
        w.details = details;
        w.pinBadge = badge;
        w.link = link;
        root.transform.position = new Vector3(0.45f, 1.2f, 1f);
        return w;
    }

    // ---------- Планшет керування ----------
    static void BuildTablet(Transform head, Camera cam, RoomScanner scanner, TablePlacement placement)
    {
        var root = new GameObject("Планшет");
        var frameMat = BuildKit.Mat("Tablet_Frame", new Color(0.13f, 0.14f, 0.16f), 0.6f, 0.2f);
        BuildKit.Box("Корпус_планшета", root.transform, new Vector3(0, 0, 0.006f), new Vector3(1000 * Px + 0.03f, ScreenH * Px + 0.03f, 0.01f), frameMat, false);

        var canvas = UiKit.WorldCanvas("Екран", root.transform, new Vector2(1000, ScreenH), Px);
        var screen = UiKit.Img(UiKit.Stretch(canvas.transform, "Фон").gameObject, UiKit.Panel, true, false).transform;
        UiKit.Label(screen, "Заголовок", "<b>Планшет техніка</b>  <size=70%><color=#9FB3C8>ЛР6 · MR</color></size>", 30, 14, 480, 50, 32);
        var tabs = new[]
        {
            UiKit.Button(screen, "Вкладка_MR", "Змішана реальність", 540, 14, 270, 52, size: 24),
            UiKit.Button(screen, "Вкладка_довідка", "Довідка", 830, 14, 140, 52, size: 24),
        };
        UiKit.Box(screen, "Розділювач", 30, 78, 940, 2, new Color(1, 1, 1, 0.12f));

        var mrPage = UiKit.Rect(screen, "Сторінка_MR", 0, 90, 1000, 560);
        var helpPage = UiKit.Rect(screen, "Сторінка_довідка", 0, 90, 1000, 560);
        BuildMrPage(mrPage, cam, scanner, placement);
        BuildHelp(helpPage);

        // журнал подій унизу екрана – видно на обох вкладках
        UiKit.Box(screen, "Розділювач_журналу", 30, 655, 940, 2, new Color(1, 1, 1, 0.12f));
        var log = UiKit.Label(screen, "Журнал", "", 30, 664, 940, 150, 18, TextAlignmentOptions.BottomLeft);
        var events = root.AddComponent<EventLog>();
        events.text = log;
        events.maxLines = 6;

        var menu = new GameObject("Керування_планшетом").AddComponent<TabletMenu>();
        menu.tablet = root;
        menu.head = head;
        menu.pages = new[] { mrPage.gameObject, helpPage.gameObject };
        menu.tabs = tabs;
        var presses = menu.gameObject.AddComponent<UiPressLog>();
        presses.root = root.transform;
        menu.gameObject.AddComponent<PokePriority>().screen = (RectTransform)canvas.transform;
        root.transform.SetPositionAndRotation(new Vector3(0.1f, 1.45f, 0.55f), Quaternion.Euler(20, 0, 0));
    }

    static TextMeshProUGUI Header(Transform p, string name, string text, float y)
        => UiKit.Label(p, name, $"<b>{text}</b>", 30, y, 940, 34, 24, color: new Color(0.55f, 0.78f, 1f));

    static void BuildMrPage(RectTransform p, Camera cam, RoomScanner scanner, TablePlacement placement)
    {
        Header(p, "Розділ_passthrough", "1 · Passthrough – реальне оточення", 0);
        var pt = p.gameObject.AddComponent<PassthroughSwitch>();
        pt.cam = cam;
        pt.toggle = UiKit.Toggle(p, "Перемикач_passthrough", "Passthrough", 30, 40, 260);
        pt.toggle.isOn = false;
        UiKit.Label(p, "Підпис_непрозорість", "Непрозорість відео", 330, 40, 230, 50, 22, color: UiKit.Muted);
        pt.opacity = UiKit.Slider(p, "Повзунок_непрозорість", 570, 44, 400, 42, 0f, 1f);
        pt.opacity.wholeNumbers = false;
        pt.opacity.value = 1f;
        pt.status = UiKit.Label(p, "Стан_passthrough", "", 30, 96, 940, 32, 18, color: UiKit.Muted);

        Header(p, "Розділ_сцена", "2 · Сцена приміщення (Meta Scene API)", 140);
        scanner.summary = UiKit.Label(p, "Зведення_сцени", "", 30, 178, 940, 120, 21, TextAlignmentOptions.TopLeft);
        scanner.showToggle = UiKit.Toggle(p, "Перемикач_площини", "Показати площини", 30, 302, 300);
        scanner.showToggle.isOn = true;
        scanner.reloadButton = UiKit.Button(p, "Кнопка_зчитати", "Зчитати знову", 360, 300, 230, 54, size: 22);

        Header(p, "Розділ_стіл", "3 · Віртуальний об'єкт на реальному столі", 375);
        placement.status = UiKit.Label(p, "Стан_стіл", "", 30, 412, 940, 60, 20, TextAlignmentOptions.TopLeft);
        placement.placeButton = UiKit.Button(p, "Кнопка_на_стіл", "Поставити ПК в центр столу", 30, 480, 340, 56, UiKit.Accent, 21);
        var restart = p.gameObject.AddComponent<PlayModeRestart>();
        var brown = new Color(0.55f, 0.36f, 0.12f);
        restart.sceneButton = UiKit.Button(p, "Кнопка_перезапуск_сцени", "Перезапустити сцену", 385, 480, 270, 56, brown, 21);
        restart.playButton = UiKit.Button(p, "Кнопка_перезапуск", "Перезапустити Play Mode", 670, 480, 300, 56, brown, 21);
    }

    static void BuildHelp(RectTransform p)
    {
        UiKit.Label(p, "Довідка", "<b>Змішана реальність</b>\n" +
            "• Passthrough – відео реальної кімнати під віртуальними об'єктами (фон камери прозорий); " +
            "на шоломі вмикається зі стартом, у симуляторі вимкнено (шар зупиняє його в'юпорт)\n" +
            "• Площини: зелена – підлога, сині – стіни, помаранчева – стіл, сірі – інші меблі\n" +
            "• Системний блок стоїть на стільниці реального столу; Grip – взяти, відпустити над столом\n" +
            "• «Перезапустити сцену» – сцена створюється з нуля; «Перезапустити Play Mode» – Stop і новий Play\n" +
            "• Інфовікно: «Закріпити якорем» – просторовий якір + збереження; після перезапуску " +
            "сцени вікно відновлюється на тому самому місці; «Стерти якір» – скинути\n\n" +
            "<b>Керування в симуляторі</b>\n" +
            "• WASD / R / F – рух голови, стрілки – поворот; N (Y/B) – планшет\n" +
            "• Промінь контролера + T (тригер) – кнопки, U (Grip) – взяти об'єкт",
            30, 10, 940, 540, 23, TextAlignmentOptions.TopLeft);
    }

    [MenuItem("VR Labs/ЛР6 – відкрити сцену і запустити")]
    public static void OpenAndPlay()
    {
        EditorSceneManager.OpenScene(ScenePath);
        EditorApplication.isPlaying = true;
    }
}
