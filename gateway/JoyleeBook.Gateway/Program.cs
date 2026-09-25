using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddCors(options => options.AddDefaultPolicy(policy => policy
    .WithOrigins(builder.Configuration["Frontend:Origin"] ?? "http://localhost:5080")
    .AllowAnyHeader().AllowAnyMethod()));
builder.Services.AddReverseProxy().LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"));
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(httpContext =>
        (httpContext.Request.Path.Equals("/api/auth/sign-up", StringComparison.OrdinalIgnoreCase)
         || httpContext.Request.Path.Equals("/api/auth/sign-up/", StringComparison.OrdinalIgnoreCase))
            ? RateLimitPartition.GetFixedWindowLimiter(
                "sign-up-global",
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 30,
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0,
                    AutoReplenishment = true
                })
            : RateLimitPartition.GetNoLimiter("unlimited"));
});
var app = builder.Build();
app.UseCors();
app.UseRateLimiter();
app.MapGet("/health/live", () => Results.Ok(new { status = "Healthy" }));
app.MapReverseProxy();
app.Run();

