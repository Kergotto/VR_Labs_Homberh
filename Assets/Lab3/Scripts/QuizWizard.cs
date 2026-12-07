using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Покроковий візард (скінченний автомат): інструктаж → питання → практичний крок у сцені → підсумок
public class QuizWizard : MonoBehaviour
{
    public enum Step { Intro, Safety, Slot, Practice, Memory, Result }

    class Question
    {
        public string text, explain;
        public string[] options;
        public int correct;
    }

    // Підсумок спроби для зовнішніх модулів (ЛР5 надсилає його на сервер)
    public class Mistake
    {
        public string step, question, chosen, correct;
    }

    public class Attempt
    {
        public DateTime startedAt, finishedAt;
        public float durationSec;
        public int score, total;
        public bool passed, practiceDone;
        public readonly List<Mistake> mistakes = new List<Mistake>();
    }

    public event Action Started;
    public event Action<Attempt> Finished;

    public TMP_Text stepLabel, title, body, feedback;
    public RectTransform progressFill;
    public Button[] options;
    public Button nextButton;
    public PartSocket cpuSocket;

    const string LastKey = "lab3.quiz.last", BestKey = "lab3.quiz.best";
    const int Total = 4;   // три питання + практичний крок
    static readonly Color OptionColor = new Color(0.16f, 0.2f, 0.27f);
    static readonly Color RightColor = new Color(0.15f, 0.55f, 0.25f);
    static readonly Color WrongColor = new Color(0.65f, 0.18f, 0.18f);

    static readonly Question SafetyQ = new Question
    {
        text = "Що потрібно зробити перед тим, як брати до рук компоненти ПК?",
        options = new[] { "Увімкнути живлення, щоб перевірити плату", "Зняти статичний заряд: антистатичний браслет", "Протерти контакти вологою серветкою" },
        correct = 1,
        explain = "Електростатичний розряд пошкоджує мікросхеми, тому спершу заземлюємося.",
    };
    static readonly Question SlotQ = new Question
    {
        text = "У який слот материнської плати встановлюється відеокарта?",
        options = new[] { "PCIe x16", "DIMM", "SATA" },
        correct = 0,
        explain = "Відеокарті потрібна шина PCIe x16 – зазвичай це верхній довгий слот.",
    };
    static readonly Question MemoryQ = new Question
    {
        text = "Скільки модулів пам'яті потрібно для двоканального режиму?",
        options = new[] { "Один модуль великого обсягу", "Три різні модулі", "Два однакові модулі в різних каналах" },
        correct = 2,
        explain = "Двоканальний режим вмикає пара однакових модулів у слотах різних каналів.",
    };

    Step step;
    bool answered;
    int score;
    float startTime;
    Attempt attempt;

    void Start()
    {
        for (int i = 0; i < options.Length; i++)
        {
            int n = i;
            options[i].onClick.AddListener(() => Answer(n));
        }
        nextButton.onClick.AddListener(Next);
        Enter(Step.Intro);
    }

    // Переходи автомата: кожен стан має одного наступника, з підсумку – повернення на початок
    void Next()
    {
        switch (step)
        {
            case Step.Intro:
                score = 0;
                startTime = Time.time;
                attempt = new Attempt { startedAt = DateTime.Now, total = Total };
                Started?.Invoke();
                Enter(Step.Safety);
                break;
            case Step.Safety: Enter(Step.Slot); break;
            case Step.Slot: Enter(Step.Practice); break;
            case Step.Practice:
                if (!answered)
                {
                    EventLog.Add("Візард: практичний крок пропущено", EventLog.Warn);
                    attempt.mistakes.Add(new Mistake { step = "Практика", question = "Встановити процесор у сокет", chosen = "пропущено", correct = "процесор у сокеті" });
                }
                Enter(Step.Memory);
                break;
            case Step.Memory: Finish(); break;
            case Step.Result: Enter(Step.Intro); break;
        }
    }

