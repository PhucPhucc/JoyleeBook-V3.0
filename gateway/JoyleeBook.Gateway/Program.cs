using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Yarp.ReverseProxy.Transforms;

using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);
const string seriesAuthoringPolicy = "series-authoring";
const string adminPolicy = "admin";

// Load appsettings.Local.json khi chạy local (ưu tiên nếu có)
builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: true);
builder.Configuration.AddEnvironmentVariables();

builder.Services.AddCors(options => options.AddDefaultPolicy(policy => policy
    .WithOrigins(builder.Configuration["Frontend:Origin"] ?? "http://localhost:5080")
    .AllowAnyHeader().AllowAnyMethod()));
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    // Frontend gọi Gateway từ máy chủ Blazor nên giới hạn theo endpoint thay vì theo IP.
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(httpContext =>
        IsPath(httpContext.Request.Path, "/api/auth/sign-up")
            ? CreateFixedWindow("sign-up-global", permitLimit: 30)
            // Google sign-in cũng tự tạo tài khoản mới nên cần giới hạn riêng.
            : IsPath(httpContext.Request.Path, "/api/auth/google")
                ? CreateFixedWindow("google-sign-in-global", permitLimit: 60)
                // Ghi nhận tương tác là route public. Mọi request đến từ máy chủ Blazor nên không chia theo IP được:
                // người đăng nhập có partition riêng theo user, khách dùng chung một partition, để một client bất thường
                // không làm người đọc khác bị 429.
                : IsPath(httpContext.Request.Path, "/api/analytics/events")
                    ? GetUserId(httpContext.User) is { } userId
                        ? CreateFixedWindow("analytics-events-user:" + userId, permitLimit: 120)
                        : CreateFixedWindow("analytics-events-guest", permitLimit: 1200)
                    : RateLimitPartition.GetNoLimiter("unlimited"));

    // Chỉ có giá trị khi UseRateLimiter chạy sau UseAuthentication.
    static string? GetUserId(ClaimsPrincipal user) =>
        user.Identity?.IsAuthenticated == true
            ? user.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? user.FindFirst(JwtRegisteredClaimNames.Sub)?.Value
            : null;

    static bool IsPath(PathString path, string route) =>
        path.Equals(route, StringComparison.OrdinalIgnoreCase)
        || path.Equals(route + "/", StringComparison.OrdinalIgnoreCase);

    static RateLimitPartition<string> CreateFixedWindow(string key, int permitLimit) =>
        RateLimitPartition.GetFixedWindowLimiter(key, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = permitLimit,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0,
            AutoReplenishment = true
        });
});

// Cấu hình JWT Bearer Authentication cho Gateway
var jwtKey = builder.Configuration["Jwt:Key"];
if (string.IsNullOrWhiteSpace(jwtKey) || Encoding.UTF8.GetByteCount(jwtKey) < 32)
{
    if (builder.Environment.IsDevelopment())
    {
        throw new InvalidOperationException(
            "Configure Jwt:Key with at least 32 UTF-8 bytes using an environment variable or appsettings.Local.json in Development.");
    }

    throw new InvalidOperationException("Jwt:Key is not configured or contains less than 32 UTF-8 bytes.");
}

var gatewayTrustKey = builder.Configuration["GatewayTrust:Key"];
if (string.IsNullOrWhiteSpace(gatewayTrustKey) || Encoding.UTF8.GetByteCount(gatewayTrustKey) < 32)
{
    throw new InvalidOperationException(
        "Configure GatewayTrust:Key with at least 32 UTF-8 bytes using local configuration or an environment variable.");
}

var jwtIssuer = builder.Configuration["Jwt:Issuer"] ?? "JoyleeBook.Authentication";
var jwtAudience = builder.Configuration["Jwt:Audience"] ?? "JoyleeBook.Api";
var authenticationBaseUrl = builder.Configuration["Authentication:BaseUrl"] ?? "http://localhost:5101/";

