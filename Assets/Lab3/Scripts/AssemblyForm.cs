using System;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Форма «Параметри збірки»: поля, слайдери, перемикачі, перевірка, збереження (PlayerPrefs) і скидання
public class AssemblyForm : MonoBehaviour
{
    [Serializable]
    public class Data
    {
        public string name = "Офісний ПК";
        public int budget = 35000;     // грн
        public int ramIndex = 1;       // 16 ГБ
        public int psuSteps = 13;      // ×50 Вт = 650 Вт
        public bool gpu = true;
        public bool liquid;
        public bool hints = true;
    }

    const string Key = "lab3.form";
    static readonly int[] RamSizes = { 8, 16, 32, 64, 128 };

    public TMP_InputField nameField, budgetField;
    public Slider ramSlider, psuSlider;
    public TMP_Text ramValue, psuValue, costValue, status;
    public Toggle gpuToggle, liquidToggle, hintsToggle;
    public Button saveButton, resetButton;
    public PartSocket[] sockets;

    void Start()
    {
        ramSlider.onValueChanged.AddListener(_ => UpdateLabels());
        psuSlider.onValueChanged.AddListener(_ => UpdateLabels());
        gpuToggle.onValueChanged.AddListener(_ => UpdateLabels());
        liquidToggle.onValueChanged.AddListener(_ => UpdateLabels());
        budgetField.onValueChanged.AddListener(_ => UpdateLabels());
        hintsToggle.onValueChanged.AddListener(ApplyHints);
        saveButton.onClick.AddListener(Save);
        resetButton.onClick.AddListener(ResetForm);

        string json = PlayerPrefs.GetString(Key, "");
        var d = json.Length > 0 ? JsonUtility.FromJson<Data>(json) : new Data();
        Apply(d);
        SetStatus(json.Length > 0 ? $"Завантажено збережену конфігурацію «{d.name}»" : "Заповніть форму і натисніть «Зберегти»",
            EventLog.Info);
    }

    int Ram => RamSizes[(int)ramSlider.value];
    int Psu => (int)psuSlider.value * 50;
    int Budget => int.TryParse(budgetField.text, out int b) ? b : 0;

    // Орієнтовна вартість за вибраними параметрами
    int Cost => 12000 + Ram * 180 + Psu * 4 + (gpuToggle.isOn ? 15000 : 0) + (liquidToggle.isOn ? 3500 : 0);

    void Apply(Data d)
    {
        nameField.text = d.name;
        budgetField.text = d.budget.ToString();
        ramSlider.value = d.ramIndex;
        psuSlider.value = d.psuSteps;
        gpuToggle.isOn = d.gpu;
        liquidToggle.isOn = d.liquid;
        hintsToggle.isOn = d.hints;
        ApplyHints(d.hints);
        UpdateLabels();
    }

    Data Collect() => new Data
    {
        name = nameField.text.Trim(),
        budget = Budget,
        ramIndex = (int)ramSlider.value,
        psuSteps = (int)psuSlider.value,
        gpu = gpuToggle.isOn,
        liquid = liquidToggle.isOn,
        hints = hintsToggle.isOn,
    };

    void UpdateLabels()
    {
        ramValue.text = $"{Ram} ГБ";
        psuValue.text = $"{Psu} Вт";
        int cost = Cost;
        string c = cost > Budget ? "FF8080" : "80FF99";
        costValue.text = $"Орієнтовна вартість: <color=#{c}>{cost.ToString("N0", CultureInfo.InvariantCulture).Replace(',', ' ')} грн</color>";
    }

    // Повертає текст першої помилки або null
    string Validate(Data d)
    {
        if (d.name.Length < 2) return "Вкажіть назву конфігурації (мінімум 2 символи)";
        if (d.budget < 5000 || d.budget > 300000) return "Бюджет має бути від 5 000 до 300 000 грн";
        if (d.gpu && Psu < 550) return "Для дискретної відеокарти потрібен БЖ від 550 Вт";
        if (Cost > d.budget) return "Орієнтовна вартість перевищує бюджет";
        return null;
    }

    public void Save()
    {
        var d = Collect();
        string error = Validate(d);
        if (error != null)
        {
            SetStatus("Не збережено: " + error, EventLog.Bad);
            EventLog.Add("Форма: " + error, EventLog.Warn);
            return;
        }
        PlayerPrefs.SetString(Key, JsonUtility.ToJson(d));
        PlayerPrefs.Save();
        SetStatus($"Збережено «{d.name}» о {DateTime.Now:HH:mm:ss}", EventLog.Good);
        EventLog.Add($"Конфігурацію «{d.name}» збережено: RAM {Ram} ГБ, БЖ {Psu} Вт, бюджет {d.budget} грн", EventLog.Good);
    }

    public void ResetForm()
    {
        Apply(new Data());
        SetStatus("Значення скинуто до типових (ще не збережено)", EventLog.Warn);
        EventLog.Add("Форму скинуто до типових значень");
    }

    // Перемикач впливає на сцену: індикатори та підказки слотів у корпусі
    void ApplyHints(bool on)
    {
        foreach (var s in sockets)
        {
            if (s.indicator) s.indicator.enabled = on;
            var hint = s.GetComponent<SocketHint>();
            if (hint) hint.enabled = on;
        }
    }

    void SetStatus(string text, Color color)
    {
        status.text = text;
        status.color = color;
    }
}
