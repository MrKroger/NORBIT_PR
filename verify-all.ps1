# ============================================================================
#  Полная проверка практики: сборка, тесты, все консольные задания,
#  проверка БД и проверка бизнес-правил финального веб-сервиса.
#
#  Запуск из корня репозитория:
#      powershell -ExecutionPolicy Bypass -File verify-all.ps1
#      verify-all.cmd
#
#  Параметры:
#      -NoBuild     не собирать проекты (быстрее, если уже собрано)
#      -SkipApi     не проверять финальное веб-приложение
# ============================================================================

param(
    [switch]$NoBuild,
    [switch]$SkipApi
)

$ErrorActionPreference = "Continue"
[Console]::OutputEncoding = [Text.Encoding]::UTF8
Set-Location $PSScriptRoot

$script:passed = 0
$script:failed = 0
$script:failures = @()

function Write-Section {
    param([string]$Title)
    Write-Host ""
    Write-Host ("=== " + $Title + " " + ("=" * [Math]::Max(3, 62 - $Title.Length))) -ForegroundColor Cyan
}

function Write-Pass {
    param([string]$Title, [string]$Detail = "")
    $script:passed++
    if ($Detail) { Write-Host ("  [PASS] {0} — {1}" -f $Title, $Detail) -ForegroundColor Green }
    else { Write-Host ("  [PASS] {0}" -f $Title) -ForegroundColor Green }
}

function Write-Fail {
    param([string]$Title, [string]$Detail = "")
    $script:failed++
    $script:failures += "$Title — $Detail"
    Write-Host ("  [FAIL] {0} — {1}" -f $Title, $Detail) -ForegroundColor Red
}

function Test-Expectations {
    param(
        [string]$Title,
        [string]$Output,
        [int]$ExitCode,
        [string[]]$Expect
    )

    $missing = @($Expect | Where-Object { -not $Output.Contains($_) })

    if ($ExitCode -ne 0) {
        Write-Fail $Title "код возврата $ExitCode"
        return
    }

    if ($missing.Count -gt 0) {
        Write-Fail $Title ("не найдено в выводе: " + ($missing -join "; "))
        return
    }

    Write-Pass $Title ("ожидаемые строки найдены (" + $Expect.Count + ")")
}

