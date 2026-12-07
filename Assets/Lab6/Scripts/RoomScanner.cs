using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Meta Scene API: зчитування кімнати (OVRRoomLayout) і її семантичних якорів – підлоги, стін, столу тощо.
// Для кожного якоря будуємо напівпрозору площину з підписом, щоб бачити, як застосунок «розуміє» приміщення.
public class RoomScanner : MonoBehaviour
{
    public Material floorMat, wallMat, tableMat, otherMat, lineMat;
    public TMP_FontAsset font;
    public Toggle showToggle;
    public Button reloadButton;
    public TMP_Text summary;
    public int attempts = 10;

    public readonly List<ScenePlane> Planes = new List<ScenePlane>();
    public event Action Loaded;
    public bool IsLoaded { get; private set; }

    Transform root;
    bool busy;

    void Start()
    {
        root = new GameObject("Сцена_кімнати").transform;
        showToggle.onValueChanged.AddListener(v =>
        {
            root.gameObject.SetActive(v);
            EventLog.Add(v ? "Площини сцени показано" : "Площини сцени приховано");
        });
        reloadButton.onClick.AddListener(Load);
        Load();
    }

    public async void Load()
    {
        if (busy) return;
        busy = true;
        IsLoaded = false;
        summary.text = "Очікування XR-сесії…";
        await MrReady.WaitAsync();
        if (!this) return;

        foreach (Transform c in root) Destroy(c.gameObject);
        Planes.Clear();

        // Кімната – якір з компонентом RoomLayout; її дочірні якорі – у контейнері (SpaceContainer)
        var rooms = new List<OVRAnchor>();
        for (int i = 0; i < attempts && rooms.Count == 0; i++)
        {
            summary.text = $"Запит кімнат у Scene API… (спроба {i + 1})";
            var res = await OVRAnchor.FetchAnchorsAsync(rooms,
                new OVRAnchor.FetchOptions { SingleComponentType = typeof(OVRRoomLayout) });
            if (!this) return;
            if (!res.Success) Debug.LogWarning($"ЛР6: FetchAnchorsAsync(RoomLayout) → {res.Status}");
            if (rooms.Count == 0) await System.Threading.Tasks.Task.Delay(1000);
        }

        if (rooms.Count == 0)
        {
            summary.text = "<color=#FF7070>Кімнату не знайдено.</color> У симуляторі оберіть синтетичну кімнату (Synthetic Environment) і натисніть «Зчитати знову».";
            EventLog.Add("Scene API: кімнату не знайдено", EventLog.Bad);
            busy = false;
            return;
        }

        var children = new List<OVRAnchor>();
        foreach (var room in rooms)
        {
            if (!room.TryGetComponent(out OVRAnchorContainer container)) continue;
            await container.FetchAnchorsAsync(children);
            if (!this) return;
            foreach (var a in children) await AddAnchor(a);
        }

        IsLoaded = true;
        busy = false;
        summary.text = Summary(rooms.Count);
        EventLog.Add($"Scene API: кімнат {rooms.Count}, якорів {Planes.Count}", EventLog.Good);
        foreach (var p in Planes)
            Debug.Log($"ЛР6 якір {ScenePlane.Name(p.label)} {MrReady.Short(p.uuid)}: pos {MrReady.Fmt(p.transform.position)} " +
                      $"normal {MrReady.Fmt(p.Normal)} rect {(p.hasRect ? p.rect.ToString() : "-")} volume {(p.hasVolume ? p.volume.size.ToString() : "-")}");
        Loaded?.Invoke();
    }

    async System.Threading.Tasks.Task AddAnchor(OVRAnchor a)
    {
        if (!a.TryGetComponent(out OVRLocatable loc)) return;
        if (!loc.IsEnabled) await loc.SetEnabledAsync(true);
        if (!this || !loc.TryGetSceneAnchorPose(out var pose)) return;
        var space = MrReady.TrackingSpace;
        var pos = pose.ComputeWorldPosition(space);
        var rot = pose.ComputeWorldRotation(space);
        if (pos == null || rot == null) return;

        var label = OVRSemanticLabels.Classification.Unknown;
        if (a.TryGetComponent(out OVRSemanticLabels sl) && sl.IsEnabled)
        {
            var list = new List<OVRSemanticLabels.Classification>();
            sl.GetClassifications(list);
            if (list.Count > 0) label = list[0];
        }

        var go = new GameObject($"{ScenePlane.Name(label)}_{MrReady.Short(a.Uuid)}");
        go.transform.SetParent(root, false);
        go.transform.SetPositionAndRotation(pos.Value, rot.Value);
        var p = go.AddComponent<ScenePlane>();
        p.label = label;
        p.uuid = a.Uuid;
        if (a.TryGetComponent(out OVRBounded2D b2) && b2.IsEnabled)
        {
            p.hasRect = true;
            p.rect = b2.BoundingBox;
        }
        if (a.TryGetComponent(out OVRBounded3D b3) && b3.IsEnabled)
        {
            p.hasVolume = true;
            p.volume = b3.BoundingBox;
        }
        Visualize(p);
        Planes.Add(p);
    }

    Material MatFor(OVRSemanticLabels.Classification c) => c switch
    {
        OVRSemanticLabels.Classification.Floor => floorMat,
        OVRSemanticLabels.Classification.WallFace or OVRSemanticLabels.Classification.InvisibleWallFace
            or OVRSemanticLabels.Classification.InnerWallFace => wallMat,
        OVRSemanticLabels.Classification.Table => tableMat,
        _ => otherMat,
    };

