using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Приміщення майстерні: підлога, стіни, освітлення, робочий стіл, стенд, перешкоди (спільне для всіх лабораторних)
public static class WorkshopBuilder
{
    public const float BenchTop = 0.8f;                         // висота стільниці
    public static readonly Vector3 BenchPos = new Vector3(0f, 0f, 1.0f);
    public static readonly Vector3 CasePos = new Vector3(0.42f, BenchTop, 1.12f);
    public static readonly Vector3 MatPos = new Vector3(-0.5f, BenchTop, 0.85f);

    public class Refs
    {
        public Transform root, environment, props, pcCase;
        public GameObject zone;
        public Renderer matRenderer;
    }

    public static Refs Build()
    {
        BuildKit.EnsureTag("Floor");
        var r = new Refs();
        r.root = new GameObject("Майстерня").transform;
        r.environment = BuildKit.Empty("Приміщення", r.root, Vector3.zero).transform;
        r.props = BuildKit.Empty("Обладнання", r.root, Vector3.zero).transform;

        var floor = BuildKit.Mat("Floor_Concrete", new Color(0.42f, 0.43f, 0.45f), 0.25f);
        var wall = BuildKit.Mat("Wall_Paint", new Color(0.78f, 0.8f, 0.82f), 0.1f);
        var wallLow = BuildKit.Mat("Wall_Panel", new Color(0.25f, 0.4f, 0.5f), 0.2f);
        var yellow = BuildKit.Mat("Safety_Yellow", new Color(0.95f, 0.78f, 0.1f), 0.3f);
        var wood = BuildKit.Mat("Wood_Bench", new Color(0.55f, 0.38f, 0.22f), 0.35f);
        var steel = BuildKit.Mat("Steel_Frame", new Color(0.3f, 0.32f, 0.35f), 0.5f, 0.4f);
        var crate = BuildKit.Mat("Crate_Wood", new Color(0.62f, 0.47f, 0.28f), 0.2f);
        var carton = BuildKit.Mat("Carton", new Color(0.72f, 0.58f, 0.4f), 0.15f);
        var matBlue = BuildKit.Mat("Mat_Antistatic", new Color(0.12f, 0.22f, 0.45f), 0.15f);
        var board = BuildKit.Mat("Board_Dark", new Color(0.1f, 0.12f, 0.15f), 0.3f);

        // Підлога і стіни 8 × 6 × 3 м
        var t = r.environment;
        var f = BuildKit.Box("Підлога", t, new Vector3(0, -0.05f, 0), new Vector3(8f, 0.1f, 6f), floor);
        f.tag = "Floor";
        f.isStatic = true;
        BuildKit.Box("Стіна_задня", t, new Vector3(0, 1.5f, 3.1f), new Vector3(8.4f, 3f, 0.2f), wall).isStatic = true;
        BuildKit.Box("Стіна_передня", t, new Vector3(0, 1.5f, -3.1f), new Vector3(8.4f, 3f, 0.2f), wall).isStatic = true;
        BuildKit.Box("Стіна_ліва", t, new Vector3(-4.1f, 1.5f, 0), new Vector3(0.2f, 3f, 6f), wall).isStatic = true;
        BuildKit.Box("Стіна_права", t, new Vector3(4.1f, 1.5f, 0), new Vector3(0.2f, 3f, 6f), wall).isStatic = true;
        BuildKit.Box("Панель_задня", t, new Vector3(0, 0.5f, 2.995f), new Vector3(8f, 1f, 0.01f), wallLow, false);
        BuildKit.Box("Панель_ліва", t, new Vector3(-3.995f, 0.5f, 0), new Vector3(0.01f, 1f, 6f), wallLow, false);
        BuildKit.Box("Панель_права", t, new Vector3(3.995f, 0.5f, 0), new Vector3(0.01f, 1f, 6f), wallLow, false);
        // жовта розмітка робочої зони
        BuildKit.Box("Розмітка_1", t, new Vector3(0, 0.001f, 0.35f), new Vector3(2.6f, 0.002f, 0.06f), yellow, false);
        BuildKit.Box("Розмітка_2", t, new Vector3(-1.3f, 0.001f, 1.4f), new Vector3(0.06f, 0.002f, 2.1f), yellow, false);
        BuildKit.Box("Розмітка_3", t, new Vector3(1.3f, 0.001f, 1.4f), new Vector3(0.06f, 0.002f, 2.1f), yellow, false);

        // Робочий стіл 1.8 × 0.8 м
        var bench = BuildKit.Empty("Робочий_стіл", r.props, BenchPos).transform;
        BuildKit.Box("Стільниця", bench, new Vector3(0, BenchTop - 0.025f, 0), new Vector3(1.8f, 0.05f, 0.8f), wood).isStatic = true;
        for (int i = 0; i < 4; i++)
        {
            float x = (i % 2 == 0 ? -1 : 1) * 0.85f, z = (i < 2 ? -1 : 1) * 0.35f;
            BuildKit.Box($"Ніжка_{i + 1}", bench, new Vector3(x, (BenchTop - 0.05f) / 2, z), new Vector3(0.05f, BenchTop - 0.05f, 0.05f), steel).isStatic = true;
        }
        BuildKit.Box("Полиця", bench, new Vector3(0, 0.2f, 0.05f), new Vector3(1.7f, 0.03f, 0.6f), steel).isStatic = true;
        BuildKit.Box("Екран", bench, new Vector3(0, BenchTop + 0.35f, 0.39f), new Vector3(1.8f, 0.7f, 0.02f), board).isStatic = true;

        // Антистатичний килимок + зона-тригер над ним
        var mat = BuildKit.Box("Антистатичний_килимок", r.props, MatPos + new Vector3(0, 0.002f, 0), new Vector3(0.5f, 0.004f, 0.36f), matBlue);
        r.matRenderer = mat.GetComponent<Renderer>();
        r.zone = new GameObject("Зона_перевірки (тригер)");
        r.zone.transform.SetParent(r.props, false);
        r.zone.transform.localPosition = MatPos + new Vector3(0, 0.07f, 0);
        var zc = r.zone.AddComponent<BoxCollider>();
        zc.size = new Vector3(0.48f, 0.13f, 0.34f);
        zc.isTrigger = true;

        // Стенд (стелаж) з коробками деталей біля лівої стіни
        var stand = BuildKit.Empty("Стенд", r.props, new Vector3(-3.55f, 0, 1.2f)).transform;
        for (int i = 0; i < 4; i++)
        {
            float x = (i % 2 == 0 ? -1 : 1) * 0.18f, z = (i < 2 ? -1 : 1) * 0.6f;
            BuildKit.Box($"Стійка_{i + 1}", stand, new Vector3(x, 0.9f, z), new Vector3(0.04f, 1.8f, 0.04f), steel).isStatic = true;
        }
        for (int i = 0; i < 4; i++)
            BuildKit.Box($"Полиця_{i + 1}", stand, new Vector3(0, 0.25f + i * 0.5f, 0), new Vector3(0.4f, 0.025f, 1.24f), steel).isStatic = true;
        for (int i = 0; i < 5; i++)
            BuildKit.Box($"Коробка_{i + 1}", stand, new Vector3(0, 0.27f + (i % 3) * 0.5f + 0.09f, -0.4f + i * 0.2f), new Vector3(0.3f, 0.18f, 0.16f), carton);

        // Перешкоди на підлозі: статичні ящики та рухома коробка з фізикою
        BuildKit.Box("Ящик_1", r.props, new Vector3(2.6f, 0.3f, 2.2f), new Vector3(0.6f, 0.6f, 0.6f), crate).isStatic = true;
        BuildKit.Box("Ящик_2", r.props, new Vector3(3.3f, 0.25f, 1.6f), new Vector3(0.5f, 0.5f, 0.5f), crate).isStatic = true;
        var box = BuildKit.Box("Коробка_від_ПК", r.props, new Vector3(1.7f, 0.2f, 0.2f), new Vector3(0.5f, 0.4f, 0.3f), carton);
        var rb = box.AddComponent<Rigidbody>();
        rb.mass = 2.5f;
        rb.interpolation = RigidbodyInterpolation.Interpolate;

        // Інформаційна дошка на задній стіні
        var title = new GameObject("Напис_на_стіні");
        title.transform.SetParent(r.environment, false);
        title.transform.localPosition = new Vector3(0, 2.45f, 2.98f);
        var tmp = title.AddComponent<TextMeshPro>();
        tmp.font = BuildKit.Font();
        tmp.text = "Тренажер складання системного блоку ПК";
        tmp.fontSize = 3.2f;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = new Color(0.12f, 0.2f, 0.3f);
        tmp.rectTransform.sizeDelta = new Vector2(7.6f, 0.8f);

        // Корпус ПК на столі (відкритим боком до користувача)
        var casePrefab = PcModels.Load(PcModels.CasePath);
        var pc = (GameObject)PrefabUtility.InstantiatePrefab(casePrefab, r.props);
        pc.transform.localPosition = CasePos;
        r.pcCase = pc.transform;

        return r;
    }

