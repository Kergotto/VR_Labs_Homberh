using UnityEditor;
using UnityEngine;

// Моделі комплектуючих ПК із примітивів (реальні розміри в метрах) та їх префаби
public static class PcModels
{
    public const string PartDir = "Assets/Common/Prefabs/Parts";
    public const string RamPath = PartDir + "/RAM_DDR5.prefab";
    public const string GpuPath = PartDir + "/GPU.prefab";
    public const string CpuPath = PartDir + "/CPU.prefab";
    public const string PsuPath = PartDir + "/PSU.prefab";
    public const string CasePath = "Assets/Common/Prefabs/PC_Case.prefab";

    static Material pcb, chip, gold, silver, dark, fan, heat, caseMat, caseFront, led, slot, label, psu;

    static void Mats()
    {
        pcb = BuildKit.Mat("PCB_Green", new Color(0.05f, 0.33f, 0.16f), 0.55f);
        chip = BuildKit.Mat("Chip_Black", new Color(0.05f, 0.05f, 0.06f), 0.6f);
        gold = BuildKit.Mat("Gold", new Color(0.93f, 0.72f, 0.28f), 0.8f, 0.6f);
        silver = BuildKit.Mat("Metal_Silver", new Color(0.78f, 0.79f, 0.81f), 0.75f, 0.5f);
        dark = BuildKit.Mat("Metal_Dark", new Color(0.16f, 0.17f, 0.19f), 0.5f, 0.3f);
        fan = BuildKit.Mat("Fan_Black", new Color(0.03f, 0.03f, 0.035f), 0.3f);
        heat = BuildKit.Mat("RAM_Heatsink", new Color(0.62f, 0.1f, 0.12f), 0.6f, 0.4f);
        caseMat = BuildKit.Mat("Case_Grey", new Color(0.36f, 0.37f, 0.4f), 0.45f, 0.2f);
        caseFront = BuildKit.Mat("Case_Front", new Color(0.07f, 0.07f, 0.08f), 0.85f);
        led = BuildKit.Mat("LED_Blue", new Color(0.2f, 0.6f, 1f), 0.9f, 0f, new Color(0.2f, 0.7f, 1.6f));
        slot = BuildKit.Mat("Slot_Black", new Color(0.09f, 0.09f, 0.1f), 0.4f);
        label = BuildKit.Mat("Label_White", new Color(0.9f, 0.9f, 0.88f), 0.2f);
        psu = BuildKit.Mat("PSU_Black", new Color(0.1f, 0.1f, 0.11f), 0.35f, 0.3f);
    }

    static GameObject PartRoot(string name, PcPart.PartType type, string display, string desc, float mass,
        Vector3 colCenter, Vector3 colSize)
    {
        var root = new GameObject(name);
        var rb = root.AddComponent<Rigidbody>();
        rb.mass = mass;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        var col = root.AddComponent<BoxCollider>();
        col.center = colCenter;
        col.size = colSize;
        var part = root.AddComponent<PcPart>();
        part.type = type;
        part.displayName = display;
        part.description = desc;
        return root;
    }

    // Модуль пам'яті у вертикальному положенні: X – довжина, Y – висота (контакти внизу, у точці опори), Z – товщина
    static GameObject Ram()
    {
        var r = PartRoot("RAM_DDR5", PcPart.PartType.Ram, "Оперативна пам'ять DDR5",
            "Модуль DDR5 16 ГБ, 5600 МТ/с. Встановлюється у слот DIMM до клацання фіксаторів.",
            0.04f, new Vector3(0, 0.0165f, 0), new Vector3(0.133f, 0.033f, 0.007f));
        var t = r.transform;
        BuildKit.Box("Плата", t, new Vector3(0, 0.0155f, 0), new Vector3(0.133f, 0.031f, 0.0012f), pcb, false);
        BuildKit.Box("Радіатор_A", t, new Vector3(0, 0.0185f, -0.0019f), new Vector3(0.128f, 0.027f, 0.0025f), heat, false);
        BuildKit.Box("Радіатор_B", t, new Vector3(0, 0.0185f, 0.0019f), new Vector3(0.128f, 0.027f, 0.0025f), heat, false);
        BuildKit.Box("Наліпка", t, new Vector3(-0.02f, 0.02f, -0.0032f), new Vector3(0.05f, 0.012f, 0.0002f), label, false);
        BuildKit.Box("Контакти", t, new Vector3(0, 0.003f, 0), new Vector3(0.122f, 0.006f, 0.0014f), gold, false);
        return r;
    }

