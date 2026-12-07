using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Attachment;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Comfort;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;

// ЛР2: VR-сцена майстерні – XR Origin, телепорт і плавний рух з віньєткою, захоплення деталей, сокети в корпусі
public static class Lab2Builder
{
    public const string ScenePath = "Assets/Lab2/Scenes/Lab2_VR.unity";
    public const string Starter = "Assets/Samples/XR Interaction Toolkit/3.7.0/Starter Assets";
    public const int TeleportLayer = 31;

    [MenuItem("VR Labs/ЛР2 – зібрати VR-сцену")]
    public static void Build()
    {
        EnsureTeleportLayer();
        BuildKit.EnsureFolder("Assets/Lab2/Scenes");
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        WorkshopBuilder.Lighting();
        var w = WorkshopBuilder.Build();
        w.zone.AddComponent<InspectionZone>().indicator = w.matRenderer;

        new GameObject("XR Interaction Manager").AddComponent<XRInteractionManager>();
        var rig = BuildRig(new Vector3(0f, 0f, 0.15f));
        BuildTeleport(w);
        var parts = BuildParts();
        BuildSockets(w.pcCase);
        BuildPanels();

        EditorSceneManager.SaveScene(scene, ScenePath);
        BuildKit.AddSceneToBuild(ScenePath);
        AssetDatabase.SaveAssets();
        Debug.Log($"ЛР2: сцену збережено {ScenePath} (деталей: {parts})");
    }

    // Шар взаємодії 31 = Teleport (як у Starter Assets XRI)
    public static void EnsureTeleportLayer()
    {
        // клас налаштувань внутрішній у пакеті XRI – доступ через рефлексію
        const System.Reflection.BindingFlags any = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Instance |
                                                   System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic |
                                                   System.Reflection.BindingFlags.FlattenHierarchy;
        var type = typeof(XRInteractionManager).Assembly.GetType("UnityEngine.XR.Interaction.Toolkit.InteractionLayerSettings");
        var s = (Object)type.GetProperty("Instance", any).GetValue(null);
        type.GetMethod("SetLayerNameAt", any).Invoke(s, new object[] { TeleportLayer, "Teleport" });
        EditorUtility.SetDirty(s);
    }

