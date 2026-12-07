@echo off
rem ============================================================
rem  Final task: stop the API and remove the local SQLite DB,
rem  so the next start creates a clean database.
rem ============================================================
setlocal
cd /d "%~dp0"

echo Stopping API...
taskkill /IM TimeTracking.Api.exe /F >nul 2>&1

echo Removing local database files...
del /q "TimeTracking.Api\timetracking.db" >nul 2>&1
del /q "TimeTracking.Api\timetracking.db-shm" >nul 2>&1
del /q "TimeTracking.Api\timetracking.db-wal" >nul 2>&1

echo Done. The database will be recreated on the next start.
endlocal
