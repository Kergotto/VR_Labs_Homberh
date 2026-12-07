using System;

// Структури JSON для JsonUtility: імена полів збігаються з ключами JSON

[Serializable]
public class SensorDto
{
    public string id, name, unit, state;    // state: ok / warning / critical
    public float value, min, max, warn;
}

[Serializable]
public class TelemetryDto
{
    public string bench, timestamp;
    public int uptimeSec;
    public SensorDto[] sensors;
}

[Serializable]
public class ReportItemDto
{
    public int id, score, total, errors;
    public string receivedAt, userId;
    public float durationSec;
    public bool passed;
}

[Serializable]
public class ReportListDto
{
    public int total;
    public ReportItemDto[] items;
}

// Відповідь НБУ – масив верхнього рівня, тому перед розбором загортаємо його в об'єкт { "items": [...] }
[Serializable]
public class NbuRateDto
{
    public string txt, cc, exchangedate;
    public float rate;
}

[Serializable]
public class NbuRateList
{
    public NbuRateDto[] items;
}

[Serializable]
public class MistakeDto
{
    public string step, question, chosen, correct;
}

[Serializable]
public class DeviceDto
{
    public string model, os, platform, unity, app;
}

// Звіт про проходження візарду, що надсилається POST-запитом
[Serializable]
public class WizardReportDto
{
    public string reportId, userId, userName, sessionId, wizard;
    public string startedAt, finishedAt;
    public int durationSec, score, total, errors;
    public bool passed, practiceDone;
    public MistakeDto[] mistakes;
    public DeviceDto device;
}

[Serializable]
public class ReportAckDto
{
    public int id;
    public string receivedAt, message;
}