    public static GameObject BuildRig(Vector3 pos)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Starter + "/Prefabs/XR Origin (XR Rig).prefab");
        var rig = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        rig.transform.position = pos;
        var cam = rig.GetComponentInChildren<Camera>(true);
        WorkshopBuilder.SetupCamera(cam);

        // Віньєтка комфорту під час руху, поворотів і телепорту
        var vigPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Starter + "/TunnelingVignette/TunnelingVignette.prefab");
        var vig = (GameObject)PrefabUtility.InstantiatePrefab(vigPrefab, cam.transform);
        var ctrl = vig.GetComponent<TunnelingVignetteController>();
        ctrl.locomotionVignetteProviders.Clear();
        foreach (var p in rig.GetComponentsInChildren<LocomotionProvider>(true))
        {
            string t = p.GetType().Name;
            bool move = t.Contains("Move") && !t.Contains("Grab");
            if (move || t.Contains("Turn") || t.Contains("Teleportation"))
                ctrl.locomotionVignetteProviders.Add(new LocomotionVignetteProvider
                    { locomotionProvider = p, enabled = true });
        }
        return rig;
    }

    public static void BuildTeleport(WorkshopBuilder.Refs w)
    {
        // Уся підлога – Teleportation Area
        var floor = w.environment.Find("Підлога").gameObject;
        var area = floor.AddComponent<TeleportationArea>();
        area.interactionLayers = InteractionLayerMask.GetMask("Teleport");

        // Якорі телепорту: перед столом, біля стенда, у кутку кімнати
        var anchors = BuildKit.Empty("Якорі телепорту", w.root, Vector3.zero).transform;
        var anchor = AssetDatabase.LoadAssetAtPath<GameObject>(Starter + "/DemoAssets/Prefabs/Teleport/Teleport Anchor.prefab");
        void Anchor(string name, Vector3 pos, float yaw)
        {
            var a = (GameObject)PrefabUtility.InstantiatePrefab(anchor, anchors);
            a.name = name;
            a.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
        }
        Anchor("Якір_стіл", new Vector3(0f, 0f, 0.15f), 0f);
        Anchor("Якір_стенд", new Vector3(-2.75f, 0f, 1.2f), -90f);
        Anchor("Якір_вхід", new Vector3(2.4f, 0f, -1.8f), -45f);
    }

    public static int BuildParts()
    {
        var root = BuildKit.Empty("Деталі", null, Vector3.zero).transform;
        float y = WorkshopBuilder.BenchTop;
        Grabbable(PcModels.RamPath, root, new Vector3(-0.05f, y + 0.004f, 0.78f), new Vector3(90f, 20f, 0f));
        Grabbable(PcModels.RamPath, root, new Vector3(0.0f, y + 0.004f, 0.88f), new Vector3(90f, 15f, 0f));
        Grabbable(PcModels.GpuPath, root, new Vector3(-0.1f, y + 0.005f, 1.18f), new Vector3(90f, -10f, 0f));
        Grabbable(PcModels.CpuPath, root, new Vector3(0.18f, y + 0.001f, 0.8f), new Vector3(0f, 30f, 0f));
        Grabbable(PcModels.PsuPath, root, new Vector3(-0.72f, y + 0.001f, 1.25f), new Vector3(0f, 10f, 0f));
        return root.childCount;
    }

    public static GameObject Grabbable(string prefabPath, Transform parent, Vector3 pos, Vector3 euler)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(PcModels.Load(prefabPath), parent);
        go.transform.SetPositionAndRotation(pos, Quaternion.Euler(euler));
        var g = go.AddComponent<XRGrabInteractable>();
        g.useDynamicAttach = true;          // береться в тому місці, де торкнулися
        g.throwOnDetach = true;             // кидок зі швидкістю руки
        g.movementType = XRBaseInteractable.MovementType.Instantaneous;
        g.farAttachMode = InteractableFarAttachMode.Near;   // взята променем деталь притягується до руки
        go.AddComponent<GrabLogger>();
        return go;
    }

    public static void BuildSockets(Transform pcCase)
    {
        var hover = TransparentMat("Socket_Hover", new Color(0.3f, 0.8f, 1f, 0.35f));
        var dot = BuildKit.Mat("Slot_Indicator", Color.white, 0.5f, 0f, Color.white * 0.6f);
        var slots = pcCase.Find("Точки_встановлення");
        void Socket(string slot, PcPart.PartType type, string label, float radius)
        {
            var t = slots.Find(slot);
            var col = t.gameObject.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = radius;
            var s = t.gameObject.AddComponent<PartSocket>();
            s.accepts = type;
            s.slotName = label;
            s.interactableHoverMeshMaterial = hover;
            s.interactableCantHoverMeshMaterial = hover;
            s.recycleDelayTime = 0.5f;
            var ind = BuildKit.Prim(PrimitiveType.Sphere, "Індикатор", t, Vector3.zero, Vector3.one * 0.012f, dot, false);
            s.indicator = ind.GetComponent<Renderer>();
            t.gameObject.AddComponent<SocketHint>();
        }
        Socket("Slot_CPU", PcPart.PartType.Cpu, "сокет процесора", 0.04f);
        Socket("Slot_RAM_1", PcPart.PartType.Ram, "слот DIMM 1", 0.035f);
        Socket("Slot_RAM_2", PcPart.PartType.Ram, "слот DIMM 2", 0.035f);
        Socket("Slot_GPU", PcPart.PartType.Gpu, "слот PCIe x16", 0.07f);
        Socket("Slot_PSU", PcPart.PartType.Psu, "відсік блока живлення", 0.09f);
    }

    public static Material TransparentMat(string name, Color c)
    {
        string path = $"Assets/Common/Materials/{name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            AssetDatabase.CreateAsset(m, path);
        }
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_Blend", 0f);
        m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_ZWrite", 0f);
        m.SetOverrideTag("RenderType", "Transparent");
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        m.SetColor("_BaseColor", c);
        EditorUtility.SetDirty(m);
        return m;
    }

    // Панелі у світовому просторі: підказка з керуванням і журнал подій (екранний HUD у шоломі не видно)
    public static TextMeshProUGUI BuildPanels(string help = null)
    {
        help ??= "<b>ЛР2 · VR-майстерня</b>\n<size=75%>" +
                 "Лівий стік – плавний рух (з віньєткою)\n" +
                 "Правий стік вперед – телепорт, вбік – поворот\n" +
                 "Промінь на деталь (підсвітиться) + Grip – взяти\n" +
                 "Відпустити Grip у русі – кинути\n" +
                 "Піднесіть деталь до корпусу – вона встане у свій слот</size>";
        WorldPanel("Панель_підказки", new Vector3(-1.3f, 1.45f, 1.05f), -40f, new Vector2(620, 300), help, 30);
        var log = WorldPanel("Панель_журналу", new Vector3(-0.42f, 1.3f, 1.365f), 0f, new Vector2(820, 380), "", 34);
        log.alignment = TextAlignmentOptions.BottomLeft;
        var events = log.transform.parent.parent.gameObject.AddComponent<EventLog>();
        events.text = log;
        events.maxLines = 6;
        return log;
    }

    public static TextMeshProUGUI WorldPanel(string name, Vector3 pos, float yaw, Vector2 size, string text, float fontSize)
    {
        var go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler));
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        var rt = (RectTransform)go.transform;
        rt.sizeDelta = size;
        rt.localScale = Vector3.one * 0.001f;
        rt.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));

        var bg = new GameObject("Фон", typeof(RectTransform), typeof(Image));
        bg.transform.SetParent(go.transform, false);
        var brt = (RectTransform)bg.transform;
        brt.anchorMin = Vector2.zero; brt.anchorMax = Vector2.one;
        brt.offsetMin = brt.offsetMax = Vector2.zero;
        bg.GetComponent<Image>().color = new Color(0.04f, 0.06f, 0.09f, 0.85f);

        var tg = new GameObject("Текст", typeof(RectTransform));
        tg.transform.SetParent(bg.transform, false);
        var trt = (RectTransform)tg.transform;
        trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
        trt.offsetMin = new Vector2(20, 16); trt.offsetMax = new Vector2(-20, -16);
        var t = tg.AddComponent<TextMeshProUGUI>();
        t.font = BuildKit.Font();
        t.fontSize = fontSize;
        t.text = text;
        t.color = Color.white;
        t.alignment = TextAlignmentOptions.TopLeft;
        return t;
    }

    [MenuItem("VR Labs/ЛР2 – відкрити сцену і запустити")]
    public static void OpenAndPlay()
    {
        EditorSceneManager.OpenScene(ScenePath);
        EditorApplication.isPlaying = true;
    }
}
