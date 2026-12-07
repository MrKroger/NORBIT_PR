@echo off
rem ============================================================
rem  Per-criterion test report for BookingServiceTests.
rem  Usage:  run-tests.cmd
rem  The script runs the suite once per task criterion and then
rem  the full suite. ASCII only on purpose: it works in any
rem  console codepage on any Windows.
rem ============================================================
setlocal
cd /d "%~dp0"

echo Building test project...
dotnet build BookingSystem.Tests -v q --nologo
if errorlevel 1 goto :fail

call :group "1/6  Success booking"       "Success"
call :group "2/6  Payment declined"      "PaymentFailure"
call :group "3/6  Payment exception"     "PaymentException"
call :group "4/6  Validation"            "Validation"
call :group "5/6  Availability"          "Availability"
call :group "6/6  Total amount"          "Calculation"

echo.
echo ============================================================
echo  FULL SUITE
echo ============================================================
dotnet test BookingSystem.Tests --no-build
goto :end

:group
echo.
echo ============================================================
echo  CRITERION %~1
echo ============================================================
dotnet test BookingSystem.Tests --no-build --filter "TestCategory=%~2" --logger "console;verbosity=detailed"
exit /b 0

:fail
echo.
echo BUILD FAILED - see the output above.
endlocal
exit /b 1

:end
endlocal
