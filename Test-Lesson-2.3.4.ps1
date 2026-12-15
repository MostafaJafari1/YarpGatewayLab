# Start a fresh lab with $env:Lab__EnableFaults = 'true' before .\Start-Kasbi.ps1
# Run this script without other traffic. Use one status per run.
param([ValidateSet(500, 502, 503, 504)][int]$Status = 500)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Net.Http
$client = [System.Net.Http.HttpClient]::new()
$client.Timeout = [TimeSpan]::FromSeconds(5)

function Get-LabResponses([int]$Code) {
    foreach ($index in 1..9) {
        $response = $client.GetAsync("http://localhost:7000/lab/2.3.4/$Code").GetAwaiter().GetResult()
        try {
            $body = $response.Content.ReadAsStringAsync().GetAwaiter().GetResult() | ConvertFrom-Json
            $port = [int]$body.instancePort
            $expected = if ($port -eq 7002) { $Code } else { 200 }
            if ($port -notin 7001,7002,7003 -or [int]$response.StatusCode -ne $expected) {
                throw "Unexpected response. Check Lab__EnableFaults and restart all processes."
            }
            $port
        }
        finally { $response.Dispose() }
    }
}

try {
    $initial = @(Get-LabResponses $Status)
    if (7002 -notin $initial) { throw 'Start with all three destinations available.' }
    Start-Sleep -Seconds 1
    $excluded = @(Get-LabResponses 200)
    if (7002 -in $excluded -or 7001 -notin $excluded -or 7003 -notin $excluded) {
        throw "Unexpected routing during exclusion: $excluded"
    }
    Write-Host "PASS: HTTP $Status excluded port 7002. Waiting for reactivation..."
    Start-Sleep -Seconds 31
    $recovered = @(Get-LabResponses 200)
    if (7002 -notin $recovered) { throw "Port 7002 did not recover: $recovered" }
    Write-Host "PASS: Port 7002 returned to rotation."
}
finally { $client.Dispose() }
