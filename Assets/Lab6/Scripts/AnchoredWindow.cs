using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// Інформаційне вікно біля системного блоку, зафіксоване просторовим якорем (OVRSpatialAnchor).
// Якір зберігається у локальному сховищі пристрою (Local Persistence), а його UUID і координати –
// у файлі lab6_anchor.json; після перезапуску сцени вікно відновлюється на тому самому місці.
public class AnchoredWindow : MonoBehaviour
{
    [Serializable]
    class SavedAnchor
    {
        public string uuid;
        public string savedAt;
        public Vector3 position;
        public Quaternion rotation;
    }

    public Transform follow;              // системний блок на столі
    public TablePlacement placement;
    public XRGrabInteractable grab;
    public Button pinButton, eraseButton, nearButton;
    public TMP_Text status, details;
    public Image pinBadge;
    public LineRenderer link;
    public Vector3 offset = new Vector3(0.45f, 0.42f, 0f);   // праворуч і вище від блоку, м

    static readonly Color Free = new Color(0.45f, 0.5f, 0.58f);
    static readonly Color Pinned = new Color(0.25f, 0.75f, 0.4f);

    public static string FilePath => Path.Combine(Application.persistentDataPath, "lab6_anchor.json");

    OVRSpatialAnchor anchor;              // якір, створений або прив'язаний у цьому сеансі
    OVRAnchor restored;                   // якір, знайдений запитом до локального сховища
    OVRLocatable restoredLoc;
    bool hasRestored;
    SavedAnchor saved;
    bool busy, restoring;
    string source = "";
    float nextDetails;

    void Start()
    {
        pinButton.onClick.AddListener(Pin);
        eraseButton.onClick.AddListener(Erase);
        nearButton.onClick.AddListener(() =>
        {
            if (anchor || hasRestored) { EventLog.Add("Вікно закріплене – спершу зніміть якір", EventLog.Warn); return; }
            PlaceNearObject();
            EventLog.Add("Вікно поставлено біля системного блоку");
        });
        grab.selectExited.AddListener(_ => FaceUser());
        placement.Placed += () => { if (!anchor && !hasRestored && !restoring && saved == null) PlaceNearObject(); };
        SetFree("Вікно ще не закріплене якорем");
        if (File.Exists(FilePath)) Restore();
    }

    // ---------- Відновлення після перезапуску ----------
    // 1) запит до локального сховища за UUID (XR_FB_spatial_entity_query, StorageLocation.Local);
    // 2) якщо не вдалося – LoadUnboundAnchorsAsync; кожен запит обмежено тайм-аутом, бо в Meta XR Simulator
    //    другий з них може не завершитися; 3) якоря немає – вікно ставиться за координатами з файлу
    async void Restore()
    {
        restoring = true;
        busy = true;
        try
        {
            saved = JsonUtility.FromJson<SavedAnchor>(File.ReadAllText(FilePath));
            var id = Guid.Parse(saved.uuid);
            status.text = $"Відновлення якоря {MrReady.Short(id)}…";
            await MrReady.WaitAsync();
            if (!this) return;
            float t0 = Time.realtimeSinceStartup;

            var found = new List<OVRAnchor>();
#pragma warning disable CS0618 // перевантаження з UUID і StorageLocation – саме локальне сховище якорів
            var query = await WithTimeout(OVRAnchor.FetchAnchorsAsync(new[] { id }, found, OVRSpace.StorageLocation.Local), 5f);
#pragma warning restore CS0618
            if (!this) return;
            if (query.done && query.result && found.Count > 0 && await Follow(found[0]))
            {
                source = "відновлено з локального сховища";
                SetPinned($"Якір відновлено за {Time.realtimeSinceStartup - t0:0.0} с");
                EventLog.Add($"Якір {MrReady.Short(id)} завантажено з локального сховища", EventLog.Good);
                return;
            }

            var unbound = new List<OVRSpatialAnchor.UnboundAnchor>();
            var load = await WithTimeout(OVRSpatialAnchor.LoadUnboundAnchorsAsync(new[] { id }, unbound), 5f);
            if (!this) return;
            if (load.done && load.result.Success && unbound.Count > 0)
            {
                var u = unbound[0];
                if (!u.Localized && !await u.LocalizeAsync())
                    throw new Exception("не вдалося локалізувати якір");
                if (!this) return;
                anchor = gameObject.AddComponent<OVRSpatialAnchor>();
                u.BindTo(anchor);
                source = "відновлено з якоря";
                SetPinned($"Відновлено з якоря за {Time.realtimeSinceStartup - t0:0.0} с");
                EventLog.Add($"Якір {MrReady.Short(id)} завантажено з локального сховища", EventLog.Good);
                return;
            }

            // Якоря немає у сховищі (наприклад, скинуто дані симулятора) – ставимо за збереженими координатами
            transform.SetPositionAndRotation(saved.position, saved.rotation);
            source = "за координатами з файлу";
            SetFree($"Якір {MrReady.Short(id)} не знайдено – вікно поставлено за збереженими координатами");
            EventLog.Add("Якір не знайдено – використано координати з файлу", EventLog.Warn);
        }
        catch (Exception e)
        {
            SetFree("Помилка відновлення: " + e.Message);
            Debug.LogException(e);
        }
        finally
        {
            busy = false;
            restoring = false;
        }
    }

