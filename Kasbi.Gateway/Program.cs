using Kasbi.Gateway;
using Yarp.ReverseProxy.Health;

var builder = WebApplication.CreateBuilder(args);

// بررسی بارگذاری تنظیمات یارپ
var proxyConfig = builder.Configuration.GetSection("ReverseProxy");

Console.WriteLine($"ReverseProxy Exists: {proxyConfig.Exists()}");

// نمایش مسیرهای تعریف‌شده
foreach (var route in proxyConfig.GetSection("Routes").GetChildren())
{
    Console.WriteLine($"Route: {route.Key}");
    Console.WriteLine($"Path: {route["Match:Path"]}");
    Console.WriteLine($"Cluster: {route["ClusterId"]}");
}

// ثبت سرویس‌های یارپ
builder.Services
    .AddReverseProxy()
    .LoadFromConfig(proxyConfig);

// ثبت سیاست بررسی خطاهای ارتباطی و پاسخ‌های ناموفق سرویس
builder.Services.AddSingleton<IPassiveHealthCheckPolicy, TripFailureRatePolicy>();

// تنظیم بازه و حداقل نمونه برای هر مقصد در آزمایش محلی
builder.Services.Configure<TransportFailureRateHealthPolicyOptions>(options =>
{
    options.DetectionWindowSize = TimeSpan.FromSeconds(30);
    options.MinimalTotalCountThreshold = 3;
    options.DefaultFailureRateLimit = 0.30;
});

var app = builder.Build();

// بررسی سلامت خود گیت‌وی
app.MapGet("/", () => "Kasbi Gateway is running");

// فعال‌سازی پروکسی
app.MapReverseProxy();

app.Run();
