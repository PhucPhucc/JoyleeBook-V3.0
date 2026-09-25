using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Yarp.ReverseProxy.Transforms;

var builder = WebApplication.CreateBuilder(args);

// Load appsettings.Local.json khi chạy local (ưu tiên nếu có)
builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: true);

builder.Services.AddCors(options => options.AddDefaultPolicy(policy => policy
    .WithOrigins(builder.Configuration["Frontend:Origin"] ?? "http://localhost:5080")
    .AllowAnyHeader().AllowAnyMethod()));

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

var jwtIssuer = builder.Configuration["Jwt:Issuer"] ?? "JoyleeBook.Authentication";
var jwtAudience = builder.Configuration["Jwt:Audience"] ?? "JoyleeBook.Api";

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
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("authenticated", policy => policy.RequireAuthenticatedUser());
});

builder.Services.AddReverseProxy()
    .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"))
    .AddTransforms(builderContext =>
    {
        builderContext.AddRequestTransform(transformContext =>
        {
            // 1. Chống giả mạo: Xóa triệt để các header định danh do client gửi lên
            transformContext.ProxyRequest.Headers.Remove("X-User-Id");
            transformContext.ProxyRequest.Headers.Remove("X-User-Role");
            transformContext.ProxyRequest.Headers.Remove("X-User-Name");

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

                var role = user.FindFirst(ClaimTypes.Role)?.Value;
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
app.UseAuthorization();

app.MapGet("/health/live", () => Results.Ok(new { status = "Healthy" }));
app.MapReverseProxy();

app.Run();