function Invoke-ConsoleTask {
    param(
        [string]$Title,
        [string]$Project,
        [string]$InputText,
        [string[]]$Expect
    )

    Write-Section $Title

    $token = [Guid]::NewGuid().ToString("N")
    $stdOutPath = Join-Path $env:TEMP "verify-$token.out.txt"
    $stdInPath = Join-Path $env:TEMP "verify-$token.in.txt"
    $cmdPath = Join-Path $env:TEMP "verify-$token.cmd"

    # Запуск идёт через cmd с файловым перенаправлением.
    # Start-Process -Wait здесь не годится: LocalDB запускает sqlservr как
    # осиротевший процесс, тот наследует перенаправленный поток, и ожидание
    # закрытия файла висит бесконечно (проявлялось на задании с БД).
    # cmd же ждёт только саму команду и завершается вместе с dotnet run.
    $runLine = 'dotnet run --project "{0}" --no-build > "{1}" 2>&1' -f $Project, $stdOutPath
    $lines = @(
        '@echo off',
        'chcp 65001 >nul',
        $runLine
    )

    if ($InputText) {
        # Ввод через файл: пайп PowerShell в stdin добавляет BOM в первую строку,
        # из-за чего Convert.ToDecimal/ToInt32 в заданиях 1–3 падают на первом вводе.
        [IO.File]::WriteAllText($stdInPath, $InputText, (New-Object Text.UTF8Encoding($false)))
        $lines[2] = $runLine + ' < "' + $stdInPath + '"'
    }

    [IO.File]::WriteAllLines($cmdPath, $lines, (New-Object Text.ASCIIEncoding))

    & cmd.exe /c "`"$cmdPath`""
    $exitCode = $LASTEXITCODE

    $output = ""
    if (Test-Path $stdOutPath) {
        for ($attempt = 1; $attempt -le 5; $attempt++) {
            try {
                $output = [IO.File]::ReadAllText($stdOutPath, [Text.Encoding]::UTF8)
                break
            }
            catch {
                Start-Sleep -Milliseconds 300
            }
        }
    }

    Remove-Item $stdOutPath, $stdInPath, $cmdPath -Force -ErrorAction SilentlyContinue

    Write-Host ($output.TrimEnd())
    Test-Expectations -Title $Title -Output $output -ExitCode $exitCode -Expect $Expect
}

# ---------------------------------------------------------------- окружение
Write-Section "Окружение"

$dotnet = (Get-Command dotnet -ErrorAction SilentlyContinue)
if ($dotnet) { Write-Pass "dotnet найден" (& dotnet --version) } else { Write-Fail "dotnet не найден" "" }

$localDb = (Get-Command SqlLocalDB -ErrorAction SilentlyContinue)
if ($localDb) { Write-Pass "SqlLocalDB найден" (Split-Path $localDb.Source -Leaf) } else { Write-Fail "SqlLocalDB не найден" "задания с БД не пройдут" }

if (-not $SkipApi) {
    $node = (Get-Command node -ErrorAction SilentlyContinue)
    if ($node) { Write-Pass "node найден" (& node --version) } else { Write-Fail "node не найден" "нужен для Vue-клиента" }
}

# --------------------------------------------------------------------- сборка
if (-not $NoBuild) {
    Write-Section "Сборка проектов"

    $projects = @(
        "Type_Data\Hard_Persent",
        "Type_Data\N-Pomb",
        "OOP",
        "Collections",
        "Delegate",
        "StoreAnalytics",
        "UnitTesting\BookingSystem",
        "UnitTesting\BookingSystem.Tests",
        "Database\DbCheck",
        "DbCrud",
        "HttpTasks",
        "FinalProject\TimeTracking.Api"
    )

    foreach ($project in $projects) {
        $buildOutput = (& dotnet build $project -v q --nologo 2>&1 | Out-String)
        if ($LASTEXITCODE -eq 0) {
            Write-Pass $project "собрано"
        }
        else {
            Write-Fail $project "ошибка сборки"
            Write-Host $buildOutput
        }
    }
}

# -------------------------------------------------------------- консольные
Invoke-ConsoleTask -Title "Задание 1. Сложные проценты" -Project "Type_Data\Hard_Persent" `
    -InputText "1000`n3`n10`n" -Expect @("1100,00", "1210,00", "1331,00")

Invoke-ConsoleTask -Title "Задание 2. Ромб из X" -Project "Type_Data\N-Pomb" `
    -InputText "5`n" -Expect @("Результат:", "X   X")

Invoke-ConsoleTask -Title "Задание 3. ООП: Rectangle" -Project "OOP" `
    -InputText "10`n20`n30`n40`n" -Expect @("Площадь: 1200,00", "Периметр: 140,00")

Invoke-ConsoleTask -Title "Задание 4. Коллекции: SmartStack" -Project "Collections" `
    -InputText "`n" -Expect @("вершина должна быть C): C", "вершина F): F E D C B A")

Invoke-ConsoleTask -Title "Задание 5. Делегаты и события" -Project "Delegate" `
    -InputText "`n" -Expect @("[EMAIL]", "[SMS]", "УСПЕХ: заказ #102", "Ожидаемая демонстрационная ошибка")

Invoke-ConsoleTask -Title "Задание 6. LINQ: аналитика магазина" -Project "StoreAnalytics" `
    -InputText "" -Expect @("Общие показатели магазина", "Всего товаров:")

# ------------------------------------------------------------------- тесты
Write-Section "Задание 7. Unit-тесты BookingService"
$testOutput = (& dotnet test "UnitTesting\BookingSystem.Tests" --no-build --nologo 2>&1 | Out-String)
Write-Host ($testOutput.TrimEnd())
$testsPassed = ($testOutput -match "пройдено\s+21") -and ($testOutput -match "не пройдено\s+0")
if ($LASTEXITCODE -eq 0 -and $testsPassed) {
    Write-Pass "21 тест пройден" "0 сбоев"
}
else {
    Write-Fail "Unit-тесты" "см. вывод выше"
}

# ---------------------------------------------------------------------- БД
Invoke-ConsoleTask -Title "Задание 8. Базы данных (скрипты + отчёт)" -Project "Database\DbCheck" `
    -InputText "" -Expect @("ИТОГО: пройдено", "не пройдено 0")

# ------------------------------------------------------------------- CRUD
Invoke-ConsoleTask -Title "Задание 9. CRUD через ADO.NET и EF" -Project "DbCrud" `
    -InputText "" -Expect @("ADO.NET: показать все", "EF Core: показать все", "Сравнить результаты", "Удаление выполнено: True")

# ------------------------------------------------------------------- HTTP
Invoke-ConsoleTask -Title "Задание 10. HTTP: ЦБ РФ и REST API" -Project "HttpTasks" `
    -InputText "" -Expect @("Курсы валют ЦБ РФ", "руб.")

# --------------------------------------------------------------- финальное
if (-not $SkipApi) {
    Write-Section "Задание 11. Финальное: бизнес-правила API"
    $apiOutput = (& powershell -ExecutionPolicy Bypass -File "FinalProject\verify-api.ps1" 2>&1 | Out-String)
    $apiExit = $LASTEXITCODE
    Write-Host ($apiOutput.TrimEnd())
    Test-Expectations -Title "Финальное задание" -Output $apiOutput -ExitCode $apiExit -Expect @("ИТОГО: пройдено", "не пройдено 0")
}

# -------------------------------------------------------------------- итог
Write-Host ""
Write-Host "============================================================" -ForegroundColor Cyan
Write-Host (" ИТОГО ПО ПРАКТИКЕ: пройдено {0}, не пройдено {1}" -f $script:passed, $script:failed) -ForegroundColor Cyan
Write-Host "============================================================" -ForegroundColor Cyan

if ($script:failed -gt 0) {
    Write-Host ""
    Write-Host "Не пройдено:" -ForegroundColor Red
    foreach ($failure in $script:failures) {
        Write-Host ("  - " + $failure) -ForegroundColor Red
    }

    exit 2
}

Write-Host "Всё готово к проверке и загрузке на GitHub." -ForegroundColor Green
exit 0
