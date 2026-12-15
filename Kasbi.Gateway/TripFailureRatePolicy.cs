using System.Runtime.CompilerServices;
using Microsoft.Extensions.Options;
using Yarp.ReverseProxy.Forwarder;
using Yarp.ReverseProxy.Health;
using Yarp.ReverseProxy.Model;

namespace Kasbi.Gateway;

// درس ۲.۳.۴ ـ ترکیب خطاهای انتقال و پاسخ‌های ناموفق در یک پنجره زمانی
public sealed class TripFailureRatePolicy(
    IDestinationHealthUpdater updater,
    IOptions<TransportFailureRateHealthPolicyOptions> options,
    TimeProvider clock) : IPassiveHealthCheckPolicy
{
    public string Name => "TripFailureRate";

    // تاریخچه هر مقصد مستقل است و با حذف مقصد قابل آزادسازی است.
    private readonly ConditionalWeakTable<DestinationState, History> _histories = new();

    public void RequestProxied(HttpContext context, ClusterState cluster, DestinationState destination)
    {
        if (context.RequestAborted.IsCancellationRequested)
            return;

        // پاسخ واقعی سرویس و خطای انتقال یک درخواست را دوبار نمی‌شماریم.
        var error = context.Features.Get<IForwarderErrorFeature>();
        bool failed = error is null
            ? context.Response.StatusCode is 500 or 502 or 503 or 504
            : error.Error is ForwarderError.Request or ForwarderError.RequestTimedOut
                or ForwarderError.RequestBodyDestination or ForwarderError.ResponseBodyDestination
                or ForwarderError.UpgradeRequestDestination or ForwarderError.UpgradeResponseDestination;

        var settings = options.Value;
        var period = cluster.Model.Config.HealthCheck?.Passive?.ReactivationPeriod
            ?? settings.DetectionWindowSize;
        var history = _histories.GetValue(destination, _ => new History());

        lock (history)
        {
            // پاسخ‌های دیررس نباید دوره خروج از چرخه را کوتاه کنند.
            if (destination.Health.Passive == DestinationHealth.Unhealthy)
                return;

            long now = clock.GetTimestamp();
            var samples = history.Samples;
            while (samples.TryPeek(out var oldest)
                && clock.GetElapsedTime(oldest.Time, now) >= settings.DetectionWindowSize)
            {
                if (samples.Dequeue().Failed)
                    history.Failures--;
            }

            samples.Enqueue((now, failed));
            if (failed)
                history.Failures++;

            if (samples.Count < settings.MinimalTotalCountThreshold)
                return;

            bool unhealthy = (double)history.Failures / samples.Count >= settings.DefaultFailureRateLimit;
            if (unhealthy)
            {
                samples.Clear();
                history.Failures = 0;
            }

            updater.SetPassive(cluster, destination,
                unhealthy ? DestinationHealth.Unhealthy : DestinationHealth.Healthy, period);
        }
    }

    private sealed class History
    {
        public Queue<(long Time, bool Failed)> Samples { get; } = new();
        public int Failures { get; set; }
    }
}
