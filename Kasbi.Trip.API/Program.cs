var builder = WebApplication.CreateBuilder(args);

// ثبت سرویس بررسی سلامت
builder.Services.AddHealthChecks();

var app = builder.Build();

// نگهداری تعداد درخواست‌های فعال
int activeRequests = 0;

// نگهداری مجموع درخواست‌های دریافت‌شده
long totalRequests = 0;

// تعریف اندپوینت بررسی سلامت
app.MapHealthChecks("/health");

// شبیه‌سازی خطا فقط با فعال‌سازی صریح در محیط آزمایش
if (builder.Configuration.GetValue<bool>("Lab:EnableFaults"))
{
    app.MapGet("/lab/2.3.4/{status:int}", (HttpContext context, int status) =>
    {
        int port = context.Connection.LocalPort;
        int code = port == 7002 && status is 500 or 502 or 503 or 504 or 404
            ? status : 200;

        return Results.Json(new { instancePort = port }, statusCode: code);
    });
}

// دریافت اطلاعات سفر
app.MapGet("/api/trips/{id:int}", async (
    int id,
    HttpContext context) =>
{
    // دریافت پورت اینستنس فعلی
    int port = context.Connection.LocalPort;

    // شبیه‌سازی سرعت متفاوت سرورها
    int delay = port switch
    {
        7001 => 100,
        7002 => 2000,
        7003 => 100,
        _ => 100
    };

    // افزایش شمارنده‌ها به‌صورت Thread-Safe
    int currentActiveRequests =
        Interlocked.Increment(ref activeRequests);

    long currentTotalRequests =
        Interlocked.Increment(ref totalRequests);

    try
    {
        // نمایش وضعیت فعلی سرور
        Console.WriteLine(
            $"Port: {port} | " +
            $"Active: {currentActiveRequests} | " +
            $"Total: {currentTotalRequests} | " +
            $"Delay: {delay}ms");

        // شبیه‌سازی زمان پردازش
        await Task.Delay(delay, context.RequestAborted);

        // بازگرداندن اطلاعات سفر
        return Results.Ok(new
        {
            TripId = id,
            PassengerName = "Ali",
            Origin = "Vanak Square",
            Destination = "Azadi Square",
            Price = 150000,
            Status = "Requested",

            ServiceName = "Kasbi.Trip.API",
            InstancePort = port,
            ProcessId = Environment.ProcessId,

            DelayMs = delay,
            ActiveRequestsAtStart = currentActiveRequests,
            TotalRequests = currentTotalRequests,

            Timestamp = DateTime.UtcNow
        });
    }
    finally
    {
        // کاهش تعداد درخواست‌های فعال
        Interlocked.Decrement(ref activeRequests);
    }
});

// مشاهده آمار مستقل هر اینستنس
app.MapGet("/metrics/requests", (HttpContext context) =>
{
    return Results.Ok(new
    {
        InstancePort = context.Connection.LocalPort,
        ProcessId = Environment.ProcessId,
        ActiveRequests = Volatile.Read(ref activeRequests),
        TotalRequests = Interlocked.Read(ref totalRequests)
    });
});

app.Run();