    // Очікування OVRTask з обмеженням часу (опитування щокадру)
    static async System.Threading.Tasks.Task<(bool done, T result)> WithTimeout<T>(OVRTask<T> task, float seconds)
    {
        float end = Time.realtimeSinceStartup + seconds;
        while (!task.IsCompleted)
        {
            if (Time.realtimeSinceStartup > end || !Application.isPlaying) return (false, default);
            await System.Threading.Tasks.Task.Yield();
        }
        return (true, task.GetResult());
    }

    // Знайдений у сховищі якір: вмикаємо відстеження його пози, далі вікно щокадру стоїть у цій позі
    async System.Threading.Tasks.Task<bool> Follow(OVRAnchor a)
    {
        if (!a.TryGetComponent(out OVRLocatable loc)) return false;
        if (!loc.IsEnabled)
        {
            var en = await WithTimeout(loc.SetEnabledAsync(true), 5f);
            if (!en.done || !en.result) return false;
        }
        restored = a;
        restoredLoc = loc;
        hasRestored = true;
        ApplyRestoredPose();
        return true;
    }

    void ApplyRestoredPose()
    {
        var space = MrReady.TrackingSpace;
        if (!hasRestored || !space || !restoredLoc.TryGetSpatialAnchorPose(out var pose)) return;
        var pos = pose.ComputeWorldPosition(space);
        var rot = pose.ComputeWorldRotation(space);
        if (pos.HasValue && rot.HasValue) transform.SetPositionAndRotation(pos.Value, rot.Value);
    }

    // ---------- Закріплення ----------
    public async void Pin()
    {
        if (busy) return;
        busy = true;
        try
        {
            if (anchor || hasRestored) await EraseCurrent();
            grab.enabled = false;
            status.text = "Створення просторового якоря…";
            anchor = gameObject.AddComponent<OVRSpatialAnchor>();
            if (!await anchor.WhenLocalizedAsync())
                throw new Exception("якір не створено (runtime не підтримує spatial anchors?)");
            if (!this) return;
            status.text = "Збереження якоря в локальне сховище…";
            var res = await anchor.SaveAnchorAsync();
            if (!res.Success) throw new Exception($"SaveAnchorAsync → {res.Status}");

            saved = new SavedAnchor
            {
                uuid = anchor.Uuid.ToString(),
                savedAt = DateTime.Now.ToString("dd.MM.yyyy HH:mm:ss"),
                position = transform.position,
                rotation = transform.rotation,
            };
            File.WriteAllText(FilePath, JsonUtility.ToJson(saved, true));
            source = "створено в цьому сеансі";
            SetPinned($"Якір {MrReady.Short(anchor.Uuid)} збережено");
            EventLog.Add($"Вікно закріплено якорем {MrReady.Short(anchor.Uuid)}", EventLog.Good);
        }
        catch (Exception e)
        {
            if (anchor) Destroy(anchor);
            anchor = null;
            SetFree("<color=#FF7070>Помилка:</color> " + e.Message);
            Debug.LogException(e);
        }
        finally { busy = false; }
    }

