# Lesson 2.3.4 — HTTP status policy

Run from the solution root with no previous instances or other test traffic. This branch enables both health checks. The simulated failures are off by default.

```powershell
dotnet build
$env:Lab__EnableFaults = 'true'
.\Start-Kasbi.ps1
# Wait for the four services to start.
.\Test-Lesson-2.3.4.ps1 -Status 500
```

The test checks exclusion and reactivation on port 7002. Repeat with 502, 503 or 504 after restarting the gateway for a fresh history. Stop the lab and run `Remove-Item Env:Lab__EnableFaults` to clear the setting before your next launch.

---

# Lesson 2.3.2 — Passive health checks

The [previous lesson](https://github.com/MostafaJafari1/YarpGatewayLab/tree/c35d304b225fceaa1b51c78357e3f8e79b251d75) isolates YARP's `TransportFailureRate` policy. Active probes are disabled for the experiment. The Trip API still exposes `/health`.

## Run the experiment

From the repository root in PowerShell, stop older instances first, then run:

```powershell
dotnet build
.\Start-Kasbi.ps1
.\load-balancing-live-monitoring.ps1
```

1. Wait until ports 7001, 7002 and 7003 have each appeared twice.
2. Stop only the 7002 process with Ctrl+C. Keep the monitor running. Some requests can fail with 502 before the gateway excludes the destination. It does not retry failed requests.
3. Once requests consistently alternate between 7001 and 7003, restart 7002 in its original pane:

   ```powershell
   dotnet run --project .\Kasbi.Trip.API --no-build --no-launch-profile --urls http://localhost:7002
   ```

4. Verify that 7002 returns to rotation after the 30-second exclusion period, measured from exclusion. Stop the monitor with Ctrl+C.

## What to look for

The gateway tracks transport failures separately for each destination over a sliding 30-second window. Evaluation starts at three requests per destination. A failure rate above 30% triggers exclusion. Earlier successes affect how many failures it takes.

The monitor uses `/metrics/requests` so the two-second delay on the trip endpoint does not affect the test. An HTTP 500 received normally from the application is not a transport failure. Reactivation makes the destination eligible again without probing it first.

These settings are for a local lab. See [YARP destination health checks](https://learn.microsoft.com/aspnet/core/fundamentals/servers/yarp/dests-health-checks).
