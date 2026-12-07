using System.Collections;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Дашборд телеметрії: GET-запити до мок-сервера (датчики стенду, останні звіти) і до реального API НБУ (курс долара)
public class TelemetryDashboard : MonoBehaviour
{
    public ApiClient api;
    public SensorTile[] tiles;               // у порядку датчиків сервера
    public SensorTile rateTile;
    public TMP_Text bench, updated, reports;
    public Button refreshButton;
    public Toggle autoToggle, slowToggle, offlineToggle, serverErrorToggle;
    public float interval = 2f;

    public const string NbuUrl = "https://bank.gov.ua/NBUStatService/v1/statdirectory/exchange?valcode=USD&json";

    bool telemetryBusy;
    bool wasCritical;

    void Start()
    {
        refreshButton.onClick.AddListener(RefreshAll);
        slowToggle.onValueChanged.AddListener(v => { api.simulateSlow = v; EventLog.Add(v ? "Режим: повільна мережа (затримка 2 с)" : "Режим: звичайна мережа"); });
        offlineToggle.onValueChanged.AddListener(v => { api.simulateOffline = v; EventLog.Add(v ? "Режим: обрив з'єднання" : "З'єднання відновлено", v ? EventLog.Warn : EventLog.Info); });
        serverErrorToggle.onValueChanged.AddListener(v => { api.simulateServerError = v; EventLog.Add(v ? "Режим: сервер повертає HTTP 500" : "Режим: сервер працює", v ? EventLog.Warn : EventLog.Info); });
        WizardReportSender.ReportAccepted += LoadReports;
        updated.text = "";
        RequestRate();
        LoadReports();
    }

    // Опитування йде, лише поки вкладка відкрита: при закритті планшета чи іншій вкладці корутина зупиняється
    void OnEnable() => StartCoroutine(Poll());

    void OnDestroy() => WizardReportSender.ReportAccepted -= LoadReports;

    // Автооновлення: новий запит лише після завершення попереднього, щоб повільна мережа не накопичувала черги
    IEnumerator Poll()
    {
        while (true)
        {
            if (autoToggle.isOn && !telemetryBusy) RequestTelemetry();
            yield return new WaitForSecondsRealtime(interval);
        }
    }

    void RefreshAll()
    {
        RequestTelemetry();
        RequestRate();
        LoadReports();
    }

    void RequestTelemetry()
    {
        if (telemetryBusy) return;
        telemetryBusy = true;
        api.Get<TelemetryDto>("/api/telemetry", r =>
        {
            telemetryBusy = false;
            if (!r.ok || r.data?.sensors == null)
            {
                foreach (var t in tiles) t.SetStale(true);
                updated.text = "<color=#FF8080>Дані застаріли – немає відповіді</color>";
                return;
            }
            var d = r.data;
            for (int i = 0; i < tiles.Length && i < d.sensors.Length; i++) tiles[i].Show(d.sensors[i]);
            bench.text = d.bench;
            updated.text = $"оновлено {System.DateTime.Now:HH:mm:ss} · {r.ms} мс";
            // Подія в журнал лише в момент переходу датчика в критичний стан
            var hot = d.sensors.FirstOrDefault(s => s.state == "critical");
            if (hot != null && !wasCritical) EventLog.Add($"Стенд: {hot.name} {hot.value:0} {hot.unit} – критично", EventLog.Bad);
            wasCritical = hot != null;
        });
    }

    void RequestRate()
    {
        api.GetText(NbuUrl, r =>
        {
            if (!r.ok)
            {
                rateTile.value.text = "<size=60%>немає даних</size>";
                rateTile.SetStale(true);
                return;
            }
            var list = JsonUtility.FromJson<NbuRateList>("{\"items\":" + r.data + "}");
            var usd = list.items?.FirstOrDefault();
            if (usd == null) return;
            rateTile.title.text = $"Курс НБУ на {usd.exchangedate}";
            rateTile.value.text = $"{usd.rate:0.00} <size=60%>грн/$</size>";
            rateTile.SetStale(false);
            EventLog.Add($"НБУ: 1 USD = {usd.rate:0.00} грн ({usd.exchangedate})", EventLog.Good);
        });
    }

    void LoadReports()
    {
        api.Get<ReportListDto>("/api/reports?limit=3", r =>
        {
            if (!r.ok) { reports.text = "<color=#FF8080>Список звітів недоступний</color>"; return; }
            if (r.data.items == null || r.data.items.Length == 0) { reports.text = "<color=#9FB3C8>Звітів ще немає – пройдіть візард</color>"; return; }
            reports.text = string.Join("\n", r.data.items.Select(x =>
                $"№{x.id} · {x.userId} · {x.score}/{x.total} · помилок {x.errors} · {x.durationSec:0} с · " +
                (x.passed ? "<color=#80FF99>зараховано</color>" : "<color=#FF8080>не зараховано</color>")));
        });
    }
}