    // Відеокарта: X – довжина (кронштейн на -X), Y – висота (роз'єм PCIe внизу, у точці опори), Z – товщина (вентилятори на -Z)
    static GameObject Gpu()
    {
        var r = PartRoot("GPU", PcPart.PartType.Gpu, "Відеокарта",
            "Дискретна відеокарта PCIe 4.0 x16, 8 ГБ GDDR6. Встановлюється у верхній слот PCIe x16.",
            0.9f, new Vector3(0.06f, 0.062f, -0.014f), new Vector3(0.27f, 0.12f, 0.036f));
        var t = r.transform;
        BuildKit.Box("Плата", t, new Vector3(0.06f, 0.06f, 0), new Vector3(0.25f, 0.11f, 0.0016f), pcb, false);
        BuildKit.Box("Бекплейт", t, new Vector3(0.06f, 0.062f, 0.0025f), new Vector3(0.25f, 0.105f, 0.002f), dark, false);
        BuildKit.Box("Кожух", t, new Vector3(0.06f, 0.062f, -0.017f), new Vector3(0.26f, 0.105f, 0.03f), dark, false);
        for (int i = 0; i < 2; i++)
        {
            float x = 0.06f + (i == 0 ? -0.06f : 0.06f);
            BuildKit.DiscZ($"Вентилятор_{i + 1}", t, new Vector3(x, 0.062f, -0.0325f), 0.088f, 0.002f, fan);
            BuildKit.DiscZ($"Маточина_{i + 1}", t, new Vector3(x, 0.062f, -0.0345f), 0.03f, 0.002f, dark);
        }
        BuildKit.Box("Кронштейн", t, new Vector3(-0.072f, 0.06f, -0.008f), new Vector3(0.002f, 0.12f, 0.02f), silver, false);
        BuildKit.Box("Роз'єм_PCIe", t, new Vector3(0, 0.004f, 0), new Vector3(0.085f, 0.008f, 0.0018f), gold, false);
        return r;
    }

    // Процесор: точка опори – центр нижньої площини, кришка (IHS) зверху (+Y)
    static GameObject Cpu()
    {
        var r = PartRoot("CPU", PcPart.PartType.Cpu, "Процесор",
            "Процесор LGA 1700, 6 ядер. Встановлюється у сокет за трикутною міткою, без зусилля.",
            0.05f, new Vector3(0, 0.002f, 0), new Vector3(0.0375f, 0.004f, 0.0375f));
        var t = r.transform;
        BuildKit.Box("Підкладка", t, new Vector3(0, 0.00075f, 0), new Vector3(0.0375f, 0.0015f, 0.0375f), pcb, false);
        BuildKit.Box("Кришка", t, new Vector3(0, 0.0028f, 0), new Vector3(0.03f, 0.0026f, 0.03f), silver, false);
        BuildKit.Box("Мітка", t, new Vector3(-0.016f, 0.0016f, -0.016f), new Vector3(0.004f, 0.0003f, 0.004f), gold, false);
        return r;
    }

    // Блок живлення: точка опори – центр низу
    static GameObject Psu()
    {
        var r = PartRoot("PSU", PcPart.PartType.Psu, "Блок живлення",
            "Блок живлення ATX 650 Вт, сертифікат 80+ Gold. Кріпиться внизу корпусу вентилятором донизу.",
            1.8f, new Vector3(0, 0.043f, 0), new Vector3(0.15f, 0.086f, 0.14f));
        var t = r.transform;
        BuildKit.Box("Корпус", t, new Vector3(0, 0.043f, 0), new Vector3(0.15f, 0.086f, 0.14f), psu, false);
        var grill = BuildKit.Prim(PrimitiveType.Cylinder, "Решітка", t, new Vector3(0, 0.0865f, 0), new Vector3(0.12f, 0.001f, 0.12f), fan);
        BuildKit.Box("Наліпка", t, new Vector3(0, 0.043f, -0.0702f), new Vector3(0.09f, 0.05f, 0.0005f), label, false);
        BuildKit.Box("Роз'єм", t, new Vector3(0.05f, 0.043f, 0.0705f), new Vector3(0.03f, 0.02f, 0.002f), chip, false);
        return r;
    }

