@echo off
REM Publica Nomifix como .exe unico autocontenido para Windows x64
dotnet publish "%~dp0Nomifix.csproj" -c Release -r win-x64 --self-contained true /p:PublishSingleFile=true
if errorlevel 1 exit /b 1
echo.
echo Ejecutable en: %~dp0bin\Release\net8.0-windows\win-x64\publish\Nomifix.exe
pause
