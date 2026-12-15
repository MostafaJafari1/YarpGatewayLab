# Place this script beside the two project directories.
$ErrorActionPreference = 'Stop'
foreach ($app in 'wt.exe', 'dotnet.exe', 'powershell.exe') {
    if (-not (Get-Command $app -ErrorAction SilentlyContinue)) {
        throw "Cannot find $app on PATH."
    }
}
foreach ($project in 'Kasbi.Gateway', 'Kasbi.Trip.API') {
    if (-not (Test-Path -LiteralPath (Join-Path $PSScriptRoot $project) -PathType Container)) {
        throw "Missing $project. Place Start-Kasbi.ps1 in the solution root."
    }
}

# Open a new 2x2 window. Keep each shell open after Ctrl+C or startup errors.
$wtArgs = @('-w', 'new')
foreach ($port in 7000..7003) {
    if ($port -eq 7000) {
        $project = 'Kasbi.Gateway'
        $wtArgs += 'new-tab'
    } else {
        $project = 'Kasbi.Trip.API'
        if ($port -eq 7001) {
            $wtArgs += @(';', 'split-pane', '-V')
        } else {
            if ($port -eq 7003) {
                $wtArgs += @(';', 'move-focus', 'left')
            }
            $wtArgs += @(';', 'split-pane', '-H')
        }
    }
    $wtArgs += @('-d', $PSScriptRoot, '--title', "$project $port", '--suppressApplicationTitle')
    $wtArgs += @('powershell.exe', '-NoLogo', '-NoProfile', '-NoExit', '-Command',
        "dotnet run --project .\$project --no-build --no-launch-profile --urls http://localhost:$port")
}
& wt.exe @wtArgs
