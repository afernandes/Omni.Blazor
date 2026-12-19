[CmdletBinding()]
param(
    [string] $Results = "artifacts/critical-matrix",
    [ValidateSet("server", "wasm")]
    [string[]] $Hosts = @("server", "wasm"),
    [switch] $SkipBuild
)

$ErrorActionPreference = "Stop"
$previous = $env:OMNI_BROWSER_ENGINE
$previousHost = $env:OMNI_BROWSER_HOST
if ($env:OMNI_BROWSER_STATIC_ROOT) { throw "Clear OMNI_BROWSER_STATIC_ROOT to measure the selected hosts" }
$projects = @{ server = "src/Forneria.Demo/Forneria.Demo"; wasm = "src/Forneria.Demo/Forneria.Demo.Wasm" }
$groups = [ordered]@{
    Geometry = "GridWindowBrowserTests", "ThemeTokenBrowserTests", "OptionPanelBrowserTests"
    Behavior = "GridViewportDeliveryTests", "DataGridFormBrowserTests", "ChoiceKeyboardBrowserTests",
               "CalendarInteractionBrowserTests", "OverlayInteractionBrowserTests", "ParallaxLifetimeTests"
    Accessibility = "OverlayAccessibilityBrowserTests", "PopupAccessibilityBrowserTests"
}
Push-Location "$PSScriptRoot/.."
try {
    if (-not $SkipBuild) {
        foreach ($project in @($projects[$Hosts]) + "test/Omni.Blazor.BrowserTests") {
            dotnet build $project -c Release
            if ($LASTEXITCODE) { throw "Build failed for $project" }
        }
    }
    $directory = (New-Item -ItemType Directory -Force -Path $Results).FullName
    $classes = $groups.Values | ForEach-Object { $_ }
    $filter = ($classes | ForEach-Object { "FullyQualifiedName~.$_." }) -join "|"
    $failed = @()
    foreach ($mode in $Hosts) {
        $env:OMNI_BROWSER_HOST = $mode
        Write-Host "Host $mode"
        foreach ($engine in "chromium", "firefox", "webkit") {
            $env:OMNI_BROWSER_ENGINE = $engine
            $name = "$mode-$engine-$([guid]::NewGuid()).trx"
            dotnet test test/Omni.Blazor.BrowserTests -c Release --no-build --filter $filter `
                --logger "trx;LogFileName=$name" --results-directory $directory
            if ($LASTEXITCODE) { $failed += "$mode $engine" }
            $report = Join-Path $directory $name
            if (-not (Test-Path -LiteralPath $report)) {
                $failed += "$mode $engine missing report"
                continue
            }
            [xml] $trx = Get-Content -Raw -LiteralPath $report
            $passed = $trx.TestRun.Results.UnitTestResult | Where-Object outcome -eq Passed
            foreach ($group in $groups.Keys) {
                foreach ($class in $groups[$group]) {
                    if (-not ($passed | Where-Object { $_.testName -like "*.$class.*" })) {
                        $failed += "$mode $engine $group $class missing passing test"
                    }
                }
            }
        }
    }
    if ($failed.Count) { throw ($failed -join ", ") }
}
finally {
    $env:OMNI_BROWSER_HOST = $previousHost
    $env:OMNI_BROWSER_ENGINE = $previous
    Pop-Location
}
