using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

public enum NetState { Idle, Loading, Success, Error }

// Результат запиту: дані або опис помилки, HTTP-код і тривалість
public class ApiResult<T>
{
    public bool ok;
    public long code;
    public T data;
    public string error;
    public int ms;
}

// Мережевий модуль на UnityWebRequest: GET/POST JSON, тайм-аут, повтор GET при обриві, спільний мережевий статус для UI
public class ApiClient : MonoBehaviour
{
    public string baseUrl = "http://127.0.0.1:8085";
    public int timeoutSec = 5;
    public int getRetries = 1;          // скільки разів повторити GET після помилки з'єднання

    // Режими перевірки мережевих станів (перемикаються з дашборду)
    public bool simulateSlow;           // сервер відповідає із затримкою 2 с
    public bool simulateOffline;        // запит на закритий порт – помилка з'єднання
    public bool simulateServerError;    // сервер повертає HTTP 500

    public event Action<NetState, string> StatusChanged;
    public NetState State { get; private set; } = NetState.Idle;
    public string Message { get; private set; } = "Запитів ще не було";
    public int Active { get; private set; }
    public int Total { get; private set; }
    public int Failed { get; private set; }

    [Serializable] class ErrorBody { public string error; }

    // Повна адреса: відносний шлях іде на наш сервер (з тестовими параметрами), абсолютна – як є
    public string Url(string path)
    {
        if (path.StartsWith("http")) return path;
        string host = simulateOffline ? "http://127.0.0.1:9" : baseUrl.TrimEnd('/');
        string q = simulateSlow ? "delay=2" : "";
        if (simulateServerError) q += (q.Length > 0 ? "&" : "") + "fail=500";
        return host + path + (q.Length > 0 ? (path.Contains("?") ? "&" : "?") + q : "");
    }

    public Coroutine GetText(string path, Action<ApiResult<string>> done)
        => StartCoroutine(Send(() => UnityWebRequest.Get(Url(path)), "GET " + Short(path), getRetries, s => s, done));

    public Coroutine Get<T>(string path, Action<ApiResult<T>> done)
        => StartCoroutine(Send(() => UnityWebRequest.Get(Url(path)), "GET " + Short(path), getRetries, JsonUtility.FromJson<T>, done));

    // POST не повторюється автоматично: повтор робить користувач, а сервер не дублює звіт з тим самим reportId
    public Coroutine Post<TReq, TResp>(string path, TReq body, Action<ApiResult<TResp>> done)
    {
        string json = JsonUtility.ToJson(body);
        return StartCoroutine(Send(() =>
        {
            var req = new UnityWebRequest(Url(path), UnityWebRequest.kHttpVerbPOST)
            {
                uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json)),
                downloadHandler = new DownloadHandlerBuffer(),
            };
            req.SetRequestHeader("Content-Type", "application/json; charset=utf-8");
            return req;
        }, "POST " + Short(path), 0, JsonUtility.FromJson<TResp>, done));
    }

    IEnumerator Send<T>(Func<UnityWebRequest> make, string label, int retries, Func<string, T> parse, Action<ApiResult<T>> done)
    {
        Active++;
        Total++;
        Raise(NetState.Loading, $"Завантаження: {label}…");
        var res = new ApiResult<T>();
        float t0 = Time.realtimeSinceStartup;

        for (int attempt = 0; ; attempt++)
        {
            using var req = make();
            req.timeout = timeoutSec;
            req.SetRequestHeader("Accept", "application/json");
            yield return req.SendWebRequest();

            res.code = req.responseCode;
            if (req.result == UnityWebRequest.Result.Success)
            {
                try
                {
                    res.data = parse(req.downloadHandler.text);
                    res.ok = true;
                }
                catch (Exception e)
                {
                    res.error = "Некоректна відповідь: " + e.Message;
                }
                break;
            }
            if (req.result == UnityWebRequest.Result.ProtocolError)
            {
                // Сервер відповів кодом помилки – текст беремо з JSON-поля error, якщо він є
                res.error = $"HTTP {req.responseCode}: " + ServerError(req.downloadHandler?.text, req.error);
                break;
            }
            res.error = req.error == "Request timeout" ? $"Тайм-аут {timeoutSec} с" : "Помилка з'єднання: " + req.error;
            if (attempt >= retries) break;
            Raise(NetState.Loading, $"Повтор {attempt + 1}: {label}…");
            yield return new WaitForSecondsRealtime(0.5f);
        }

        res.ms = Mathf.RoundToInt((Time.realtimeSinceStartup - t0) * 1000f);
        Active--;
        if (res.ok) Raise(NetState.Success, $"{res.code} OK · {label} · {res.ms} мс");
        else
        {
            Failed++;
            Raise(NetState.Error, $"{res.error} · {label}");
            Debug.LogWarning($"[ApiClient] {label}: {res.error}");
        }
        done?.Invoke(res);
    }

    static string ServerError(string body, string fallback)
    {
        try
        {
            var e = JsonUtility.FromJson<ErrorBody>(body);
            if (!string.IsNullOrEmpty(e?.error)) return e.error;
        }
        catch (Exception) { }
        return fallback;
    }

    static string Short(string path) => path.StartsWith("http") ? new Uri(path).Host : path.Split('?')[0];

    void Raise(NetState s, string msg)
    {
        State = s;
        Message = msg;
        StatusChanged?.Invoke(s, msg);
    }
}
