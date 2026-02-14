using System.Threading.RateLimiting;
using ReelRoom.Components;
using ReelRoom.Hubs;
using ReelRoom.Rooming;
using ReelRoom.Rooming.Mapping;

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.ConfigureKestrel(options =>
{
    options.Limits.MaxRequestBodySize = 64 * 1024;
});

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddSingleton<IRoomStore, InMemoryRoomStore>();
builder.Services.AddHostedService<RoomCleanupService>();
builder.Services.AddSignalR(options =>
{
    options.MaximumReceiveMessageSize = 16 * 1024;
    options.MaximumParallelInvocationsPerClient = 3;
    options.EnableDetailedErrors = false;
});
builder.Services.AddRateLimiter(options =>
{
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
    {
        var ip = context.Connection.RemoteIpAddress?.ToString() ?? "anonymous";
        return RateLimitPartition.GetFixedWindowLimiter(
            ip,
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 60,
                Window = TimeSpan.FromMinutes(1),
                QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                QueueLimit = 0,
            });
    });
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
}
else
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();
app.UseRateLimiter();
app.Use(async (context, next) =>
{
    context.Response.Headers["X-Content-Type-Options"] = "nosniff";
    context.Response.Headers["X-Frame-Options"] = "DENY";
    context.Response.Headers["Referrer-Policy"] = "no-referrer";
    context.Response.Headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=(), payment=()";
    context.Response.Headers["Cross-Origin-Opener-Policy"] = "same-origin";
    context.Response.Headers["Cross-Origin-Resource-Policy"] = "same-origin";
    var isDevelopment = app.Environment.IsDevelopment();

    var contentSecurityPolicy = isDevelopment
        ? string.Join(
            " ",
            "default-src 'self';",
            "base-uri 'self';",
            "object-src 'none';",
            "frame-ancestors 'none';",
            "form-action 'self';",
            "img-src 'self' data: https://i.ytimg.com;",
            "style-src 'self';",
            "font-src 'self';",
            "connect-src 'self' ws: wss: http://localhost:* https://localhost:* http://127.0.0.1:* https://127.0.0.1:* https://www.youtube.com https://www.youtube-nocookie.com;",
            "script-src 'self' 'unsafe-inline' http://localhost:* https://localhost:* https://www.youtube.com;",
            "frame-src https://www.youtube.com https://www.youtube-nocookie.com;"
        )
        : string.Join(
            " ",
            "default-src 'self';",
            "base-uri 'self';",
            "object-src 'none';",
            "frame-ancestors 'none';",
            "form-action 'self';",
            "img-src 'self' data: https://i.ytimg.com;",
            "style-src 'self';",
            "font-src 'self';",
            "connect-src 'self' https://www.youtube.com https://www.youtube-nocookie.com;",
            "script-src 'self' https://www.youtube.com;",
            "frame-src https://www.youtube.com https://www.youtube-nocookie.com;"
        );

    context.Response.Headers["Content-Security-Policy"] = contentSecurityPolicy;

    await next(context);
});

app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode()
    .AddAdditionalAssemblies(typeof(ReelRoom.Client._Imports).Assembly);

app.MapRoomApi();
app.MapHub<RoomHub>("/hubs/room");

app.Run();
