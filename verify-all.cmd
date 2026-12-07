@echo off
rem ============================================================
rem  Full practice check: build, tests, every task,
rem  database report and final web service rules.
rem  ASCII only on purpose (works in any console codepage).
rem
rem  Usage:  verify-all.cmd
rem ============================================================
setlocal
cd /d "%~dp0"

powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0verify-all.ps1" %*
set "exitCode=%ERRORLEVEL%"

echo.
if not "%exitCode%"=="0" (
    echo Check finished with findings. Exit code: %exitCode%
) else (
    echo All checks passed.
)

endlocal & exit /b %exitCode%
