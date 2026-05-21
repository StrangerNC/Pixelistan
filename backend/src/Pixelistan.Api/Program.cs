using System.Text;
using FluentValidation;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Pixelistan.Api.Hubs;
using Pixelistan.Api.Middleware;
using Pixelistan.Api.Modules.Admin;
using Pixelistan.Api.Modules.Auth;
using Pixelistan.Api.Modules.Payments;
using Pixelistan.Api.Modules.Pixels;
using Pixelistan.Api.Modules.Uploads;
using Pixelistan.Api.Modules.Users;
using Pixelistan.Api.Services;
using Pixelistan.Application.Interfaces;
using Pixelistan.Infrastructure.Cache;
using Pixelistan.Infrastructure.Moderation;
using Pixelistan.Infrastructure.Payments;
using Pixelistan.Infrastructure.Persistence;
using Pixelistan.Infrastructure.Persistence.Repositories;
using Pixelistan.Infrastructure.Realtime;
using Pixelistan.Infrastructure.Storage;
using StackExchange.Redis;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

// Database
builder.Services.AddDbContext<AppDbContext>(opt =>
    opt.UseNpgsql(builder.Configuration.GetConnectionString("Default")));

// Redis
builder.Services.AddSingleton<IConnectionMultiplexer>(_ =>
    ConnectionMultiplexer.Connect(builder.Configuration.GetConnectionString("Redis")!));

// Repositories
builder.Services.AddScoped<IPixelBlockRepository, PixelBlockRepository>();
builder.Services.AddScoped<IUserRepository, UserRepository>();

// Auth services
builder.Services.AddScoped<TokenService>();

// Infrastructure services
builder.Services.AddSingleton<ICacheService, RedisCacheService>();
builder.Services.AddScoped<IPaymentProvider, MockPaymentProvider>();
builder.Services.AddScoped<IModerationService, MockModerationService>();
builder.Services.AddScoped<IStorageService, LocalStorageService>();
builder.Services.AddScoped<ICanvasNotificationService, SignalRCanvasNotificationService<CanvasHub>>();

// MediatR - scan all modules
builder.Services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(Program).Assembly));

// FluentValidation
builder.Services.AddValidatorsFromAssembly(typeof(Program).Assembly);

// SignalR
builder.Services.AddSignalR();

// JWT Auth
var jwtSecret = builder.Configuration["Jwt:Secret"]
    ?? throw new InvalidOperationException("Jwt:Secret is required.");
if (jwtSecret.Length < 32)
    throw new InvalidOperationException("Jwt:Secret must be at least 32 characters.");
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret)),
            ValidateIssuer = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidateAudience = true,
            ValidAudience = builder.Configuration["Jwt:Audience"],
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero
        };
        // Support SignalR token from query string
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = ctx =>
            {
                var token = ctx.Request.Query["access_token"];
                if (!string.IsNullOrEmpty(token) && ctx.Request.Path.StartsWithSegments("/hubs"))
                    ctx.Token = token;
                return Task.CompletedTask;
            }
        };
    });

builder.Services.AddAuthorization();

// Rate limiting
builder.Services.AddRateLimiter(opt =>
{
    opt.AddFixedWindowLimiter("auth", o =>
    {
        o.PermitLimit = 10;
        o.Window = TimeSpan.FromMinutes(1);
        o.QueueLimit = 0;
    });
    opt.AddFixedWindowLimiter("purchase", o =>
    {
        o.PermitLimit = 5;
        o.Window = TimeSpan.FromMinutes(1);
        o.QueueLimit = 0;
    });
    opt.AddFixedWindowLimiter("upload", o =>
    {
        o.PermitLimit = 10;
        o.Window = TimeSpan.FromMinutes(1);
        o.QueueLimit = 0;
    });
    opt.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
});

// CORS
var corsOrigins = builder.Configuration["App:CorsOrigins"]?.Split(',', StringSplitOptions.RemoveEmptyEntries)
    ?? throw new InvalidOperationException("App:CorsOrigins must be configured.");
builder.Services.AddCors(opt => opt.AddPolicy("Default", policy =>
    policy.WithOrigins(corsOrigins).AllowAnyHeader().AllowAnyMethod().AllowCredentials()));

// Swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "Pixelistan API", Version = "v1" });
    c.AddSecurityDefinition("Bearer", new()
    {
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT"
    });
    c.AddSecurityRequirement(new()
    {
        { new() { Reference = new() { Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme, Id = "Bearer" } }, [] }
    });
});


var app = builder.Build();

// Auto-migrate on startup in development
if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();
}

app.UseMiddleware<ErrorHandlingMiddleware>();
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
app.UseStaticFiles();
app.UseCors("Default");
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

// Map SignalR hub
app.MapHub<CanvasHub>("/hubs/canvas");

// Health checks
app.MapGet("/health", () => Results.Ok(new { status = "healthy" }));
app.MapGet("/health/ready", async (AppDbContext db, IConnectionMultiplexer redis, ILogger<Program> logger) =>
{
    try
    {
        await db.Database.CanConnectAsync();
        await redis.GetDatabase().PingAsync();
        return Results.Ok(new { status = "ready" });
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Readiness check failed");
        return Results.Problem("Service not ready", statusCode: StatusCodes.Status503ServiceUnavailable);
    }
});

// Module endpoints will be added in P2-T4 through P2-T7
app.MapAuthEndpoints();
app.MapPixelEndpoints();
app.MapUploadEndpoints();
app.MapPaymentEndpoints();
app.MapUserEndpoints();
app.MapAdminEndpoints();

app.Run();
