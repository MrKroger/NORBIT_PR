# ============================================================================
#  Проверка бизнес-правил финального задания (учёт рабочего времени).
#
#  Запуск из корня репозитория:
#      powershell -ExecutionPolicy Bypass -File FinalProject\verify-api.ps1
#
#  Скрипт сам поднимает API на http://localhost:5000, если он не запущен,
#  прогоняет все правила задания, создаёт и удаляет только свои тестовые
#  данные и печатает итоговый отчёт PASS/FAIL.
# ============================================================================

param(
    [string]$BaseUrl = "http://localhost:5000",
    [switch]$KeepRunning
)

$ErrorActionPreference = "Stop"
[Console]::OutputEncoding = [Text.Encoding]::UTF8

$script:passed = 0
$script:failed = 0
$script:apiProcess = $null

function Write-Line {
    param([string]$Text = "")
    Write-Host $Text
}

function Assert-Status {
    param(
        [string]$Title,
        [int]$Expected,
        $Response
    )

    $actual = $Response.Status
    if ($actual -eq $Expected) {
        $script:passed++
        Write-Host ("  [PASS] {0,-58} ожидали {1}, получили {2}" -f $Title, $Expected, $actual) -ForegroundColor Green
        return
    }

    $script:failed++
    Write-Host ("  [FAIL] {0,-58} ожидали {1}, получили {2}" -f $Title, $Expected, $actual) -ForegroundColor Red
    if ($Response.Content) {
        $short = $Response.Content
        if ($short.Length -gt 220) { $short = $short.Substring(0, 220) + "..." }
        Write-Host ("         ответ: " + $short) -ForegroundColor DarkGray
    }
}

function Assert-Value {
    param(
        [string]$Title,
        $Expected,
        $Actual
    )

    $equal = "$Expected" -eq "$Actual"

    if (-not $equal) {
        $expectedNumber = 0.0
        $actualNumber = 0.0
        if ([double]::TryParse("$Expected", [ref]$expectedNumber) -and
            [double]::TryParse("$Actual", [ref]$actualNumber)) {
            $equal = $expectedNumber -eq $actualNumber
        }
    }

    if ($equal) {
        $script:passed++
        Write-Host ("  [PASS] {0,-58} ожидали {1}, получили {2}" -f $Title, $Expected, $Actual) -ForegroundColor Green
        return
    }

    $script:failed++
    Write-Host ("  [FAIL] {0,-58} ожидали {1}, получили {2}" -f $Title, $Expected, $Actual) -ForegroundColor Red
}

function Invoke-Api {
    param(
        [string]$Method,
        [string]$Path,
        $Body
    )

    $params = @{
        Uri                = "$BaseUrl$Path"
        Method             = $Method
        UseBasicParsing    = $true
        TimeoutSec         = 30
        Headers            = @{ Accept = "application/json" }
    }

    if ($null -ne $Body) {
        $params.ContentType = "application/json; charset=utf-8"
        $params.Body = ($Body | ConvertTo-Json -Depth 6)
    }

    try {
        $response = Invoke-WebRequest @params
        return @{ Status = [int]$response.StatusCode; Content = $response.Content }
    }
    catch {
        $webResponse = $_.Exception.Response
        if ($null -eq $webResponse) {
            return @{ Status = 0; Content = $_.Exception.Message }
        }

        $reader = New-Object IO.StreamReader($webResponse.GetResponseStream())
        $text = $reader.ReadToEnd()
        return @{ Status = [int]$webResponse.StatusCode; Content = $text }
    }
}

function Test-ApiAvailable {
    try {
        $null = Invoke-WebRequest "$BaseUrl/api/projects" -UseBasicParsing -TimeoutSec 3
        return $true
    }
    catch {
        return $false
    }
}

function Start-Api {
    Write-Line "API не запущен — поднимаю его на $BaseUrl ..."

    $projectPath = Join-Path $PSScriptRoot "TimeTracking.Api"
    $script:apiProcess = Start-Process -FilePath "dotnet" `
        -ArgumentList @("run", "--project", $projectPath, "--urls", $BaseUrl) `
        -PassThru -WindowStyle Hidden

    for ($attempt = 1; $attempt -le 30; $attempt++) {
        Start-Sleep -Seconds 1
        if (Test-ApiAvailable) {
            Write-Line "API готов (попыток: $attempt)."
            return
        }
    }

    throw "API не поднялся за 30 секунд. Запустите его вручную: dotnet run --project FinalProject\TimeTracking.Api --urls $BaseUrl"
}

