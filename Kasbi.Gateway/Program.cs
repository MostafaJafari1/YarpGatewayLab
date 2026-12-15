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

var app = builder.Build();

// بررسی سلامت خود گیت‌وی
app.MapGet("/", () => "Kasbi Gateway is running");

// فعال‌سازی پروکسی
app.MapReverseProxy();

app.Run();