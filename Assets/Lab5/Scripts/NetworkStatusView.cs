using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Рядок мережевого статусу: індикатор (крутиться під час запиту), колір стану, останнє повідомлення, лічильники
public class NetworkStatusView : MonoBehaviour
{
    public ApiClient api;
    public Image dot;
    public RectTransform spinner;
    public TMP_Text message, counters;

    static readonly Color Idle = new Color(0.55f, 0.6f, 0.68f);
    static readonly Color Loading = new Color(0.25f, 0.6f, 1f);
    static readonly Color Success = new Color(0.3f, 0.85f, 0.45f);
    static readonly Color Error = new Color(0.95f, 0.3f, 0.3f);

    void OnEnable()
    {
        api.StatusChanged += OnStatus;
        OnStatus(api.State, api.Message);    // планшет могли закрити – показуємо поточний стан
    }

    void OnDisable() => api.StatusChanged -= OnStatus;

    void OnStatus(NetState s, string msg)
    {
        string head = s switch
        {
            NetState.Loading => "Мережа: завантаження",
            NetState.Success => "Мережа: успіх",
            NetState.Error => "Мережа: помилка",
            _ => "Мережа: очікування",
        };
        message.text = $"<b>{head}</b>  <size=85%>{msg}</size>";
        dot.color = s switch { NetState.Loading => Loading, NetState.Success => Success, NetState.Error => Error, _ => Idle };
    }

    void Update()
    {
        // Поки є активні запити – обертовий індикатор замість крапки
        bool busy = api.Active > 0;
        spinner.gameObject.SetActive(busy);
        dot.enabled = !busy;
        if (busy) spinner.Rotate(0f, 0f, -360f * Time.unscaledDeltaTime);
        counters.text = $"запитів {api.Total} · помилок {api.Failed}";
    }
}
