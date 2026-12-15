var builder = WebApplication.CreateBuilder(args);

var app = builder.Build();

// دریافت اطلاعات سفر به همراه مشخصات اینستنس پردازش‌کننده
app.MapGet("/api/trips/{id:int}", (int id, HttpContext context) =>
{
    return Results.Ok(new
    {
        TripId = id,
        PassengerName = "Ali",
        Origin = "Vanak Square",
        Destination = "Azadi Square",
        Price = 150000,
        Status = "Requested",

        // نام سرویس
        ServiceName = "Kasbi.Trip.API",

        // پورت اینستنس فعلی
        InstancePort = context.Connection.LocalPort,

        // شناسه پردازش سیستم‌عامل
        ProcessId = Environment.ProcessId,

        // نام ماشین میزبان
        MachineName = Environment.MachineName,

        // زمان پردازش درخواست
        Timestamp = DateTime.UtcNow
    });
});

app.Run();


