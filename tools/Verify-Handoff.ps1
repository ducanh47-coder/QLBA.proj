param(
    [Parameter(Mandatory = $true)][string]$OutputDirectory,
    [int]$Port = 5186
)
$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path $PSScriptRoot -Parent
$outputRoot = [IO.Path]::GetFullPath($OutputDirectory)
New-Item -ItemType Directory -Path $outputRoot -Force | Out-Null
$database = 'QLBA_HandoffAudit_' + (Get-Date -Format 'yyyyMMdd_HHmmss')
$oldConnection = $env:ConnectionStrings__DefaultConnection
$oldPassword = $env:QLBA_INITIAL_PASSWORD
$oldEnvironment = $env:ASPNETCORE_ENVIRONMENT
$server = $null
try {
    $env:ConnectionStrings__DefaultConnection = "Server=.\SQLEXPRESS;Database=$database;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true"
    $env:QLBA_INITIAL_PASSWORD = 'Audit!a9' + [Guid]::NewGuid().ToString('N')
    $env:ASPNETCORE_ENVIRONMENT = 'Development'
    $seedDll = Join-Path $repoRoot 'tools/QLBA.OperationalSeed/bin/Release/net10.0/QLBA.OperationalSeed.dll'
    Push-Location $repoRoot
    try {
        & dotnet $seedDll *> (Join-Path $outputRoot 'seed-first.log')
        if ($LASTEXITCODE -ne 0) { throw 'First seed failed; see seed-first.log.' }
        & dotnet $seedDll *> (Join-Path $outputRoot 'seed-second.log')
        if ($LASTEXITCODE -ne 0) { throw 'Repeated seed failed; see seed-second.log.' }
    } finally { Pop-Location }

    $baseUrl = "http://127.0.0.1:$Port"
    $webRoot = Join-Path $repoRoot 'QLBA.web'
    $webDll = Join-Path $webRoot 'bin/Release/net10.0/QLBA.web.dll'
    $server = Start-Process -FilePath (Get-Command dotnet).Source -WindowStyle Hidden -PassThru `
        -ArgumentList @(('"' + $webDll + '"'), '--urls', $baseUrl, '--contentRoot', ('"' + $webRoot + '"')) `
        -WorkingDirectory $webRoot -RedirectStandardOutput (Join-Path $outputRoot 'http-server.log') `
        -RedirectStandardError (Join-Path $outputRoot 'http-server-error.log')
    $ready = $false
    for ($attempt = 0; $attempt -lt 40; $attempt++) {
        try {
            $null = Invoke-WebRequest "$baseUrl/Account/Login" -UseBasicParsing -TimeoutSec 2
            $ready = $true
            break
        } catch {
            if ($server.HasExited) { throw 'HTTP server exited; inspect http-server-error.log.' }
            Start-Sleep -Milliseconds 500
        }
    }
    if (!$ready) { throw 'HTTP server did not become ready.' }

    $checks = [Collections.Generic.List[object]]::new()
    function Check-Route([string]$Route, $Session, [string]$Role, [string]$ExpectedPath = '') {
        $response = Invoke-WebRequest ($baseUrl + $Route) -UseBasicParsing -WebSession $Session -TimeoutSec 20
        $actualPath = $response.BaseResponse.ResponseUri.AbsolutePath
        if ($response.StatusCode -ne 200) { throw "Failed HTTP check: $Role $Route" }
        if ($ExpectedPath -and $actualPath -ne $ExpectedPath) { throw "Unexpected redirect: $Role $Route -> $actualPath" }
        $checks.Add([pscustomobject]@{ Role = $Role; Route = $Route; Status = $response.StatusCode; FinalPath = $actualPath })
        return $response
    }
    $anonymous = New-Object Microsoft.PowerShell.Commands.WebRequestSession
    $null = Check-Route '/' $anonymous 'Anonymous' '/Account/Login'
    foreach ($account in @('bep', 'admin', 'trucban.tb1')) {
        $login = Invoke-WebRequest "$baseUrl/Account/Login" -UseBasicParsing -SessionVariable session
        $tokenMatch = [regex]::Match($login.Content, 'name="__RequestVerificationToken"[^>]*value="([^"]+)"')
        if (!$tokenMatch.Success) { throw 'Login anti-forgery token missing.' }
        $token = [Net.WebUtility]::HtmlDecode($tokenMatch.Groups[1].Value)
        $signedIn = Invoke-WebRequest "$baseUrl/Account/Login" -Method Post -UseBasicParsing -WebSession $session -Body @{
            UserName = "$account@qlba.local"; Password = $env:QLBA_INITIAL_PASSWORD
            __RequestVerificationToken = $token
        }
        if ($signedIn.BaseResponse.ResponseUri.AbsolutePath -eq '/Account/Login') { throw "Login failed: $account" }
        if ($account -eq 'bep') {
            foreach ($route in @('/', '/Inventory', '/StockImport', '/StockIssue', '/StockCount', '/CouncilPrice',
                '/Ingredient', '/Supplier', '/ExpenseSettings', '/Dish', '/DishType', '/WeeklyMenu?year=2026&month=11',
                '/PurchasePlan', '/MealAttendance?year=2026&month=11', '/Payment?year=2026&month=11',
                '/Reports/Personnel', '/Reports/Finance?year=2026&month=11')) {
                $null = Check-Route $route $session $account ($route.Split('?')[0])
            }
            foreach ($kind in @('StockImport', 'StockIssue')) {
                $list = Check-Route "/$kind" $session $account "/$kind"
                $link = [regex]::Match($list.Content, ('href="(/' + $kind + '/Details/\d+)"'))
                if (!$link.Success) { throw "Missing seeded $kind document." }
                $printRoute = $link.Groups[1].Value.Replace('/Details/', '/Print/')
                $null = Check-Route $printRoute $session $account $printRoute
            }
        } elseif ($account -eq 'admin') {
            $null = Check-Route '/System' $session $account '/System'
        } else {
            $null = Check-Route '/MealAttendance?year=2026&month=11' $session $account '/MealAttendance'
            $null = Check-Route '/System' $session $account '/Account/AccessDenied'
        }
    }
    $checks | ConvertTo-Json -Depth 4 | Set-Content (Join-Path $outputRoot 'http-checks.json') -Encoding UTF8
    $database | Set-Content (Join-Path $outputRoot 'audit-database.txt') -Encoding UTF8
    Write-Output "Repeated seed and $($checks.Count) HTTP checks passed. Isolated database: $database"
} finally {
    if ($server -and !$server.HasExited) { Stop-Process -Id $server.Id }
    $env:ConnectionStrings__DefaultConnection = $oldConnection
    $env:QLBA_INITIAL_PASSWORD = $oldPassword
    $env:ASPNETCORE_ENVIRONMENT = $oldEnvironment
}
