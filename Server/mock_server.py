"""Локальний мок-сервер для ЛР5: телеметрія тестового стенду ПК і прийом звітів візарду.

Запуск:  python Server/mock_server.py [--host 127.0.0.1] [--port 8085]
Лише стандартна бібліотека Python 3.8+.

  GET  /api/health              – перевірка зв'язку
  GET  /api/telemetry           – поточні показники датчиків (змінюються з часом)
  GET  /api/reports?limit=N     – останні прийняті звіти
  POST /api/reports             – прийняти звіт візарду (JSON), відповідь 201 з номером

Параметри для перевірки мережевих станів у будь-якому запиті:
  ?delay=2    – відповісти із затримкою 2 с (повільна мережа)
  ?fail=500   – повернути помилку з цим HTTP-кодом
"""
import argparse
import json
import math
import random
import sys
import threading
import time
from datetime import datetime, timezone
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path
from urllib.parse import parse_qs, urlparse

DATA_FILE = Path(__file__).with_name("reports.jsonl")
REQUIRED = ("reportId", "userId", "sessionId", "wizard", "durationSec", "score", "total", "errors")
START = time.time()

# Датчики стенду: id, назва, одиниця, мінімум і максимум шкали, поріг попередження, поріг аварії
SENSORS = [
    ("cpu_temp", "Температура CPU", "°C", 30, 100, 80, 90),
    ("gpu_temp", "Температура GPU", "°C", 30, 95, 78, 87),
    ("cpu_load", "Навантаження CPU", "%", 0, 100, 85, 95),
    ("fan_rpm", "Вентилятор CPU", "об/хв", 0, 2200, 1900, 2100),
    ("power", "Споживання", "Вт", 0, 650, 500, 600),
]

lock = threading.Lock()
reports = []


def now_iso():
    return datetime.now(timezone.utc).astimezone().isoformat(timespec="seconds")


def telemetry():
    # Навантаження – повільна синусоїда з шумом (стрес-тест хвилями), решта величин залежить від нього
    t = time.time() - START
    load = 52 + 40 * math.sin(t / 9) + random.uniform(-4, 4)
    load = max(3.0, min(100.0, load))
    cpu_t = 38 + load * 0.5 + random.uniform(-1, 1)
    gpu_t = 35 + load * 0.45 + random.uniform(-1.5, 1.5)
    fan = 600 + max(0.0, cpu_t - 40) * 32 + random.uniform(-30, 30)
    power = 70 + load * 4.3 + random.uniform(-8, 8)
    values = {"cpu_temp": cpu_t, "gpu_temp": gpu_t, "cpu_load": load, "fan_rpm": fan, "power": power}

    sensors = []
    for sid, name, unit, lo, hi, warn, crit in SENSORS:
        v = round(values[sid], 1)
        state = "critical" if v >= crit else "warning" if v >= warn else "ok"
        sensors.append({"id": sid, "name": name, "unit": unit, "value": v,
                        "min": lo, "max": hi, "warn": warn, "state": state})
    return {"bench": "Тестовий стенд №1 (i5 / DDR5 / RTX)", "timestamp": now_iso(),
            "uptimeSec": int(t), "sensors": sensors}


