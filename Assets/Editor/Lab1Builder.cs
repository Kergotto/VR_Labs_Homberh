using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// ЛР1: генерація сцени «Майстерня» у звичайному (не XR) режимі
public static class Lab1Builder
{
    public const string ScenePath = "Assets/Lab1/Scenes/Lab1_Workshop.unity";

    [MenuItem("VR Labs/Підготовка проєкту (TMP, теги)")]
    public static void Setup()
    {
        if (!AssetDatabase.IsValidFolder("Assets/TextMesh Pro"))
        {
            string pkg = Path.GetFullPath("Packages/com.unity.ugui/Package Resources/TMP Essential Resources.unitypackage");
            AssetDatabase.ImportPackage(pkg, false);
        }
        BuildKit.EnsureTag("Floor");
        AssetDatabase.SaveAssets();
    }

    [MenuItem("VR Labs/ЛР1 – зібрати сцену")]
    public static void Build()
    {
        BuildKit.Font();
        PcModels.BuildPrefabs();

        BuildKit.EnsureFolder("Assets/Lab1/Scenes");
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        WorkshopBuilder.Lighting();
        var w = WorkshopBuilder.Build();

        // Зона перевірки (OnTriggerEnter)
        var zone = w.zone.AddComponent<InspectionZone>();
        zone.indicator = w.matRenderer;

        // Деталі на столі та на стенді – екземпляри префабів
        var parts = BuildKit.Empty("Деталі", null, Vector3.zero).transform;
        Place(PcModels.RamPath, parts, new Vector3(0.0f, WorkshopBuilder.BenchTop + 0.004f, 0.8f), new Vector3(90f, 20f, 0f));
        Place(PcModels.RamPath, parts, new Vector3(0.04f, WorkshopBuilder.BenchTop + 0.004f, 0.88f), new Vector3(90f, 15f, 0f));
        Place(PcModels.GpuPath, parts, new Vector3(-0.05f, WorkshopBuilder.BenchTop + 0.005f, 1.15f), new Vector3(90f, -10f, 0f));
        Place(PcModels.CpuPath, parts, new Vector3(0.2f, WorkshopBuilder.BenchTop + 0.001f, 0.82f), new Vector3(0f, 30f, 0f));
        Place(PcModels.PsuPath, parts, new Vector3(-0.7f, WorkshopBuilder.BenchTop + 0.001f, 1.27f), new Vector3(0f, 10f, 0f));

        // Камера з керуванням і взаємодією
        var cam = Camera.main;
        cam.name = "Main Camera (тестова)";
        cam.transform.position = new Vector3(0f, 1.45f, 0.05f);
        cam.transform.rotation = Quaternion.Euler(32f, 0f, 0f);
        WorkshopBuilder.SetupCamera(cam);
        cam.gameObject.AddComponent<FreeFlyCamera>();
        cam.gameObject.AddComponent<DesktopInteractor>();

        // Спавнер деталей із префабів
        var spawner = new GameObject("Спавнер деталей").AddComponent<PartSpawner>();
        spawner.prefabs = new[]
        {
            PcModels.Load(PcModels.RamPath), PcModels.Load(PcModels.GpuPath),
            PcModels.Load(PcModels.CpuPath), PcModels.Load(PcModels.PsuPath)
        };
        spawner.spawnPoint = BuildKit.Empty("Точка появи", spawner.transform, new Vector3(0.05f, 1.1f, 1.0f)).transform;

        BuildHud();

        EditorSceneManager.SaveScene(scene, ScenePath);
        BuildKit.AddSceneToBuild(ScenePath);
        AssetDatabase.SaveAssets();
        Debug.Log("ЛР1: сцену збережено " + ScenePath);
    }

