@echo off
rem ============================================================
rem  Final task: start API + Vue dev server together.
rem
rem  Usage:
rem    dev.cmd        - stop old API, reset local DB, start both
rem    dev.cmd keep   - keep existing DB data, just start both
rem
rem  API    : http://localhost:5000  (Swagger: /swagger)
rem  Client : http://localhost:5173  (Vite dev server, hot reload)
rem ============================================================
setlocal
cd /d "%~dp0"

rem --- make sure Node.js tools are reachable even if PATH is stale ---
where npm >nul 2>&1
if errorlevel 1 set "PATH=%PATH%;C:\Program Files\nodejs"
where npm >nul 2>&1
if errorlevel 1 (
    echo ERROR: npm not found. Install Node.js LTS and reopen this window.
    pause
    exit /b 1
)

if /i "%~1"=="keep" goto :start

echo [1/3] Stopping old API and removing the local database...
taskkill /IM TimeTracking.Api.exe /F >nul 2>&1
del /q "TimeTracking.Api\timetracking.db" >nul 2>&1
del /q "TimeTracking.Api\timetracking.db-shm" >nul 2>&1
del /q "TimeTracking.Api\timetracking.db-wal" >nul 2>&1

:start
if not exist "client\node_modules" (
    echo [2/4] First run: installing client dependencies...
    pushd "client"
    call npm install --no-fund --no-audit
    popd
)

echo [3/4] Starting API on http://localhost:5000 ...
start "TimeTracking API" /D "%~dp0TimeTracking.Api" cmd /k "dotnet run --urls http://localhost:5000"
timeout /t 6 >nul

echo [4/4] Starting Vue dev server on http://localhost:5173 ...
start "TimeTracking Client" /D "%~dp0client" cmd /k "npm run dev"

echo.
echo ============================================================
echo  API      : http://localhost:5000/swagger
echo  Client   : http://localhost:5173
echo  Stop all : taskkill /IM TimeTracking.Api.exe /F
echo             taskkill /IM node.exe /F
echo ============================================================
echo  Two new console windows were opened; close them to stop.
endlocal