    void Enter(Step s)
    {
        step = s;
        answered = false;
        feedback.text = "";
        int n = (int)s;
        stepLabel.text = $"Крок {n + 1} з 6";
        progressFill.anchorMax = new Vector2((n + 1) / 6f, 1f);

        var q = Current();
        for (int i = 0; i < options.Length; i++)
        {
            options[i].gameObject.SetActive(q != null);
            if (q == null) continue;
            options[i].interactable = true;
            options[i].image.color = OptionColor;
            options[i].GetComponentInChildren<TMP_Text>().text = $"{(char)('А' + i)}. {q.options[i]}";
        }

        switch (s)
        {
            case Step.Intro:
                title.text = "Тест «Підготовка до складання ПК»";
                body.text = "Три питання і один практичний крок у майстерні.\nВідповідь фіксується з першої спроби. Залік – від 3 з 4.\n\n" + PreviousResult();
                SetNext("Почати", true);
                break;
            case Step.Practice:
                title.text = "Практика: встановіть процесор";
                body.text = "Візьміть процесор зі столу і піднесіть до сокета на материнській платі в корпусі (помаранчевий індикатор).";
                SetNext("Пропустити", true);
                break;
            default:
                title.text = s == Step.Safety ? "Питання 1 · Безпека" : s == Step.Slot ? "Питання 2 · Слоти" : "Питання 3 · Пам'ять";
                body.text = q.text;
                SetNext("Далі", false);
                break;
        }
        EventLog.Add($"Візард: {title.text}");
    }

    Question Current() => step == Step.Safety ? SafetyQ : step == Step.Slot ? SlotQ : step == Step.Memory ? MemoryQ : null;

    void Answer(int i)
    {
        var q = Current();
        if (q == null || answered) return;
        answered = true;
        bool ok = i == q.correct;
        if (ok) score++;
        else attempt.mistakes.Add(new Mistake { step = title.text, question = q.text, chosen = q.options[i], correct = q.options[q.correct] });
        foreach (var b in options) b.interactable = false;
        options[q.correct].image.color = RightColor;
        if (!ok) options[i].image.color = WrongColor;
        feedback.text = (ok ? "<color=#80FF99>Правильно.</color> " : "<color=#FF8080>× Неправильно.</color> ") + q.explain;
        EventLog.Add($"Візард: відповідь {(char)('А' + i)} – {(ok ? "правильно" : "неправильно")}", ok ? EventLog.Good : EventLog.Bad);
        SetNext("Далі", true);
    }

    // Практичний крок перевіряється за станом сцени: сокет процесора зайнятий
    void Update()
    {
        if (step != Step.Practice || answered || !cpuSocket || !cpuSocket.Occupied) return;
        answered = true;
        score++;
        feedback.text = "<color=#80FF99>Процесор у сокеті – крок виконано.</color>";
        EventLog.Add("Візард: практичний крок виконано", EventLog.Good);
        SetNext("Далі", true);
    }

    void Finish()
    {
        step = Step.Result;
        stepLabel.text = "Крок 6 з 6";
        progressFill.anchorMax = Vector2.one;
        foreach (var b in options) b.gameObject.SetActive(false);

        float t = Time.time - startTime;
        bool passed = score >= 3;
        int best = Mathf.Max(score, PlayerPrefs.GetInt(BestKey, 0));
        string result = $"{score} з {Total} за {(int)t / 60} хв {(int)t % 60:00} с – {(passed ? "ЗАРАХОВАНО" : "НЕ ЗАРАХОВАНО")}";
        PlayerPrefs.SetString(LastKey, $"{result} ({System.DateTime.Now:dd.MM HH:mm})");
        PlayerPrefs.SetInt(BestKey, best);
        PlayerPrefs.Save();

        title.text = passed ? "Тест складено" : "Тест не складено";
        body.text = $"Правильних відповідей: {score} з {Total}\nЧас: {(int)t / 60} хв {(int)t % 60:00} с\nНайкращий результат: {best} з {Total}";
        feedback.text = passed ? "<color=#80FF99>Результат збережено. Можна переходити до складання.</color>"
                               : "<color=#FF8080>Результат збережено. Повторіть матеріал і спробуйте ще раз.</color>";
        SetNext("Пройти знову", true);
        EventLog.Add("Візард: підсумок " + result, passed ? EventLog.Good : EventLog.Bad);

        attempt.finishedAt = DateTime.Now;
        attempt.durationSec = t;
        attempt.score = score;
        attempt.passed = passed;
        attempt.practiceDone = attempt.mistakes.TrueForAll(m => m.step != "Практика");
        Finished?.Invoke(attempt);
    }

    string PreviousResult()
    {
        string last = PlayerPrefs.GetString(LastKey, "");
        return last.Length > 0 ? "<color=#9FB3C8>Попередня спроба: " + last + "</color>" : "<color=#9FB3C8>Попередніх спроб немає.</color>";
    }

    void SetNext(string label, bool enabled)
    {
        nextButton.GetComponentInChildren<TMP_Text>().text = label;
        nextButton.interactable = enabled;
    }
}