    // ---------- Видалення ----------
    public async void Erase()
    {
        if (busy) return;
        busy = true;
        try
        {
            if (anchor || hasRestored) await EraseCurrent();
            else if (saved != null)
                await OVRSpatialAnchor.EraseAnchorsAsync(Array.Empty<OVRSpatialAnchor>(), new[] { Guid.Parse(saved.uuid) });
            if (File.Exists(FilePath)) File.Delete(FilePath);
            saved = null;
            SetFree("Якір стерто – вікно можна переміщувати");
            EventLog.Add("Якір стерто, файл lab6_anchor.json видалено");
        }
        finally { busy = false; }
    }

    async System.Threading.Tasks.Task EraseCurrent()
    {
        if (hasRestored)
        {
            var r = await WithTimeout(restored.EraseAsync(), 5f);
            if (!r.done || !r.result.Success) Debug.LogWarning("ЛР6: OVRAnchor.EraseAsync не підтвердив видалення");
            restored.Dispose();
            hasRestored = false;
            return;
        }
        var res = await anchor.EraseAnchorAsync();
        if (!res.Success) Debug.LogWarning($"ЛР6: EraseAnchorAsync → {res.Status}");
        Destroy(anchor);
        anchor = null;
    }

    // ---------- Розміщення ----------
    void PlaceNearObject()
    {
        if (!follow || !follow.gameObject.activeInHierarchy) return;
        var cam = Camera.main.transform;
        var toUser = Vector3.ProjectOnPlane(cam.position - follow.position, Vector3.up).normalized;
        var right = Vector3.Cross(Vector3.up, toUser);   // праворуч від блоку з погляду користувача
        transform.position = follow.position + Vector3.up * offset.y - right * offset.x + toUser * 0.05f;
        FaceUser();
    }

    void FaceUser()
    {
        var cam = Camera.main.transform;
        var dir = Vector3.ProjectOnPlane(transform.position - cam.position, Vector3.up);
        if (dir.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.LookRotation(dir);
    }

    void SetPinned(string text)
    {
        grab.enabled = false;
        status.text = "<color=#73E68C>Закріплено.</color> " + text;
        pinBadge.color = Pinned;
        pinButton.GetComponentInChildren<TMP_Text>().text = "Перезакріпити";
        RefreshDetails();
    }

    void SetFree(string text)
    {
        grab.enabled = true;
        status.text = text;
        pinBadge.color = Free;
        pinButton.GetComponentInChildren<TMP_Text>().text = "Закріпити якорем";
        RefreshDetails();
    }

    void RefreshDetails()
    {
        if (saved == null)
        {
            details.text = $"Якір: –\nПозиція вікна: {MrReady.Fmt(transform.position)}\nФайл: {Path.GetFileName(FilePath)} (немає)";
            return;
        }
        details.text = $"Якір: {saved.uuid}\n" +
                       $"Позиція вікна: {MrReady.Fmt(transform.position)}  ·  {source}\n" +
                       $"Збережено: {saved.savedAt}, координати {MrReady.Fmt(saved.position)}";
    }

    void LateUpdate()
    {
        if (hasRestored) ApplyRestoredPose();
        if (link && follow)
        {
            link.enabled = follow.gameObject.activeInHierarchy;
            link.SetPosition(0, transform.position + transform.up * -0.16f);
            link.SetPosition(1, follow.position + follow.up * 0.46f);
        }
        if (Time.unscaledTime >= nextDetails)
        {
            nextDetails = Time.unscaledTime + 0.5f;
            RefreshDetails();
        }
    }
}