    static GameObject Place(string prefabPath, Transform parent, Vector3 pos, Vector3 euler)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(PcModels.Load(prefabPath), parent);
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(euler);
        return go;
    }

    static void BuildHud()
    {
        var canvasGo = new GameObject("HUD", typeof(Canvas), typeof(CanvasScaler));
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        var help = Panel(canvasGo.transform, "Підказка", new Vector2(0, 1), new Vector2(20, -20), new Vector2(760, 215));
        Text(help, "<b>ЛР1 · Майстерня складання ПК</b>\n" +
                   "<size=80%>WASD – рух · Q/E – вниз/вгору · Shift – швидше\n" +
                   "ПКМ + миша – огляд\n" +
                   "ЛКМ – штовхнути деталь\n" +
                   "F – взяти/покласти · ЛКМ з деталлю – кинути · коліщатко – відстань\n" +
                   "1–4 – нова деталь з префаба (RAM, GPU, CPU, БЖ) · R – прибрати</size>", 26);

        var logPanel = Panel(canvasGo.transform, "Журнал", new Vector2(0, 0), new Vector2(20, 20), new Vector2(820, 250));
        var log = Text(logPanel, "", 22);
        log.alignment = TextAlignmentOptions.BottomLeft;
        canvasGo.AddComponent<EventLog>().text = log;
    }

    static Transform Panel(Transform parent, string name, Vector2 anchor, Vector2 offset, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
        rt.anchoredPosition = new Vector2(anchor.x == 0 ? offset.x : -offset.x, anchor.y == 0 ? offset.y : offset.y);
        rt.sizeDelta = size;
        go.GetComponent<Image>().color = new Color(0.04f, 0.06f, 0.09f, 0.72f);
        return go.transform;
    }

    static TextMeshProUGUI Text(Transform parent, string text, float size)
    {
        var go = new GameObject("Текст", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(16, 12);
        rt.offsetMax = new Vector2(-16, -12);
        var t = go.AddComponent<TextMeshProUGUI>();
        t.font = BuildKit.Font();
        t.text = text;
        t.fontSize = size;
        t.color = Color.white;
        t.alignment = TextAlignmentOptions.TopLeft;
        return t;
    }

    // Знімки сцени для звіту (рендер камерою в PNG)
    [MenuItem("VR Labs/ЛР1 – знімки для звіту")]
    public static void Shots()
    {
        EditorSceneManager.OpenScene(ScenePath);
        string dir = Path.GetFullPath("reports/lab1/img");
        var cam = new GameObject("ShotCam").AddComponent<Camera>();
        WorkshopBuilder.SetupCamera(cam);
        cam.fieldOfView = 55f;

        Shot(cam, new Vector3(3.6f, 2.7f, -2.8f), new Vector3(-1.1f, 0.6f, 1.7f), dir + "/overview.png");
        Shot(cam, new Vector3(0f, 1.45f, 0.05f), new Vector3(0f, 0.78f, 1.1f), dir + "/game_view.png");
        Shot(cam, new Vector3(0.28f, 1.05f, 0.6f), new Vector3(0.42f, 0.98f, 1.2f), dir + "/pc_case.png");
        cam.fieldOfView = 35f;
        Shot(cam, new Vector3(-0.05f, 1.15f, 0.55f), new Vector3(-0.05f, 0.8f, 0.95f), dir + "/parts.png");
        Object.DestroyImmediate(cam.gameObject);
    }

    [MenuItem("VR Labs/ЛР1 – відкрити сцену і запустити")]
    public static void OpenAndPlay()
    {
        EditorSceneManager.OpenScene(ScenePath);
        EditorApplication.isPlaying = true;
    }

    // Перевірка точок встановлення: ставить деталі у слоти корпусу та робить знімок (сцену не зберігає)
    public static void SlotCheck()
    {
        EditorSceneManager.OpenScene(ScenePath);
        var pc = GameObject.Find("PC_Case").transform;
        void Put(string prefab, string slot)
        {
            var s = pc.Find("Точки_встановлення/" + slot);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(PcModels.Load(prefab));
            go.transform.SetPositionAndRotation(s.position, s.rotation);
        }
        Put(PcModels.CpuPath, "Slot_CPU");
        Put(PcModels.RamPath, "Slot_RAM_1");
        Put(PcModels.RamPath, "Slot_RAM_2");
        Put(PcModels.GpuPath, "Slot_GPU");
        Put(PcModels.PsuPath, "Slot_PSU");
        var cam = new GameObject("ShotCam").AddComponent<Camera>();
        WorkshopBuilder.SetupCamera(cam);
        cam.fieldOfView = 50f;
        string dir = Path.GetFullPath("reports/lab1/img");
        Shot(cam, new Vector3(0.42f, 1.05f, 0.62f), new Vector3(0.42f, 0.99f, 1.2f), dir + "/slot_check.png");
        Shot(cam, new Vector3(0.95f, 1.2f, 0.75f), new Vector3(0.42f, 0.98f, 1.2f), dir + "/slot_check2.png");
    }

    static void Shot(Camera cam, Vector3 pos, Vector3 lookAt, string path)
    {
        cam.transform.position = pos;
        cam.transform.LookAt(lookAt);
        BuildKit.Capture(cam, path);
    }
}
