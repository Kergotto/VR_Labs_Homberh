@echo off
rem Запуск мок-сервера ЛР5 (порт 8085)
chcp 65001 >nul
title Мок-сервер ЛР5
cd /d "%~dp0"
python mock_server.py %*
pause
