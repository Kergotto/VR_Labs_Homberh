using System;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Після завершення візарду формує JSON-звіт (час, помилки, ідентифікатори) і надсилає його POST-запитом на сервер
public class WizardReportSender : MonoBehaviour
{
    public static event Action ReportAccepted;

    public ApiClient api;
    public QuizWizard wizard;
    public TMP_Text status;
    public Button retryButton;
    public string userName = "Гомберг К. (ІО-35)";

    const string UserKey = "lab5.userId";
    string sessionId;
    WizardReportDto pending;    // останній звіт, який ще не підтвердив сервер

    void Start()
    {
        sessionId = Guid.NewGuid().ToString("N").Substring(0, 12);
        wizard.Started += OnStarted;
        wizard.Finished += OnFinished;
        retryButton.onClick.AddListener(Send);
        retryButton.gameObject.SetActive(false);
        status.text = "";
    }

    void OnDestroy()
    {
        wizard.Started -= OnStarted;
        wizard.Finished -= OnFinished;
    }

    // Нова спроба – прибираємо стан попереднього звіту (якщо він не надісланий, кнопка повтору лишається)
    void OnStarted()
    {
        if (pending == null) status.text = "";
    }

    // Ідентифікатор користувача створюється один раз і зберігається між запусками
    static string UserId()
    {
        string id = PlayerPrefs.GetString(UserKey, "");
        if (id.Length == 0)
        {
            id = "user-" + Guid.NewGuid().ToString("N").Substring(0, 6);
            PlayerPrefs.SetString(UserKey, id);
            PlayerPrefs.Save();
        }
        return id;
    }

    void OnFinished(QuizWizard.Attempt a)
    {
        pending = new WizardReportDto
        {
            reportId = Guid.NewGuid().ToString(),
            userId = UserId(),
            userName = userName,
            sessionId = sessionId,
            wizard = "Підготовка до складання ПК",
            startedAt = a.startedAt.ToString("yyyy-MM-ddTHH:mm:ssK"),
            finishedAt = a.finishedAt.ToString("yyyy-MM-ddTHH:mm:ssK"),
            durationSec = Mathf.RoundToInt(a.durationSec),
            score = a.score,
            total = a.total,
            errors = a.mistakes.Count,
            passed = a.passed,
            practiceDone = a.practiceDone,
            mistakes = a.mistakes.Select(m => new MistakeDto { step = m.step, question = m.question, chosen = m.chosen, correct = m.correct }).ToArray(),
            device = new DeviceDto
            {
                model = SystemInfo.deviceModel,
                os = SystemInfo.operatingSystem,
                platform = Application.platform.ToString(),
                unity = Application.unityVersion,
                app = Application.version,
            },
        };
        Debug.Log("[ЛР5] JSON звіту: " + JsonUtility.ToJson(pending, true));
        Send();
    }

    void Send()
    {
        if (pending == null) return;
        retryButton.gameObject.SetActive(false);
        status.text = "<color=#7FB2FF>Звіт: надсилання на сервер…</color>";
        api.Post<WizardReportDto, ReportAckDto>("/api/reports", pending, r =>
        {
            if (r.ok)
            {
                status.text = $"<color=#80FF99>Звіт №{r.data.id} прийнято сервером ({r.code}, {r.ms} мс)</color>";
                EventLog.Add($"POST /api/reports → {r.code}: звіт №{r.data.id}, помилок {pending.errors}", EventLog.Good);
                pending = null;
                ReportAccepted?.Invoke();
            }
            else
            {
                // Звіт не втрачається: залишається в пам'яті й надсилається повторно з тим самим reportId
                status.text = $"<color=#FF8080>Звіт не надіслано: {r.error}</color>";
                EventLog.Add("POST /api/reports: " + r.error, EventLog.Bad);
                retryButton.gameObject.SetActive(true);
            }
        });
    }
}
