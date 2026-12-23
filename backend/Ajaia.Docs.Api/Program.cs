using System.Text.Json;
using System.Text.Json.Serialization;
using Ajaia.Docs.Api.Data;
using Ajaia.Docs.Api.Infrastructure;
using Ajaia.Docs.Api.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Hosts such as Render tell the app which port to use through PORT.
if (Environment.GetEnvironmentVariable("PORT") is { Length: > 0 } port)
{
    builder.WebHost.UseUrls($"http://0.0.0.0:{port}");
}

builder.Services.AddDbContext<AppDbContext>((services, options) =>
    options.UseNpgsql(
        DatabaseUrl.ToConnectionString(
            services.GetRequiredService<IConfiguration>().GetConnectionString("Default")
                ?? throw new InvalidOperationException("Set ConnectionStrings__Default to a PostgreSQL connection string.")),
        npgsql => npgsql.EnableRetryOnFailure()));

builder.Services.AddSingleton<IPasswordHasher<User>, PasswordHasher<User>>();
builder.Services.AddSingleton<TokenService>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<DocumentService>();
builder.Services.AddScoped<ShareService>();
builder.Services.AddScoped<ImportService>();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
    .Configure<TokenService>((options, tokens) =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = tokens.ValidationParameters;
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                context.Token = context.Request.Cookies[TokenService.CookieName];
                return Task.CompletedTask;
            },
        };
    });
builder.Services.AddAuthorization();

builder.Services.AddControllers().AddJsonOptions(options =>
    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase)));
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddSwaggerGen();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages(); // gives bare 401/404 responses a ProblemDetails body
app.UseSecurityHeaders();
app.UseSwagger();
app.UseSwaggerUI();
app.UseFrontendFiles();
app.UseAuthentication();
app.UseAuthorization();

// Every endpoint needs a signed-in user unless it opts out with [AllowAnonymous].
app.MapControllers().RequireAuthorization();
app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
app.MapFallback("/api/{**path}", () => Results.NotFound()); // not the web page
app.MapFallbackToFile("index.html", FrontendHosting.StaticFiles); // Angular handles every other address

await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();
    if (app.Configuration.GetValue<bool>("SeedDemoData"))
    {
        await DemoData.SeedAsync(db, scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>());
    }
    await WarmUp.RunAsync(scope.ServiceProvider);
}

app.Run();

public partial class Program; // lets the tests start the real app