class Handler(BaseHTTPRequestHandler):
    server_version = "VRLabsMock/1.0"

    def log_message(self, fmt, *args):
        print(f"{datetime.now():%H:%M:%S}  {self.address_string()}  {fmt % args}")

    def send_json(self, code, obj):
        body = json.dumps(obj, ensure_ascii=False).encode("utf-8")
        self.send_response(code)
        self.send_header("Content-Type", "application/json; charset=utf-8")
        self.send_header("Content-Length", str(len(body)))
        self.end_headers()
        self.wfile.write(body)

    def common(self):
        # Спільна обробка тестових параметрів delay / fail; повертає (шлях, параметри) або None, якщо відповідь уже надіслано
        url = urlparse(self.path)
        q = parse_qs(url.query)
        delay = float(q.get("delay", ["0"])[0])
        if delay > 0:
            time.sleep(min(delay, 30))
        fail = q.get("fail", [None])[0]
        if fail:
            self.send_json(int(fail), {"error": f"Імітована помилка сервера {fail}"})
            return None
        return url.path.rstrip("/"), q

    def do_GET(self):
        r = self.common()
        if r is None:
            return
        path, q = r
        if path == "/api/health":
            self.send_json(200, {"status": "ok", "time": now_iso(), "reports": len(reports)})
        elif path == "/api/telemetry":
            self.send_json(200, telemetry())
        elif path == "/api/reports":
            limit = int(q.get("limit", ["5"])[0])
            with lock:
                items = reports[-limit:][::-1]
            self.send_json(200, {"total": len(reports), "items": items})
        else:
            self.send_json(404, {"error": f"Невідомий шлях {path}"})

    def do_POST(self):
        r = self.common()
        if r is None:
            return
        path, _ = r
        if path != "/api/reports":
            self.send_json(404, {"error": f"Невідомий шлях {path}"})
            return
        if "application/json" not in self.headers.get("Content-Type", ""):
            self.send_json(415, {"error": "Очікується Content-Type: application/json"})
            return
        try:
            length = int(self.headers.get("Content-Length", 0))
            data = json.loads(self.rfile.read(length).decode("utf-8"))
        except (ValueError, UnicodeDecodeError) as e:
            self.send_json(400, {"error": f"Некоректний JSON: {e}"})
            return
        missing = [k for k in REQUIRED if k not in data]
        if missing:
            self.send_json(400, {"error": "Бракує полів: " + ", ".join(missing)})
            return

        with lock:
            duplicate = next((x for x in reports if x["reportId"] == data["reportId"]), None)
            if duplicate is not None:
                rec = duplicate
            else:
                rec = {"id": len(reports) + 1, "receivedAt": now_iso(), "reportId": data["reportId"],
                       "userId": data["userId"], "score": data["score"], "total": data["total"],
                       "errors": data["errors"], "durationSec": data["durationSec"], "passed": data.get("passed", False)}
                reports.append(rec)
                with DATA_FILE.open("a", encoding="utf-8") as f:
                    f.write(json.dumps(dict(data, receivedAt=rec["receivedAt"]), ensure_ascii=False) + "\n")
        # Повторне надсилання того самого звіту (reportId) не дублює запис – ідемпотентний POST
        print(f"   звіт №{rec['id']}: {data['userId']}, {data['score']}/{data['total']}, "
              f"помилок {data['errors']}, {data['durationSec']} с")
        self.send_json(200 if duplicate else 201,
                       {"id": rec["id"], "receivedAt": rec["receivedAt"],
                        "message": "Звіт уже був прийнятий" if duplicate else "Звіт прийнято"})


def load_reports():
    # Звіти з попередніх запусків – нумерація продовжується
    if not DATA_FILE.exists():
        return
    for line in DATA_FILE.read_text(encoding="utf-8").splitlines():
        d = json.loads(line)
        reports.append({"id": len(reports) + 1, "receivedAt": d.get("receivedAt", ""), "reportId": d["reportId"],
                        "userId": d["userId"], "score": d["score"], "total": d["total"], "errors": d["errors"],
                        "durationSec": d["durationSec"], "passed": d.get("passed", False)})


def main():
    ap = argparse.ArgumentParser(description="Мок-сервер ЛР5")
    ap.add_argument("--host", default="127.0.0.1", help="0.0.0.0 – доступ із шолома в локальній мережі")
    ap.add_argument("--port", type=int, default=8085)
    a = ap.parse_args()
    sys.stdout.reconfigure(line_buffering=True)
    load_reports()
    srv = ThreadingHTTPServer((a.host, a.port), Handler)
    print(f"Мок-сервер ЛР5: http://{a.host}:{a.port}/api/telemetry  (Ctrl+C – зупинити)")
    try:
        srv.serve_forever()
    except KeyboardInterrupt:
        print("Сервер зупинено")


if __name__ == "__main__":
    main()