    public static void Lighting()
    {
        // Сонце (directional) + лампа над столом
        var sun = Object.FindFirstObjectByType<Light>();
        if (!sun) sun = new GameObject("Directional Light").AddComponent<Light>();
        sun.name = "Сонце (Directional Light)";
        sun.type = LightType.Directional;
        sun.intensity = 1.1f;
        sun.color = new Color(1f, 0.96f, 0.9f);
        sun.shadows = LightShadows.Soft;
        sun.transform.rotation = Quaternion.Euler(55f, -35f, 0f);

        var lamp = new GameObject("Лампа над столом").AddComponent<Light>();
        lamp.type = LightType.Point;
        lamp.range = 4.5f;
        lamp.intensity = 2.2f;
        lamp.color = new Color(1f, 0.93f, 0.82f);
        lamp.shadows = LightShadows.None; // тіні дає сонце; точкове світло з тінями – 6 карт тіней
        lamp.transform.position = new Vector3(0f, 2.5f, 0.8f);

        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.62f, 0.66f, 0.74f);
        RenderSettings.ambientEquatorColor = new Color(0.48f, 0.48f, 0.5f);
        RenderSettings.ambientGroundColor = new Color(0.26f, 0.24f, 0.22f);

        // Глобальний об'єм постобробки (тонмапінг, bloom) з шаблону URP
        var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/Settings/SampleSceneProfile.asset");
        if (profile)
        {
            var vol = new GameObject("Global Volume").AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = profile;
        }
    }

    public static void SetupCamera(Camera cam)
    {
        cam.nearClipPlane = 0.02f;
        cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
    }
}