    void Visualize(ScenePlane p)
    {
        var mat = MatFor(p.label);
        if (p.label == OVRSemanticLabels.Classification.Ceiling) return;   // стелю не малюємо – вона закрила б огляд
        Vector3 labelPos;
        if (p.hasRect)
        {
            var r = p.rect;
            var v = new[]
            {
                new Vector3(r.xMin, r.yMin), new Vector3(r.xMax, r.yMin),
                new Vector3(r.xMax, r.yMax), new Vector3(r.xMin, r.yMax),
            };
            var mesh = new Mesh { name = "Площина" };
            mesh.vertices = v;
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            mesh.RecalculateNormals();
            var quad = new GameObject("Площина");
            quad.transform.SetParent(p.transform, false);
            quad.AddComponent<MeshFilter>().sharedMesh = mesh;
            quad.AddComponent<MeshRenderer>().sharedMaterial = mat;
            var col = quad.AddComponent<BoxCollider>();
            col.center = new Vector3(r.center.x, r.center.y, -0.005f);
            col.size = new Vector3(r.width, r.height, 0.01f);
            Outline(p.transform, v, mat.color);
            labelPos = p.Center + (p.IsHorizontalUp ? Vector3.up * 0.12f : p.Normal * 0.03f);
        }
        else if (p.hasVolume)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(box.GetComponent<Collider>());
            box.name = "Об'єм";
            box.transform.SetParent(p.transform, false);
            box.transform.localPosition = p.volume.center;
            box.transform.localScale = p.volume.size;
            box.GetComponent<MeshRenderer>().sharedMaterial = mat;
            labelPos = p.transform.TransformPoint(p.volume.center) + Vector3.up * (p.volume.extents.magnitude * 0.6f);
        }
        else return;

        string size = p.hasRect ? $"{p.rect.width:0.00} × {p.rect.height:0.00} м" : $"{p.volume.size.x:0.00} × {p.volume.size.y:0.00} × {p.volume.size.z:0.00} м";
        var tgo = new GameObject("Підпис");
        tgo.transform.SetParent(p.transform, true);
        tgo.transform.position = labelPos;
        var t = tgo.AddComponent<TextMeshPro>();
        t.font = font;
        t.fontSize = 0.9f;
        t.alignment = TextAlignmentOptions.Center;
        t.rectTransform.sizeDelta = new Vector2(1.2f, 0.3f);
        t.text = $"<b>{ScenePlane.Name(p.label)}</b>\n<size=70%>{size}</size>";
        t.color = Color.white;
        tgo.AddComponent<Billboard>();
    }

    void Outline(Transform parent, Vector3[] v, Color c)
    {
        var lr = new GameObject("Контур").AddComponent<LineRenderer>();
        lr.transform.SetParent(parent, false);
        lr.useWorldSpace = false;
        lr.loop = true;
        lr.positionCount = 4;
        lr.SetPositions(v);
        lr.widthMultiplier = 0.01f;
        lr.sharedMaterial = lineMat;
        c.a = 0.95f;
        lr.startColor = lr.endColor = c;
    }

    public IEnumerable<ScenePlane> Tables =>
        Planes.Where(p => p.label == OVRSemanticLabels.Classification.Table && p.hasRect && p.IsHorizontalUp);

    public ScenePlane Floor => Planes.FirstOrDefault(p => p.label == OVRSemanticLabels.Classification.Floor);

    string Summary(int rooms)
    {
        int Count(params OVRSemanticLabels.Classification[] c) => Planes.Count(p => c.Contains(p.label));
        var walls = Count(OVRSemanticLabels.Classification.WallFace, OVRSemanticLabels.Classification.InvisibleWallFace,
            OVRSemanticLabels.Classification.InnerWallFace);
        var other = Planes.Where(p => !new[]
            {
                OVRSemanticLabels.Classification.Floor, OVRSemanticLabels.Classification.Ceiling,
                OVRSemanticLabels.Classification.WallFace, OVRSemanticLabels.Classification.InvisibleWallFace,
                OVRSemanticLabels.Classification.InnerWallFace, OVRSemanticLabels.Classification.Table
            }.Contains(p.label))
            .GroupBy(p => ScenePlane.Name(p.label)).Select(g => g.Count() > 1 ? $"{g.Key} ×{g.Count()}" : g.Key);
        var floor = Floor;
        string tables = string.Join(", ", Tables.Select(t =>
            $"{t.rect.width:0.00}×{t.rect.height:0.00} м, висота {(floor ? t.Center.y - floor.transform.position.y : t.Center.y):0.00} м"));
        return $"Кімнат: <b>{rooms}</b> · якорів: <b>{Planes.Count}</b>\n" +
               $"<color=#73E68C>Підлога</color>: {Count(OVRSemanticLabels.Classification.Floor)}   " +
               $"<color=#5AA0FF>Стіни</color>: {walls}   Стеля: {Count(OVRSemanticLabels.Classification.Ceiling)}\n" +
               $"<color=#FFA040>Стіл</color>: {Count(OVRSemanticLabels.Classification.Table)}" +
               (tables.Length > 0 ? $" ({tables})" : "") + "\n" +
               $"<color=#B0B0B0>Інше</color>: {(other.Any() ? string.Join(", ", other) : "–")}";
    }
}
