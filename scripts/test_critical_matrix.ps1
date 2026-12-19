[CmdletBinding()]
param(
    [string] $Results = "artifacts/critical-matrix",
    [switch] $SkipBuild
)

$ErrorActionPreference = "Stop"
$previous = $env:OMNI_BROWSER_ENGINE
$groups = [ordered]@{
    Geometry = "GridWindowBrowserTests", "ThemeTokenBrowserTests", "OptionPanelBrowserTests"
    Behavior = "GridViewportDeliveryTests", "DataGridFormBrowserTests", "ChoiceKeyboardBrowserTests",
               "CalendarInteractionBrowserTests", "OverlayInteractionBrowserTests", "ParallaxLifetimeTests"
    Accessibility = "OverlayAccessibilityBrowserTests", "PopupAccessibilityBrowserTests"
}
Push-Location "$PSScriptRoot/.."
try {
    if (-not $SkipBuild) {
        foreach ($project in "src/Forneria.Demo/Forneria.Demo", "test/Omni.Blazor.BrowserTests") {
            dotnet build $project -c Release
            if ($LASTEXITCODE) { throw "Build failed for $project" }
        }
    }
    $directory = (New-Item -ItemType Directory -Force -Path $Results).FullName
    $classes = $groups.Values | ForEach-Object { $_ }
    $filter = ($classes | ForEach-Object { "FullyQualifiedName~.$_." }) -join "|"
    $failed = @()
    foreach ($engine in "chromium", "firefox", "webkit") {
        $env:OMNI_BROWSER_ENGINE = $engine
        $name = "$engine-$([guid]::NewGuid()).trx"
        dotnet test test/Omni.Blazor.BrowserTests -c Release --no-build --filter $filter `
            --logger "trx;LogFileName=$name" --results-directory $directory
        if ($LASTEXITCODE) { $failed += $engine }
        $report = Join-Path $directory $name
        if (-not (Test-Path -LiteralPath $report)) {
            $failed += "$engine missing report"
            continue
        }
        [xml] $trx = Get-Content -Raw -LiteralPath $report
        $passed = $trx.TestRun.Results.UnitTestResult | Where-Object outcome -eq Passed
        foreach ($group in $groups.Keys) {
            foreach ($class in $groups[$group]) {
                if (-not ($passed | Where-Object { $_.testName -like "*.$class.*" })) {
                    $failed += "$engine $group $class missing passing test"
                }
            }
        }
    }
    if ($failed.Count) { throw ($failed -join ", ") }
}
finally {
    $env:OMNI_BROWSER_ENGINE = $previous
    Pop-Location
}