try {
    if (-not (Test-ApiAvailable)) {
        Start-Api
    }

    $suffix = (Get-Date).ToString("HHmmss")
    $today = Get-Date
    $dateFull = $today.AddDays(-10).ToString("yyyy-MM-dd")
    $dateInactive = $today.AddDays(-11).ToString("yyyy-MM-dd")

    Write-Line ""
    Write-Line "============================================================"
    Write-Line " ПРОВЕРКА ФИНАЛЬНОГО ЗАДАНИЯ: УЧЁТ РАБОЧЕГО ВРЕМЕНИ"
    Write-Line " $BaseUrl"
    Write-Line "============================================================"

    # ---------------------------------------------------------------- проекты
    Write-Line ""
    Write-Line "1. Проекты"
    $project = Invoke-Api -Method Post -Path "/api/projects" -Body @{
        name     = "Проверка API $suffix"
        code     = "CHK-$suffix"
        isActive = $true
    }
    Assert-Status "Создание проекта" 201 $project
    $projectId = ($project.Content | ConvertFrom-Json).id

    $duplicate = Invoke-Api -Method Post -Path "/api/projects" -Body @{
        name     = "Проверка API $suffix"
        code     = "CHK-$suffix"
        isActive = $true
    }
    Assert-Status "Дубликат кода и названия проекта" 409 $duplicate

    $projectGet = Invoke-Api -Method Get -Path "/api/projects/$projectId"
    Assert-Status "Проект по идентификатору" 200 $projectGet

    # ------------------------------------------------------------------ задачи
    Write-Line ""
    Write-Line "2. Задачи"
    $task = Invoke-Api -Method Post -Path "/api/tasks" -Body @{
        name      = "Основная задача $suffix"
        projectId = $projectId
        isActive  = $true
    }
    Assert-Status "Создание задачи" 201 $task
    $taskId = ($task.Content | ConvertFrom-Json).id
    Assert-Value "Ответ содержит имя проекта (projectName)" "Проверка API $suffix" ($task.Content | ConvertFrom-Json).projectName

    $taskSecond = Invoke-Api -Method Post -Path "/api/tasks" -Body @{
        name      = "Вторая задача $suffix"
        projectId = $projectId
        isActive  = $true
    }
    Assert-Status "Создание второй задачи" 201 $taskSecond
    $taskSecondId = ($taskSecond.Content | ConvertFrom-Json).id

    $tasksOfProject = Invoke-Api -Method Get -Path "/api/tasks?projectId=$projectId"
    Assert-Status "Фильтр задач по проекту" 200 $tasksOfProject

    # --------------------------------------------------------------- проводки
    Write-Line ""
    Write-Line "3. Проводки и правила по часам"
    $entry = Invoke-Api -Method Post -Path "/api/time-entries" -Body @{
        date        = $dateFull
        hours       = 4.5
        description = "Первая проводка $suffix"
        taskId      = $taskId
    }
    Assert-Status "Создание проводки" 201 $entry
    $entryId = ($entry.Content | ConvertFrom-Json).id
    Assert-Value "Ответ содержит имя задачи (taskName)" "Основная задача $suffix" ($entry.Content | ConvertFrom-Json).taskName

    $tooMany = Invoke-Api -Method Post -Path "/api/time-entries" -Body @{
        date        = $dateFull
        hours       = 25
        description = "Больше 24 часов"
        taskId      = $taskId
    }
    Assert-Status "Проводка 25 часов (больше лимита в одной)" 400 $tooMany

    $zero = Invoke-Api -Method Post -Path "/api/time-entries" -Body @{
        date        = $dateFull
        hours       = 0
        description = "Ноль часов"
        taskId      = $taskId
    }
    Assert-Status "Проводка 0 часов" 400 $zero

    $second = Invoke-Api -Method Post -Path "/api/time-entries" -Body @{
        date        = $dateFull
        hours       = 3.5
        description = "Вторая проводка $suffix"
        taskId      = $taskId
    }
    Assert-Status "Вторая проводка в тот же день" 201 $second
    $secondEntryId = ($second.Content | ConvertFrom-Json).id

    $summary = Invoke-Api -Method Get -Path "/api/time-entries/daily-summary?date=$dateFull"
    Assert-Status "Сводка по дню" 200 $summary
    Assert-Value "Сумма часов за день" 8 ([int]($summary.Content | ConvertFrom-Json).totalHours)
    Assert-Value "Стикер за 8 часов — зелёный" "green" ($summary.Content | ConvertFrom-Json).color

    $overLimit = Invoke-Api -Method Post -Path "/api/time-entries" -Body @{
        date        = $dateFull
        hours       = 20
        description = "Превышение суммы за день"
        taskId      = $taskId
    }
    Assert-Status "Превышение 24 часов суммарно за день" 400 $overLimit

    $listToday = Invoke-Api -Method Get -Path "/api/time-entries?date=$dateFull"
    Assert-Status "Список проводок за день" 200 $listToday

    $month = ([datetime]::ParseExact($dateFull, "yyyy-MM-dd", $null)).ToString("yyyy-MM")
    $listMonth = Invoke-Api -Method Get -Path "/api/time-entries?month=$month"
    Assert-Status "Список проводок за месяц" 200 $listMonth

    if (-not $listMonth.Content.Contains("$entryId")) {
        Write-Host "  [WARN] Проводка не попала в выборку за месяц (проверьте фильтр month)." -ForegroundColor Yellow
    }

    # ------------------------------------------------- правило неактивной задачи
    Write-Line ""
    Write-Line "4. Неактивная задача"

    $inactiveEntry = Invoke-Api -Method Post -Path "/api/time-entries" -Body @{
        date        = $dateInactive
        hours       = 2
        description = "Проводка по второй задаче $suffix"
        taskId      = $taskSecondId
    }
    Assert-Status "Проводка по активной задаче" 201 $inactiveEntry
    $inactiveEntryId = ($inactiveEntry.Content | ConvertFrom-Json).id

    $deactivate = Invoke-Api -Method Put -Path "/api/tasks/$taskSecondId" -Body @{
        name      = "Вторая задача $suffix"
        projectId = $projectId
        isActive  = $false
    }
    Assert-Status "Задача переведена в неактивные" 200 $deactivate

    $newOnInactive = Invoke-Api -Method Post -Path "/api/time-entries" -Body @{
        date        = $dateInactive
        hours       = 1
        description = "Нельзя выбрать неактивную задачу"
        taskId      = $taskSecondId
    }
    Assert-Status "Новая проводка на неактивную задачу запрещена" 400 $newOnInactive

    $changeTask = Invoke-Api -Method Put -Path "/api/time-entries/$inactiveEntryId" -Body @{
        date        = $dateInactive
        hours       = 2
        description = "Попытка сменить задачу"
        taskId      = $taskId
    }
    Assert-Status "Смена задачи у проводки с неактивной задачей запрещена" 409 $changeTask

    $changeHours = Invoke-Api -Method Put -Path "/api/time-entries/$inactiveEntryId" -Body @{
        date        = $dateInactive
        hours       = 3
        description = "Менять часы разрешено"
        taskId      = $taskSecondId
    }
    Assert-Status "Часы у такой проводки менять можно" 200 $changeHours

    # ------------------------------------------------------------ удаление
    Write-Line ""
    Write-Line "5. Удаление и конфликты"

    $deleteProject = Invoke-Api -Method Delete -Path "/api/projects/$projectId"
    Assert-Status "Удаление проекта с задачами запрещено" 409 $deleteProject

    $deleteEntry = Invoke-Api -Method Delete -Path "/api/time-entries/$secondEntryId"
    Assert-Status "Удаление проводки" 204 $deleteEntry

    # ------------------------------------------------------------- уборка
    Write-Line ""
    Write-Line "6. Уборка тестовых данных"

    foreach ($id in @($entryId, $inactiveEntryId)) {
        $null = Invoke-Api -Method Delete -Path "/api/time-entries/$id"
    }

    $null = Invoke-Api -Method Delete -Path "/api/tasks/$taskId"
    $null = Invoke-Api -Method Delete -Path "/api/tasks/$taskSecondId"
    $cleanup = Invoke-Api -Method Delete -Path "/api/projects/$projectId"

    if ($cleanup.Status -eq 204) {
        Write-Host "  [OK]   Тестовые данные удалены" -ForegroundColor Green
    }
    else {
        Write-Host ("  [WARN] Не удалось удалить тестовый проект (код {0}) — удалите его вручную." -f $cleanup.Status) -ForegroundColor Yellow
    }

    # --------------------------------------------------------------- итог
    Write-Line ""
    Write-Line "============================================================"
    Write-Line (" ИТОГО: пройдено {0}, не пройдено {1}" -f $script:passed, $script:failed)
    Write-Line "============================================================"

    if ($script:failed -gt 0) {
        exit 2
    }

    exit 0
}
catch {
    Write-Line ""
    Write-Host ("ОШИБКА ПРОВЕРКИ: " + $_.Exception.Message) -ForegroundColor Red
    exit 1
}
finally {
    if ($script:apiProcess -and -not $KeepRunning) {
        Write-Line "Останавливаю API, запущенный скриптом..."
        taskkill /PID $script:apiProcess.Id /T /F 2>&1 | Out-Null
    }
}
