@echo off
REM Genera el ZIP de distribucion en dist\
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0publicar.ps1"
exit /b %errorlevel%