    // Корпус: X – глибина (фронт на +X, тил на -X), Y – висота, Z – ширина; ліва бічна стінка (-Z) знята, плата на дальній стінці (+Z)
    static GameObject Case()
    {
        var root = new GameObject("PC_Case");
        var t = root.transform;
        const float W = 0.42f, H = 0.45f, D = 0.21f, th = 0.006f;
        BuildKit.Box("Дно", t, new Vector3(0, th / 2, 0), new Vector3(W, th, D), caseMat);
        BuildKit.Box("Кришка", t, new Vector3(0, H - th / 2, 0), new Vector3(W, th, D), caseMat);
        BuildKit.Box("Фронт", t, new Vector3(W / 2 - th / 2, H / 2, 0), new Vector3(th, H, D), caseFront);
        BuildKit.Box("Задня_стінка", t, new Vector3(-W / 2 + th / 2, H / 2, 0), new Vector3(th, H, D), caseMat);
        BuildKit.Box("Бічна_стінка", t, new Vector3(0, H / 2, D / 2 - th / 2), new Vector3(W, H, th), caseMat);
        BuildKit.Box("LED_смуга", t, new Vector3(W / 2 + 0.0005f, H / 2, 0), new Vector3(0.001f, H * 0.8f, 0.006f), led, false);
        var btn = BuildKit.Prim(PrimitiveType.Cylinder, "Кнопка_живлення", t, new Vector3(W / 2 + 0.001f, H - 0.04f, 0.05f),
            new Vector3(0.014f, 0.001f, 0.014f), silver, false, new Vector3(0, 0, 90f));
        for (int i = 0; i < 4; i++)
            BuildKit.Prim(PrimitiveType.Cylinder, $"Ніжка_{i + 1}", t,
                new Vector3((i % 2 == 0 ? -1 : 1) * (W / 2 - 0.03f), -0.006f, (i < 2 ? -1 : 1) * (D / 2 - 0.03f)),
                new Vector3(0.025f, 0.006f, 0.025f), fan);

        // Материнська плата ATX на дальній стінці, лицем до користувача (-Z)
        float boardZ = D / 2 - th - 0.008f;
        var mb = BuildKit.Empty("Материнська_плата", t, new Vector3(-(W / 2 - 0.015f - 0.122f), H - 0.012f - 0.1525f, boardZ));
        var m = mb.transform;
        BuildKit.Box("Текстоліт", m, Vector3.zero, new Vector3(0.244f, 0.305f, 0.0016f), pcb);
        float face = -0.0008f;
        // сокет CPU
        BuildKit.Box("Сокет_рамка", m, new Vector3(-0.02f, 0.06f, face - 0.002f), new Vector3(0.05f, 0.05f, 0.004f), dark, false);
        BuildKit.Box("Сокет_контакти", m, new Vector3(-0.02f, 0.06f, face - 0.0005f), new Vector3(0.038f, 0.038f, 0.001f), gold, false);
        BuildKit.Box("Радіатор_VRM", m, new Vector3(-0.02f, 0.115f, face - 0.008f), new Vector3(0.07f, 0.02f, 0.016f), dark, false);
        // слоти DIMM (вертикальні) праворуч від сокета, ближче до фронту
        for (int i = 0; i < 2; i++)
        {
            float x = 0.045f + i * 0.012f;
            BuildKit.Box($"Слот_DIMM_{i + 1}", m, new Vector3(x, 0.045f, face - 0.004f), new Vector3(0.006f, 0.137f, 0.008f), slot, false);
        }
        // слот PCIe x16 (горизонтальний) під сокетом
        BuildKit.Box("Слот_PCIe_x16", m, new Vector3(-0.035f, -0.04f, face - 0.004f), new Vector3(0.089f, 0.007f, 0.008f), slot, false);
        BuildKit.Box("Чипсет", m, new Vector3(0.04f, -0.09f, face - 0.004f), new Vector3(0.04f, 0.04f, 0.008f), dark, false);
        BuildKit.Box("Задні_роз'єми", m, new Vector3(-0.11f, 0.08f, face - 0.012f), new Vector3(0.02f, 0.13f, 0.024f), silver, false);

        // Точки встановлення для наступних лабораторних (сокети XR)
        Vector3 mbPos = m.localPosition;
        Vector3 surf = new Vector3(0, 0, boardZ + face);
        var slots = BuildKit.Empty("Точки_встановлення", t, Vector3.zero).transform;
        BuildKit.Empty("Slot_CPU", slots, new Vector3(mbPos.x - 0.02f, mbPos.y + 0.06f, surf.z - 0.001f), Quaternion.Euler(-90f, 0f, 0f));
        // RAM: Y деталі → -Z корпусу, X деталі → +Y корпусу
        Quaternion ramRot = Quaternion.LookRotation(Vector3.left, Vector3.back);
        for (int i = 0; i < 2; i++)
            BuildKit.Empty($"Slot_RAM_{i + 1}", slots, new Vector3(mbPos.x + 0.045f + i * 0.012f, mbPos.y + 0.045f, surf.z - 0.008f), ramRot);
        // GPU: Y деталі → -Z корпусу, X деталі → +X (кронштейн на -X, біля задньої стінки), вентилятори донизу
        Quaternion gpuRot = Quaternion.LookRotation(Vector3.up, Vector3.back);
        BuildKit.Empty("Slot_GPU", slots, new Vector3(mbPos.x - 0.035f, mbPos.y - 0.04f, surf.z - 0.008f), gpuRot);
        // БЖ вентилятором донизу: обертання навколо Z, тому точка опори (низ БЖ) опиняється зверху
        BuildKit.Empty("Slot_PSU", slots, new Vector3(-(W / 2 - th - 0.08f), th + 0.086f, 0f), Quaternion.Euler(0f, 0f, 180f));
        return root;
    }

    // Створює (перезаписує) усі префаби деталей і корпусу
    public static void BuildPrefabs()
    {
        Mats();
        BuildKit.SavePrefab(Ram(), RamPath);
        BuildKit.SavePrefab(Gpu(), GpuPath);
        BuildKit.SavePrefab(Cpu(), CpuPath);
        BuildKit.SavePrefab(Psu(), PsuPath);
        BuildKit.SavePrefab(Case(), CasePath);
        AssetDatabase.SaveAssets();
    }

    public static GameObject Load(string path) => AssetDatabase.LoadAssetAtPath<GameObject>(path);
}
