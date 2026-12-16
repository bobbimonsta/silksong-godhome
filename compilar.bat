@echo off
rem Compila Godhome.dll desde este repositorio y lo instala donde tengas el mod
rem (carpeta del juego, Cogfly, r2modman o Gale). Detalles en scripts\compilar.ps1.
rem Uso:  compilar.bat  |  compilar.bat -Elegir  |  compilar.bat -Refs
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0scripts\compilar.ps1" %*
set "RC=%ERRORLEVEL%"
echo.
pause
exit /b %RC%
