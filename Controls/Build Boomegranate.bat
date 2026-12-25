@echo off
title Build Boomegranate
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0Build.ps1"
set "RESULT=%ERRORLEVEL%"
echo.
pause
exit /b %RESULT%
