var builder = WebApplication.CreateBuilder(args);
builder.Services.AddCors(options => options.AddDefaultPolicy(policy => policy
    .WithOrigins(builder.Configuration["Frontend:Origin"] ?? "http://localhost:5080")
    .AllowAnyHeader().AllowAnyMethod()));
builder.Services.AddReverseProxy().LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"));
var app = builder.Build();
app.UseCors();
app.MapGet("/health/live", () => Results.Ok(new { status = "Healthy" }));
app.MapReverseProxy();
app.Run();

