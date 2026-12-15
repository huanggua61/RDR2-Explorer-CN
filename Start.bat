@echo off
setlocal
cd /d "%~dp0"
where py >nul 2>&1
if errorlevel 1 (
  python -B server.py
) else (
  py -3 -B server.py
)
if errorlevel 1 pause