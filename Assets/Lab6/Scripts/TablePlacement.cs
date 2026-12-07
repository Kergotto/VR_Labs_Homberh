using System;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// Прив'язка віртуального системного блоку до поверхні реального столу (якір TABLE зі Scene API).
// Після зчитування сцени блок стає в центр стільниці; якщо його взяти й відпустити –
// він «прилипає» до столу в точці під собою або повертається, якщо відпущено поза столом.
public class TablePlacement : MonoBehaviour
{
    public RoomScanner scanner;
    public Transform target;
    public XRGrabInteractable grab;
    public Button placeButton;
    public TMP_Text status;
    public float margin = 0.12f;    // відступ від краю стільниці, м (половина ширини блока)

    public event Action Placed;
    public ScenePlane Table { get; private set; }

    Pose lastPose;
    bool hasPose;

    void Start()
    {
        target.gameObject.SetActive(false);
        scanner.Loaded += OnSceneLoaded;
        placeButton.onClick.AddListener(PlaceCenter);
        grab.selectEntered.AddListener(_ => EventLog.Add("Системний блок узято"));
        grab.selectExited.AddListener(_ => SnapAfterRelease());
        status.text = "Чекаємо на дані сцени…";
    }

    void OnSceneLoaded()
    {
        // Найбільший стіл – основна робоча поверхня
        Table = scanner.Tables.OrderByDescending(t => t.Area).FirstOrDefault();
        if (!Table)
        {
            status.text = "<color=#FF7070>Стіл не знайдено у сцені</color> – об'єкт нема куди поставити";
            target.gameObject.SetActive(false);
            return;
        }
        PlaceCenter();
    }

    public void PlaceCenter()
    {
        if (!Table)
        {
            EventLog.Add("Стіл ще не знайдено", EventLog.Warn);
            return;
        }
        Put(Table, Table.Center);
        EventLog.Add("Системний блок поставлено в центр столу", EventLog.Good);
    }

    void SnapAfterRelease()
    {
        var pos = target.position;
        // шукаємо стіл, над яким (або трохи під яким) відпустили блок
        var table = scanner.Tables
            .Select(t => (t, ok: t.Project(pos, margin, out var p), p, d: Mathf.Abs(Vector3.Dot(pos - t.Center, t.Normal))))
            .Where(x => x.ok && x.d < 0.6f)
            .OrderBy(x => x.d)
            .FirstOrDefault();
        if (table.t)
        {
            Put(table.t, table.p);
            EventLog.Add("Блок поставлено на стіл у новому місці", EventLog.Good);
        }
        else if (hasPose)
        {
            target.SetPositionAndRotation(lastPose.position, lastPose.rotation);
            EventLog.Add("Поза столом – блок повернуто на стільницю", EventLog.Warn);
        }
    }

    void Put(ScenePlane table, Vector3 surfacePoint)
    {
        Table = table;
        surfacePoint = table.Clamp(surfacePoint, margin);
        // Відкритий бік корпусу (-Z) – до користувача, «низ» – уздовж нормалі столу
        var up = table.Normal;
        var away = Vector3.ProjectOnPlane(surfacePoint - Camera.main.transform.position, up);
        if (away.sqrMagnitude < 1e-4f) away = Vector3.ProjectOnPlane(Vector3.forward, up);
        var rot = Quaternion.LookRotation(away.normalized, up);
        target.gameObject.SetActive(true);
        target.SetPositionAndRotation(surfacePoint, rot);
        var rb = target.GetComponent<Rigidbody>();
        if (rb && !rb.isKinematic) rb.linearVelocity = rb.angularVelocity = Vector3.zero;
        lastPose = new Pose(surfacePoint, rot);
        hasPose = true;

        var local = table.transform.InverseTransformPoint(surfacePoint);
        status.text = $"Блок на столі: стільниця {table.rect.width:0.00}×{table.rect.height:0.00} м, " +
                      $"точка ({local.x:+0.00;-0.00} ; {local.y:+0.00;-0.00}) м від центру якоря";
        Placed?.Invoke();
    }
}
