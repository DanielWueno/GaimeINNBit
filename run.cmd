@echo off
REM Compila y lanza TankTrayGame usando rutas relativas al script
dotnet build "%~dp0TankTrayGame"
if %errorlevel% neq 0 (
    echo Error en la compilacion.
    pause
    exit /b 1
)
start "" "%~dp0TankTrayGame\bin\Debug\net10.0-windows\TankTrayGame.exe"