builder.Services.AddHttpClient("authentication-revocation", client =>
{
    client.BaseAddress = new Uri(authenticationBaseUrl);
    client.Timeout = TimeSpan.FromSeconds(3);
});

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtIssuer,
            ValidateAudience = true,
            ValidAudience = jwtAudience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(1)
        };
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var accessToken = context.Request.Query["access_token"];
                var path = context.HttpContext.Request.Path;
                if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/hubs"))
                {
                    context.Token = accessToken;
                }
                return Task.CompletedTask;
            },
            OnTokenValidated = async context =>
            {
                var jwtId = context.Principal?.FindFirst(JwtRegisteredClaimNames.Jti)?.Value;
                var userId = context.Principal?.FindFirst(ClaimTypes.NameIdentifier)?.Value
                    ?? context.Principal?.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
                var role = context.Principal?.FindFirst(ClaimTypes.Role)?.Value
                    ?? context.Principal?.FindFirst("role")?.Value;
                if (string.IsNullOrWhiteSpace(jwtId)
                    || !Guid.TryParse(userId, out _)
                    || string.IsNullOrWhiteSpace(role))
                {
                    context.Fail("The access token does not contain the required claims.");
                    return;
                }

                try
                {
                    var clients = context.HttpContext.RequestServices.GetRequiredService<IHttpClientFactory>();
                    var client = clients.CreateClient("authentication-revocation");
                    using var response = await client.GetAsync(
                        $"internal/auth/tokens/{Uri.EscapeDataString(jwtId)}" +
                        $"?userId={Uri.EscapeDataString(userId)}&role={Uri.EscapeDataString(role)}",
                        context.HttpContext.RequestAborted);

                    if (!response.IsSuccessStatusCode)
                    {
                        context.Fail("The access token is revoked or could not be validated.");
                    }
                }
                catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
                {
                    context.Fail("The access token revocation status could not be validated.");
                }
            }
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("moderation", policy => policy.RequireAuthenticatedUser().RequireRole("Admin", "Censor"));
    options.AddPolicy("authenticated", policy => policy.RequireAuthenticatedUser());
    options.AddPolicy(adminPolicy, policy => policy
        .RequireAuthenticatedUser()
        .RequireRole("Admin"));
    options.AddPolicy(seriesAuthoringPolicy, policy => policy
        .RequireAuthenticatedUser()
        .RequireRole("Admin", "Author"));
});

builder.Services.AddReverseProxy()
    .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"))
    .AddTransforms(builderContext =>
    {
        // Cluster bật "ForwardGatewayTrust": "true" trong Metadata nhận X-Gateway-Key để service xác minh request đến từ Gateway.
        var forwardsGatewayTrust = builderContext.Cluster?.Metadata?.TryGetValue("ForwardGatewayTrust", out var forwardTrust) == true
            && bool.TryParse(forwardTrust, out var enabled) && enabled;
        builderContext.AddRequestTransform(transformContext =>
        {
            // 1. Chống giả mạo: Xóa triệt để các header định danh do client gửi lên
            transformContext.ProxyRequest.Headers.Remove("X-User-Id");
            transformContext.ProxyRequest.Headers.Remove("X-User-Role");
            transformContext.ProxyRequest.Headers.Remove("X-User-Name");
            transformContext.ProxyRequest.Headers.Remove("X-Gateway-Key");
            if (forwardsGatewayTrust)
            {
                transformContext.ProxyRequest.Headers.Add("X-Gateway-Key", gatewayTrustKey);
            }

            // 2. Nếu người dùng đã xác thực JWT hợp lệ, trích xuất claims và forward xuống downstream
            var user = transformContext.HttpContext.User;
            if (user?.Identity?.IsAuthenticated == true)
            {
                var userId = user.FindFirst(ClaimTypes.NameIdentifier)?.Value
                    ?? user.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
                if (!string.IsNullOrWhiteSpace(userId))
                {
                    transformContext.ProxyRequest.Headers.Add("X-User-Id", userId);
                }

                var role = user.FindFirst(ClaimTypes.Role)?.Value
                    ?? user.FindFirst("role")?.Value;
                if (!string.IsNullOrWhiteSpace(role))
                {
                    transformContext.ProxyRequest.Headers.Add("X-User-Role", role);
                }

                var name = user.FindFirst(ClaimTypes.Name)?.Value
                    ?? user.FindFirst(JwtRegisteredClaimNames.UniqueName)?.Value;
                if (!string.IsNullOrWhiteSpace(name))
                {
                    transformContext.ProxyRequest.Headers.Add("X-User-Name", name);
                }
            }

            return ValueTask.CompletedTask;
        });
    });

var app = builder.Build();

app.UseCors();
app.UseAuthentication();
// Sau Authentication để partition analytics đọc được user; trước Authorization để request bị chặn không tới backend.
app.UseRateLimiter();
app.UseAuthorization();

app.MapGet("/health/live", () => Results.Ok(new { status = "Healthy" }));
app.MapReverseProxy();

app.Run();
