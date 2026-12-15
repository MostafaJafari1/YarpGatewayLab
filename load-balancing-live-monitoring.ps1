$url = "http://localhost:7000/metrics/requests"

$counter = 0

while ($true)
{
    $counter++

    $time = Get-Date -Format "HH:mm:ss"

    try
    {
        $response = Invoke-RestMethod `
            -Uri $url `
            -Method Get `
            -TimeoutSec 5

        $port = $response.instancePort

        $color = switch ($port)
        {
            7001 { "Green" }
            7002 { "Cyan" }
            7003 { "Yellow" }
            default { "White" }
        }

        Write-Host `
            "[$time] Request: $counter | Port: $port | SUCCESS" `
            -ForegroundColor $color
    }
    catch
    {
        Write-Host `
            "[$time] Request: $counter | FAILED | $($_.Exception.Message)" `
            -ForegroundColor Red
    }

    Start-Sleep -Milliseconds 500
}