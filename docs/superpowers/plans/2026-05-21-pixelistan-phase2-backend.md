# Pixelistan Phase 2: Backend Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Implement the full ASP.NET Core 9 backend — infrastructure services (Redis, S3, SignalR), all 6 modules (Auth, Pixels, Uploads, Payments, Users, Admin), JWT auth, rate limiting, Swagger, and health checks.

**Architecture:** Vertical Slice modules inside `Pixelistan.Api/Modules/`. Each module owns its endpoints, commands/queries, validators. Shared infrastructure in `Pixelistan.Infrastructure`. `Program.cs` wires everything via DI. Phase 1 must be complete before starting this phase.

**Tech Stack:** ASP.NET Core 9, MediatR 12, FluentValidation 11, EF Core 9, Npgsql, StackExchange.Redis, ImageSharp, SignalR, JWT Bearer

---

## File Map

```
backend/src/Pixelistan.Api/
├── Program.cs
├── appsettings.json
├── appsettings.Development.json
├── Modules/
│   ├── Auth/
│   │   ├── AuthEndpoints.cs
│   │   ├── Commands/RegisterCommand.cs
│   │   ├── Commands/LoginCommand.cs
│   │   ├── Commands/RefreshCommand.cs
│   │   ├── Commands/LogoutCommand.cs
│   │   ├── Validators/RegisterValidator.cs
│   │   └── Validators/LoginValidator.cs
│   ├── Pixels/
│   │   ├── PixelEndpoints.cs
│   │   ├── Commands/PurchasePixelCommand.cs
│   │   ├── Commands/ValidatePixelCommand.cs
│   │   ├── Queries/GetViewportQuery.cs
│   │   ├── Queries/GetPixelBlockQuery.cs
│   │   └── Queries/SearchPixelBlocksQuery.cs
│   ├── Uploads/
│   │   ├── UploadEndpoints.cs
│   │   └── Commands/UploadImageCommand.cs
│   ├── Payments/
│   │   ├── PaymentEndpoints.cs
│   │   └── Queries/GetPaymentStatusQuery.cs
│   ├── Users/
│   │   ├── UserEndpoints.cs
│   │   ├── Queries/GetMeQuery.cs
│   │   └── Queries/GetMyPixelsQuery.cs
│   └── Admin/
│       ├── AdminEndpoints.cs
│       ├── Commands/ModerateBlockCommand.cs
│       ├── Commands/BanUserCommand.cs
│       ├── Queries/GetAdminPixelsQuery.cs
│       └── Queries/GetAdminStatsQuery.cs
├── Hubs/CanvasHub.cs
├── Middleware/ErrorHandlingMiddleware.cs
└── Extensions/
    ├── ServiceCollectionExtensions.cs
    └── WebApplicationExtensions.cs

backend/src/Pixelistan.Infrastructure/
├── Persistence/
│   ├── Repositories/PixelBlockRepository.cs
│   └── Repositories/UserRepository.cs
├── Cache/RedisCacheService.cs
├── Storage/LocalStorageService.cs
├── Storage/S3StorageService.cs
├── Payments/MockPaymentProvider.cs
├── Moderation/MockModerationService.cs
└── Realtime/SignalRCanvasNotificationService.cs
```

---

### Task 1: Infrastructure services (Redis, Storage, Payment mock, Moderation mock)

**Files:**
- Create: `backend/src/Pixelistan.Infrastructure/Cache/RedisCacheService.cs`
- Create: `backend/src/Pixelistan.Infrastructure/Storage/LocalStorageService.cs`
- Create: `backend/src/Pixelistan.Infrastructure/Payments/MockPaymentProvider.cs`
- Create: `backend/src/Pixelistan.Infrastructure/Moderation/MockModerationService.cs`
- Create: `backend/src/Pixelistan.Infrastructure/Persistence/Repositories/PixelBlockRepository.cs`
- Create: `backend/src/Pixelistan.Infrastructure/Persistence/Repositories/UserRepository.cs`

- [ ] **Step 1: Redis cache service**

```csharp
// backend/src/Pixelistan.Infrastructure/Cache/RedisCacheService.cs
using System.Text.Json;
using Pixelistan.Application.Interfaces;
using StackExchange.Redis;

namespace Pixelistan.Infrastructure.Cache;

public class RedisCacheService(IConnectionMultiplexer redis) : ICacheService
{
    private readonly IDatabase _db = redis.GetDatabase();

    public async Task<T?> GetAsync<T>(string key, CancellationToken ct = default)
    {
        var value = await _db.StringGetAsync(key);
        if (value.IsNullOrEmpty) return default;
        return JsonSerializer.Deserialize<T>(value!);
    }

    public async Task SetAsync<T>(string key, T value, TimeSpan ttl, CancellationToken ct = default)
    {
        var json = JsonSerializer.Serialize(value);
        await _db.StringSetAsync(key, json, ttl);
    }

    public Task RemoveAsync(string key, CancellationToken ct = default) =>
        _db.KeyDeleteAsync(key).ContinueWith(_ => { }, ct);

    public async Task RemoveByPatternAsync(string pattern, CancellationToken ct = default)
    {
        var server = redis.GetServer(redis.GetEndPoints().First());
        var keys = server.Keys(pattern: pattern).ToArray();
        if (keys.Length > 0)
            await _db.KeyDeleteAsync(keys);
    }
}
```

- [ ] **Step 2: Local storage service**

```csharp
// backend/src/Pixelistan.Infrastructure/Storage/LocalStorageService.cs
using Pixelistan.Application.Interfaces;

namespace Pixelistan.Infrastructure.Storage;

public class LocalStorageService(IConfiguration config) : IStorageService
{
    private readonly string _basePath = Path.Combine(Directory.GetCurrentDirectory(), "uploads");
    private readonly string _baseUrl = config["Storage:LocalBaseUrl"] ?? "http://localhost:8080/uploads";

    public async Task<string> UploadAsync(Stream content, string fileName, string contentType, CancellationToken ct = default)
    {
        Directory.CreateDirectory(_basePath);
        var key = $"{Guid.NewGuid():N}_{fileName}";
        var filePath = Path.Combine(_basePath, key);
        await using var fs = File.Create(filePath);
        await content.CopyToAsync(fs, ct);
        return key;
    }

    public Task DeleteAsync(string key, CancellationToken ct = default)
    {
        var filePath = Path.Combine(_basePath, key);
        if (File.Exists(filePath)) File.Delete(filePath);
        return Task.CompletedTask;
    }

    public string GetPublicUrl(string key) => $"{_baseUrl}/{key}";
}
```

- [ ] **Step 3: Mock payment provider**

```csharp
// backend/src/Pixelistan.Infrastructure/Payments/MockPaymentProvider.cs
using Pixelistan.Application.Interfaces;

namespace Pixelistan.Infrastructure.Payments;

public class MockPaymentProvider : IPaymentProvider
{
    public string ProviderName => "mock";

    public Task<PaymentResult> CreatePaymentAsync(PaymentRequest request, CancellationToken ct = default)
    {
        var result = new PaymentResult(
            ProviderId: $"mock_{request.PurchaseId:N}",
            Success: true
        );
        return Task.FromResult(result);
    }

    public Task<bool> VerifyPaymentAsync(string providerPaymentId, CancellationToken ct = default) =>
        Task.FromResult(true);
}
```

- [ ] **Step 4: Mock moderation service**

```csharp
// backend/src/Pixelistan.Infrastructure/Moderation/MockModerationService.cs
using Pixelistan.Application.Interfaces;

namespace Pixelistan.Infrastructure.Moderation;

public class MockModerationService : IModerationService
{
    public Task<ModerationResult> CheckImageAsync(string imageUrl, CancellationToken ct = default) =>
        Task.FromResult(ModerationResult.Approved);
}
```

- [ ] **Step 5: PixelBlockRepository**

```csharp
// backend/src/Pixelistan.Infrastructure/Persistence/Repositories/PixelBlockRepository.cs
using Microsoft.EntityFrameworkCore;
using Pixelistan.Application.Interfaces;
using Pixelistan.Domain.Entities;
using Pixelistan.Domain.Enums;
using Pixelistan.Infrastructure.Persistence;

namespace Pixelistan.Infrastructure.Persistence.Repositories;

public class PixelBlockRepository(AppDbContext db) : IPixelBlockRepository
{
    public Task<PixelBlock?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        db.PixelBlocks.Include(b => b.Owner).FirstOrDefaultAsync(b => b.Id == id, ct);

    public async Task<IReadOnlyList<PixelBlock>> GetByViewportAsync(int x, int y, int width, int height, CancellationToken ct = default)
    {
        var x2 = x + width;
        var y2 = y + height;
        return await db.PixelBlocks
            .Include(b => b.Owner)
            .Where(b => b.Status == PixelBlockStatus.Active &&
                        b.X < x2 && b.X + b.Width > x &&
                        b.Y < y2 && b.Y + b.Height > y)
            .AsNoTracking()
            .ToListAsync(ct);
    }

    public async Task<bool> HasOverlapAsync(int x, int y, int width, int height, Guid? excludeId = null, CancellationToken ct = default)
    {
        var x2 = x + width;
        var y2 = y + height;
        var query = db.PixelBlocks
            .Where(b => b.Status != PixelBlockStatus.Rejected &&
                        b.Status != PixelBlockStatus.Removed &&
                        b.X < x2 && b.X + b.Width > x &&
                        b.Y < y2 && b.Y + b.Height > y);

        if (excludeId.HasValue)
            query = query.Where(b => b.Id != excludeId.Value);

        return await query.AnyAsync(ct);
    }

    public async Task<IReadOnlyList<PixelBlock>> GetByOwnerAsync(Guid ownerId, CancellationToken ct = default) =>
        await db.PixelBlocks.Where(b => b.OwnerId == ownerId).AsNoTracking().ToListAsync(ct);

    public async Task<IReadOnlyList<PixelBlock>> GetByStatusAsync(PixelBlockStatus status, int page, int pageSize, CancellationToken ct = default) =>
        await db.PixelBlocks.Include(b => b.Owner)
            .Where(b => b.Status == status)
            .OrderByDescending(b => b.CreatedAt)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .AsNoTracking().ToListAsync(ct);

    public async Task<IReadOnlyList<PixelBlock>> SearchAsync(string query, CancellationToken ct = default) =>
        await db.PixelBlocks.Include(b => b.Owner)
            .Where(b => b.Status == PixelBlockStatus.Active &&
                        (b.Title.Contains(query) || (b.Url != null && b.Url.Contains(query))))
            .Take(20).AsNoTracking().ToListAsync(ct);

    public async Task AddAsync(PixelBlock block, CancellationToken ct = default) =>
        await db.PixelBlocks.AddAsync(block, ct);

    public Task SaveChangesAsync(CancellationToken ct = default) =>
        db.SaveChangesAsync(ct);

    public Task<int> GetTotalSoldAsync(CancellationToken ct = default) =>
        db.PixelBlocks.CountAsync(b => b.Status == PixelBlockStatus.Active, ct);

    public Task<int> GetTotalPixelsSoldAsync(CancellationToken ct = default) =>
        db.PixelBlocks
            .Where(b => b.Status == PixelBlockStatus.Active)
            .SumAsync(b => b.Width * b.Height, ct);
}
```

- [ ] **Step 6: UserRepository**

```csharp
// backend/src/Pixelistan.Infrastructure/Persistence/Repositories/UserRepository.cs
using Microsoft.EntityFrameworkCore;
using Pixelistan.Application.Interfaces;
using Pixelistan.Domain.Entities;
using Pixelistan.Infrastructure.Persistence;

namespace Pixelistan.Infrastructure.Persistence.Repositories;

public class UserRepository(AppDbContext db) : IUserRepository
{
    public Task<User?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        db.Users.FirstOrDefaultAsync(u => u.Id == id, ct);

    public Task<User?> GetByEmailAsync(string email, CancellationToken ct = default) =>
        db.Users.FirstOrDefaultAsync(u => u.Email == email.ToLower(), ct);

    public Task<User?> GetByUsernameAsync(string username, CancellationToken ct = default) =>
        db.Users.FirstOrDefaultAsync(u => u.Username == username, ct);

    public Task<bool> EmailExistsAsync(string email, CancellationToken ct = default) =>
        db.Users.AnyAsync(u => u.Email == email.ToLower(), ct);

    public Task<bool> UsernameExistsAsync(string username, CancellationToken ct = default) =>
        db.Users.AnyAsync(u => u.Username == username, ct);

    public async Task AddAsync(User user, CancellationToken ct = default) =>
        await db.Users.AddAsync(user, ct);

    public async Task AddSessionAsync(Session session, CancellationToken ct = default) =>
        await db.Sessions.AddAsync(session, ct);

    public Task<Session?> GetSessionByTokenHashAsync(string tokenHash, CancellationToken ct = default) =>
        db.Sessions.Include(s => s.User)
            .FirstOrDefaultAsync(s => s.RefreshTokenHash == tokenHash && s.ExpiresAt > DateTimeOffset.UtcNow, ct);

    public Task RemoveSessionAsync(Session session, CancellationToken ct = default)
    {
        db.Sessions.Remove(session);
        return Task.CompletedTask;
    }

    public Task SaveChangesAsync(CancellationToken ct = default) =>
        db.SaveChangesAsync(ct);
}
```

- [ ] **Step 7: Commit**

```bash
cd /Users/cursed/Projects/Pixelistan
git add backend/src/Pixelistan.Infrastructure/
git commit -m "feat: add infrastructure services (Redis, storage, payments, moderation, repositories)"
```

---

### Task 2: SignalR Hub and notification service

**Files:**
- Create: `backend/src/Pixelistan.Api/Hubs/CanvasHub.cs`
- Create: `backend/src/Pixelistan.Infrastructure/Realtime/SignalRCanvasNotificationService.cs`

- [ ] **Step 1: Create CanvasHub**

```csharp
// backend/src/Pixelistan.Api/Hubs/CanvasHub.cs
using Microsoft.AspNetCore.SignalR;

namespace Pixelistan.Api.Hubs;

public class CanvasHub : Hub
{
    public async Task JoinViewport(int x, int y, int width, int height)
    {
        var groupName = GetViewportGroup(x, y, width, height);
        await Groups.AddToGroupAsync(Context.ConnectionId, groupName);
        await Groups.AddToGroupAsync(Context.ConnectionId, "global");
    }

    public async Task LeaveViewport()
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, "global");
    }

    public override async Task OnConnectedAsync()
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, "global");
        await base.OnConnectedAsync();
    }

    private static string GetViewportGroup(int x, int y, int width, int height) =>
        $"viewport_{x}_{y}_{width}_{height}";
}
```

- [ ] **Step 2: Create SignalR notification service**

```csharp
// backend/src/Pixelistan.Infrastructure/Realtime/SignalRCanvasNotificationService.cs
using Microsoft.AspNetCore.SignalR;
using Pixelistan.Api.Hubs;
using Pixelistan.Application.DTOs;
using Pixelistan.Application.Interfaces;

namespace Pixelistan.Infrastructure.Realtime;

public class SignalRCanvasNotificationService(IHubContext<CanvasHub> hub) : ICanvasNotificationService
{
    public Task BroadcastBlockPurchasedAsync(PixelBlockDto block, CancellationToken ct = default) =>
        hub.Clients.Group("global").SendAsync("BlockPurchased", block, ct);

    public Task BroadcastStatsUpdatedAsync(StatsDto stats, CancellationToken ct = default) =>
        hub.Clients.Group("global").SendAsync("StatsUpdated", stats, ct);
}
```

- [ ] **Step 3: Commit**

```bash
cd /Users/cursed/Projects/Pixelistan
git add backend/src/Pixelistan.Api/Hubs/ backend/src/Pixelistan.Infrastructure/Realtime/
git commit -m "feat: add SignalR hub and canvas notification service"
```

---

### Task 3: Program.cs and DI setup

**Files:**
- Create: `backend/src/Pixelistan.Api/Program.cs`
- Create: `backend/src/Pixelistan.Api/appsettings.json`
- Create: `backend/src/Pixelistan.Api/appsettings.Development.json`
- Create: `backend/src/Pixelistan.Api/Middleware/ErrorHandlingMiddleware.cs`

- [ ] **Step 1: Create ErrorHandlingMiddleware**

```csharp
// backend/src/Pixelistan.Api/Middleware/ErrorHandlingMiddleware.cs
using System.Net;
using System.Text.Json;

namespace Pixelistan.Api.Middleware;

public class ErrorHandlingMiddleware(RequestDelegate next, ILogger<ErrorHandlingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unhandled exception");
            context.Response.StatusCode = (int)HttpStatusCode.InternalServerError;
            context.Response.ContentType = "application/json";
            var response = new { error = "Internal server error", traceId = context.TraceIdentifier };
            await context.Response.WriteAsync(JsonSerializer.Serialize(response));
        }
    }
}
```

- [ ] **Step 2: Create appsettings.json**

```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  },
  "AllowedHosts": "*",
  "ConnectionStrings": {
    "Default": "Host=localhost;Database=pixelistan;Username=pixelistan;Password=changeme_dev",
    "Redis": "localhost:6379,password=changeme_dev"
  },
  "Jwt": {
    "Secret": "change_this_to_a_very_long_random_secret_at_least_32_chars",
    "Issuer": "pixelistan",
    "Audience": "pixelistan",
    "AccessTokenMinutes": 15,
    "RefreshTokenDays": 7
  },
  "Storage": {
    "Provider": "local",
    "LocalBaseUrl": "http://localhost:8080/uploads",
    "Endpoint": "http://localhost:9000",
    "AccessKey": "minioadmin",
    "SecretKey": "changeme_dev",
    "Bucket": "pixelistan"
  },
  "App": {
    "BasePricePerPixel": 1.0,
    "CorsOrigins": "http://localhost:5173",
    "MinBlockSize": 10,
    "MaxBlockSize": 500,
    "CanvasSize": 1000
  }
}
```

- [ ] **Step 3: Create Program.cs**

```csharp
// backend/src/Pixelistan.Api/Program.cs
using System.Text;
using FluentValidation;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Pixelistan.Api.Hubs;
using Pixelistan.Api.Middleware;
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

// Infrastructure services
builder.Services.AddSingleton<ICacheService, RedisCacheService>();
builder.Services.AddScoped<IPaymentProvider, MockPaymentProvider>();
builder.Services.AddScoped<IModerationService, MockModerationService>();
builder.Services.AddScoped<IStorageService, LocalStorageService>();
builder.Services.AddScoped<ICanvasNotificationService, SignalRCanvasNotificationService>();

// MediatR - scan all modules
builder.Services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(Program).Assembly));

// FluentValidation
builder.Services.AddValidatorsFromAssembly(typeof(Program).Assembly);

// SignalR
builder.Services.AddSignalR();

// JWT Auth
var jwtSecret = builder.Configuration["Jwt:Secret"]!;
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
var corsOrigins = builder.Configuration["App:CorsOrigins"]?.Split(',') ?? ["http://localhost:5173"];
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

// Serve local uploads as static files
builder.Services.AddDirectoryBrowser();

var app = builder.Build();

// Auto-migrate on startup in development
if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();
}

app.UseMiddleware<ErrorHandlingMiddleware>();
app.UseSwagger();
app.UseSwaggerUI();
app.UseStaticFiles();
app.UseCors("Default");
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

// Map SignalR hub
app.MapHub<CanvasHub>("/hubs/canvas");

// Health checks
app.MapGet("/health", () => Results.Ok(new { status = "healthy" }));
app.MapGet("/health/ready", async (AppDbContext db, IConnectionMultiplexer redis) =>
{
    try
    {
        await db.Database.CanConnectAsync();
        await redis.GetDatabase().PingAsync();
        return Results.Ok(new { status = "ready" });
    }
    catch (Exception ex)
    {
        return Results.Problem(ex.Message);
    }
});

// Map all module endpoints (will be added in later tasks)
// app.MapAuthEndpoints();
// app.MapPixelEndpoints();
// app.MapUploadEndpoints();
// app.MapPaymentEndpoints();
// app.MapUserEndpoints();
// app.MapAdminEndpoints();

app.Run();
```

- [ ] **Step 4: Verify backend builds and starts**

```bash
cd /Users/cursed/Projects/Pixelistan/backend
dotnet build
```

Expected: `Build succeeded. 0 Error(s)`

Start backend (with dev services running from Phase 1):

```bash
cd /Users/cursed/Projects/Pixelistan/backend
dotnet run --project src/Pixelistan.Api
```

Expected: Server starts on `http://localhost:8080`, Swagger at `/swagger`

Stop with Ctrl+C.

- [ ] **Step 5: Commit**

```bash
cd /Users/cursed/Projects/Pixelistan
git add backend/src/Pixelistan.Api/Program.cs backend/src/Pixelistan.Api/appsettings*.json backend/src/Pixelistan.Api/Middleware/
git commit -m "feat: configure Program.cs with DI, JWT, rate limiting, CORS, SignalR"
```

---

### Task 4: Auth module

**Files:**
- Create: `backend/src/Pixelistan.Api/Modules/Auth/AuthEndpoints.cs`
- Create: `backend/src/Pixelistan.Api/Modules/Auth/Commands/RegisterCommand.cs`
- Create: `backend/src/Pixelistan.Api/Modules/Auth/Commands/LoginCommand.cs`
- Create: `backend/src/Pixelistan.Api/Modules/Auth/Commands/RefreshCommand.cs`
- Create: `backend/src/Pixelistan.Api/Modules/Auth/Commands/LogoutCommand.cs`
- Create: `backend/src/Pixelistan.Api/Modules/Auth/Validators/RegisterValidator.cs`
- Create: `backend/src/Pixelistan.Api/Modules/Auth/Validators/LoginValidator.cs`
- Create: `backend/src/Pixelistan.Api/Services/TokenService.cs`

- [ ] **Step 1: Create TokenService**

```csharp
// backend/src/Pixelistan.Api/Services/TokenService.cs
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using Pixelistan.Domain.Entities;

namespace Pixelistan.Api.Services;

public class TokenService(IConfiguration config)
{
    public string GenerateAccessToken(User user)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(config["Jwt:Secret"]!));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(ClaimTypes.Name, user.Username),
            new Claim(ClaimTypes.Role, user.Role.ToString())
        };
        var token = new JwtSecurityToken(
            issuer: config["Jwt:Issuer"],
            audience: config["Jwt:Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(int.Parse(config["Jwt:AccessTokenMinutes"] ?? "15")),
            signingCredentials: creds
        );
        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public string GenerateRefreshToken() =>
        Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));

    public string HashToken(string token)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(token));
        return Convert.ToHexString(bytes).ToLower();
    }
}
```

Register in `Program.cs`:
```csharp
builder.Services.AddScoped<TokenService>();
```

- [ ] **Step 2: Register command + validator**

```csharp
// backend/src/Pixelistan.Api/Modules/Auth/Commands/RegisterCommand.cs
using MediatR;
using Pixelistan.Application.Interfaces;
using Pixelistan.Api.Services;
using Pixelistan.Domain.Entities;

namespace Pixelistan.Api.Modules.Auth.Commands;

public record RegisterCommand(string Email, string Username, string Password) : IRequest<AuthResult>;
public record AuthResult(string AccessToken, string RefreshToken, UserInfo User);
public record UserInfo(Guid Id, string Email, string Username, string Role);

public class RegisterHandler(IUserRepository users, TokenService tokens) : IRequestHandler<RegisterCommand, AuthResult>
{
    public async Task<AuthResult> Handle(RegisterCommand request, CancellationToken ct)
    {
        if (await users.EmailExistsAsync(request.Email, ct))
            throw new InvalidOperationException("Email already registered");
        if (await users.UsernameExistsAsync(request.Username, ct))
            throw new InvalidOperationException("Username already taken");

        var user = new User
        {
            Email = request.Email.ToLower(),
            Username = request.Username,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password)
        };
        await users.AddAsync(user, ct);

        var refreshToken = tokens.GenerateRefreshToken();
        var session = new Session
        {
            UserId = user.Id,
            RefreshTokenHash = tokens.HashToken(refreshToken),
            ExpiresAt = DateTimeOffset.UtcNow.AddDays(7)
        };
        await users.AddSessionAsync(session, ct);
        await users.SaveChangesAsync(ct);

        return new AuthResult(
            tokens.GenerateAccessToken(user),
            refreshToken,
            new UserInfo(user.Id, user.Email, user.Username, user.Role.ToString())
        );
    }
}
```

Add BCrypt package:
```bash
cd /Users/cursed/Projects/Pixelistan/backend
dotnet add src/Pixelistan.Api/Pixelistan.Api.csproj package BCrypt.Net-Next --version 4.0.3
```

```csharp
// backend/src/Pixelistan.Api/Modules/Auth/Validators/RegisterValidator.cs
using FluentValidation;
using Pixelistan.Api.Modules.Auth.Commands;

namespace Pixelistan.Api.Modules.Auth.Validators;

public class RegisterValidator : AbstractValidator<RegisterCommand>
{
    public RegisterValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(x => x.Username).NotEmpty().MinimumLength(3).MaximumLength(50)
            .Matches("^[a-zA-Z0-9_]+$").WithMessage("Username can only contain letters, numbers and underscores");
        RuleFor(x => x.Password).NotEmpty().MinimumLength(8).MaximumLength(100);
    }
}
```

- [ ] **Step 3: Login command + validator**

```csharp
// backend/src/Pixelistan.Api/Modules/Auth/Commands/LoginCommand.cs
using MediatR;
using Pixelistan.Application.Interfaces;
using Pixelistan.Api.Services;
using Pixelistan.Domain.Entities;

namespace Pixelistan.Api.Modules.Auth.Commands;

public record LoginCommand(string Email, string Password) : IRequest<AuthResult>;

public class LoginHandler(IUserRepository users, TokenService tokens) : IRequestHandler<LoginCommand, AuthResult>
{
    public async Task<AuthResult> Handle(LoginCommand request, CancellationToken ct)
    {
        var user = await users.GetByEmailAsync(request.Email, ct)
            ?? throw new UnauthorizedAccessException("Invalid credentials");

        if (user.IsBanned)
            throw new UnauthorizedAccessException("Account is banned");

        if (!BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
            throw new UnauthorizedAccessException("Invalid credentials");

        var refreshToken = tokens.GenerateRefreshToken();
        var session = new Session
        {
            UserId = user.Id,
            RefreshTokenHash = tokens.HashToken(refreshToken),
            ExpiresAt = DateTimeOffset.UtcNow.AddDays(7)
        };
        await users.AddSessionAsync(session, ct);
        await users.SaveChangesAsync(ct);

        return new AuthResult(
            tokens.GenerateAccessToken(user),
            refreshToken,
            new UserInfo(user.Id, user.Email, user.Username, user.Role.ToString())
        );
    }
}
```

```csharp
// backend/src/Pixelistan.Api/Modules/Auth/Validators/LoginValidator.cs
using FluentValidation;
using Pixelistan.Api.Modules.Auth.Commands;

namespace Pixelistan.Api.Modules.Auth.Validators;

public class LoginValidator : AbstractValidator<LoginCommand>
{
    public LoginValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.Password).NotEmpty();
    }
}
```

- [ ] **Step 4: Refresh and Logout commands**

```csharp
// backend/src/Pixelistan.Api/Modules/Auth/Commands/RefreshCommand.cs
using MediatR;
using Pixelistan.Application.Interfaces;
using Pixelistan.Api.Services;
using Pixelistan.Domain.Entities;

namespace Pixelistan.Api.Modules.Auth.Commands;

public record RefreshCommand(string RefreshToken) : IRequest<AuthResult>;

public class RefreshHandler(IUserRepository users, TokenService tokens) : IRequestHandler<RefreshCommand, AuthResult>
{
    public async Task<AuthResult> Handle(RefreshCommand request, CancellationToken ct)
    {
        var hash = tokens.HashToken(request.RefreshToken);
        var session = await users.GetSessionByTokenHashAsync(hash, ct)
            ?? throw new UnauthorizedAccessException("Invalid or expired refresh token");

        var user = session.User;
        if (user.IsBanned) throw new UnauthorizedAccessException("Account is banned");

        await users.RemoveSessionAsync(session, ct);

        var newRefreshToken = tokens.GenerateRefreshToken();
        var newSession = new Session
        {
            UserId = user.Id,
            RefreshTokenHash = tokens.HashToken(newRefreshToken),
            ExpiresAt = DateTimeOffset.UtcNow.AddDays(7)
        };
        await users.AddSessionAsync(newSession, ct);
        await users.SaveChangesAsync(ct);

        return new AuthResult(
            tokens.GenerateAccessToken(user),
            newRefreshToken,
            new UserInfo(user.Id, user.Email, user.Username, user.Role.ToString())
        );
    }
}
```

```csharp
// backend/src/Pixelistan.Api/Modules/Auth/Commands/LogoutCommand.cs
using MediatR;
using Pixelistan.Application.Interfaces;
using Pixelistan.Api.Services;

namespace Pixelistan.Api.Modules.Auth.Commands;

public record LogoutCommand(string RefreshToken) : IRequest;

public class LogoutHandler(IUserRepository users, TokenService tokens) : IRequestHandler<LogoutCommand>
{
    public async Task Handle(LogoutCommand request, CancellationToken ct)
    {
        var hash = tokens.HashToken(request.RefreshToken);
        var session = await users.GetSessionByTokenHashAsync(hash, ct);
        if (session is not null)
        {
            await users.RemoveSessionAsync(session, ct);
            await users.SaveChangesAsync(ct);
        }
    }
}
```

- [ ] **Step 5: Auth endpoints**

```csharp
// backend/src/Pixelistan.Api/Modules/Auth/AuthEndpoints.cs
using MediatR;
using Pixelistan.Api.Modules.Auth.Commands;

namespace Pixelistan.Api.Modules.Auth;

public static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/auth").WithTags("Auth");

        group.MapPost("/register", async (RegisterCommand command, IMediator mediator, CancellationToken ct) =>
        {
            var result = await mediator.Send(command, ct);
            return Results.Ok(result);
        }).RequireRateLimiting("auth");

        group.MapPost("/login", async (LoginCommand command, IMediator mediator, CancellationToken ct) =>
        {
            var result = await mediator.Send(command, ct);
            return Results.Ok(result);
        }).RequireRateLimiting("auth");

        group.MapPost("/refresh", async (RefreshCommand command, IMediator mediator, CancellationToken ct) =>
        {
            var result = await mediator.Send(command, ct);
            return Results.Ok(result);
        });

        group.MapPost("/logout", async (LogoutCommand command, IMediator mediator, CancellationToken ct) =>
        {
            await mediator.Send(command, ct);
            return Results.NoContent();
        }).RequireAuthorization();

        return app;
    }
}
```

Add to `Program.cs` after hub mapping:
```csharp
app.MapAuthEndpoints();
```

- [ ] **Step 6: Verify auth endpoints work**

```bash
cd /Users/cursed/Projects/Pixelistan/backend && dotnet build
dotnet run --project src/Pixelistan.Api
```

Test register:
```bash
curl -X POST http://localhost:8080/api/v1/auth/register \
  -H "Content-Type: application/json" \
  -d '{"email":"test@test.com","username":"testuser","password":"password123"}'
```

Expected: `{"accessToken":"eyJ...","refreshToken":"...","user":{"id":"...","email":"test@test.com","username":"testuser","role":"User"}}`

- [ ] **Step 7: Commit**

```bash
cd /Users/cursed/Projects/Pixelistan
git add backend/src/Pixelistan.Api/Modules/Auth/ backend/src/Pixelistan.Api/Services/
git commit -m "feat: implement Auth module (register, login, refresh, logout)"
```

---

### Task 5: Pixels module

**Files:**
- Create: `backend/src/Pixelistan.Api/Modules/Pixels/PixelEndpoints.cs`
- Create: `backend/src/Pixelistan.Api/Modules/Pixels/Commands/ValidatePixelCommand.cs`
- Create: `backend/src/Pixelistan.Api/Modules/Pixels/Commands/PurchasePixelCommand.cs`
- Create: `backend/src/Pixelistan.Api/Modules/Pixels/Queries/GetViewportQuery.cs`
- Create: `backend/src/Pixelistan.Api/Modules/Pixels/Queries/GetPixelBlockQuery.cs`
- Create: `backend/src/Pixelistan.Api/Modules/Pixels/Queries/SearchPixelBlocksQuery.cs`

- [ ] **Step 1: Validate pixel command (no DB write, returns price)**

```csharp
// backend/src/Pixelistan.Api/Modules/Pixels/Commands/ValidatePixelCommand.cs
using MediatR;
using Pixelistan.Application.Interfaces;
using Pixelistan.Domain.Entities;

namespace Pixelistan.Api.Modules.Pixels.Commands;

public record ValidatePixelCommand(int X, int Y, int Width, int Height) : IRequest<ValidationResult>;
public record ValidationResult(bool IsAvailable, decimal Price, string? ConflictReason = null);

public class ValidatePixelHandler(
    IPixelBlockRepository blocks,
    ICacheService cache,
    IConfiguration config) : IRequestHandler<ValidatePixelCommand, ValidationResult>
{
    public async Task<ValidationResult> Handle(ValidatePixelCommand req, CancellationToken ct)
    {
        var canvasSize = int.Parse(config["App:CanvasSize"] ?? "1000");
        var minBlock = int.Parse(config["App:MinBlockSize"] ?? "10");
        var maxBlock = int.Parse(config["App:MaxBlockSize"] ?? "500");

        if (req.X < 0 || req.Y < 0 || req.X + req.Width > canvasSize || req.Y + req.Height > canvasSize)
            return new ValidationResult(false, 0, "Area is outside canvas bounds");

        if (req.Width < minBlock || req.Height < minBlock)
            return new ValidationResult(false, 0, $"Minimum block size is {minBlock}x{minBlock}");

        if (req.Width % minBlock != 0 || req.Height % minBlock != 0)
            return new ValidationResult(false, 0, $"Dimensions must be multiples of {minBlock}");

        if (req.Width > maxBlock || req.Height > maxBlock)
            return new ValidationResult(false, 0, $"Maximum block size is {maxBlock}x{maxBlock}");

        var hasOverlap = await blocks.HasOverlapAsync(req.X, req.Y, req.Width, req.Height, null, ct);
        if (hasOverlap)
            return new ValidationResult(false, 0, "Area is already taken");

        var price = await CalculatePriceAsync(req.X, req.Y, req.Width, req.Height, ct);
        return new ValidationResult(true, price);
    }

    private async Task<decimal> CalculatePriceAsync(int x, int y, int width, int height, CancellationToken ct)
    {
        var basePrice = decimal.Parse(config["App:BasePricePerPixel"] ?? "1");
        var area = width * height;

        // Get multiplier from pricing zones (cached)
        var cacheKey = $"pricing:zones";
        var zones = await cache.GetAsync<List<PricingZone>>(cacheKey, ct);
        if (zones is null)
        {
            // Will be populated when Infrastructure is accessible here
            // For now, use default multiplier
            return basePrice * area;
        }

        var multiplier = 1.0m;
        // Use highest multiplier zone that contains the center of the block
        var centerX = x + width / 2;
        var centerY = y + height / 2;
        foreach (var zone in zones.OrderByDescending(z => z.PriceMultiplier))
        {
            if (centerX >= zone.X && centerX < zone.X + zone.Width &&
                centerY >= zone.Y && centerY < zone.Y + zone.Height)
            {
                multiplier = zone.PriceMultiplier;
                break;
            }
        }

        return basePrice * area * multiplier;
    }
}
```

- [ ] **Step 2: Purchase pixel command**

```csharp
// backend/src/Pixelistan.Api/Modules/Pixels/Commands/PurchasePixelCommand.cs
using MediatR;
using Pixelistan.Application.DTOs;
using Pixelistan.Application.Interfaces;
using Pixelistan.Domain.Entities;
using Pixelistan.Domain.Enums;
using Pixelistan.Infrastructure.Persistence;

namespace Pixelistan.Api.Modules.Pixels.Commands;

public record PurchasePixelCommand(
    int X, int Y, int Width, int Height,
    string Title, string? Url, Guid UploadId,
    Guid UserId) : IRequest<PixelBlockDto>;

public class PurchasePixelHandler(
    IPixelBlockRepository blocks,
    IUserRepository users,
    IPaymentProvider payment,
    IModerationService moderation,
    ICanvasNotificationService notifications,
    ICacheService cache,
    AppDbContext db,
    IConfiguration config) : IRequestHandler<PurchasePixelCommand, PixelBlockDto>
{
    public async Task<PixelBlockDto> Handle(PurchasePixelCommand req, CancellationToken ct)
    {
        // Validate again (idempotent guard)
        var hasOverlap = await blocks.HasOverlapAsync(req.X, req.Y, req.Width, req.Height, null, ct);
        if (hasOverlap) throw new InvalidOperationException("Area is already taken");

        var basePrice = decimal.Parse(config["App:BasePricePerPixel"] ?? "1");
        var price = basePrice * req.Width * req.Height;

        var upload = await db.Uploads.FindAsync([req.UploadId], ct)
            ?? throw new InvalidOperationException("Upload not found");

        // Atomic transaction: block + purchase + payment
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        try
        {
            var block = new PixelBlock
            {
                OwnerId = req.UserId,
                X = req.X, Y = req.Y, Width = req.Width, Height = req.Height,
                Title = req.Title,
                Url = req.Url,
                ImageUrl = upload.ProcessedUrl ?? upload.OriginalUrl,
                Status = PixelBlockStatus.PendingModeration,
                PurchasePrice = price
            };
            await blocks.AddAsync(block, ct);
            await blocks.SaveChangesAsync(ct);

            var purchase = new Purchase
            {
                UserId = req.UserId,
                PixelBlockId = block.Id,
                Amount = price,
                Status = PurchaseStatus.Pending
            };
            await db.Purchases.AddAsync(purchase, ct);
            await db.SaveChangesAsync(ct);

            var paymentResult = await payment.CreatePaymentAsync(
                new PaymentRequest(purchase.Id, price, $"Pixels {req.Width}x{req.Height}"), ct);

            var paymentRecord = new Payment
            {
                PurchaseId = purchase.Id,
                Provider = payment.ProviderName,
                ProviderPaymentId = paymentResult.ProviderId,
                Status = paymentResult.Success ? PaymentStatus.Completed : PaymentStatus.Failed,
                Amount = price
            };
            await db.Payments.AddAsync(paymentRecord, ct);

            purchase.Status = paymentResult.Success ? PurchaseStatus.Completed : PurchaseStatus.Failed;
            await db.SaveChangesAsync(ct);

            await tx.CommitAsync(ct);

            // Run moderation asynchronously after commit
            _ = Task.Run(async () =>
            {
                var moderationResult = await moderation.CheckImageAsync(block.ImageUrl!, CancellationToken.None);
                block.Status = moderationResult == ModerationResult.Approved
                    ? PixelBlockStatus.Active
                    : PixelBlockStatus.Rejected;
                upload.ModerationStatus = moderationResult == ModerationResult.Approved
                    ? ModerationStatus.Approved
                    : ModerationStatus.Rejected;
                await blocks.SaveChangesAsync(CancellationToken.None);

                if (block.Status == PixelBlockStatus.Active)
                {
                    var owner = await users.GetByIdAsync(req.UserId);
                    var dto = MapToDto(block, owner!.Username);
                    await notifications.BroadcastBlockPurchasedAsync(dto);
                    await cache.RemoveByPatternAsync("canvas:viewport:*");
                }
            });

            var user = await users.GetByIdAsync(req.UserId, ct);
            return MapToDto(block, user!.Username);
        }
        catch
        {
            await tx.RollbackAsync(ct);
            throw;
        }
    }

    private static PixelBlockDto MapToDto(PixelBlock b, string username) =>
        new(b.Id, b.X, b.Y, b.Width, b.Height, b.Title, b.Url,
            b.ImageUrl, b.Status, username, b.PurchasePrice, b.Views, b.Clicks, b.CreatedAt);
}
```

- [ ] **Step 3: Viewport and block queries**

```csharp
// backend/src/Pixelistan.Api/Modules/Pixels/Queries/GetViewportQuery.cs
using MediatR;
using Pixelistan.Application.DTOs;
using Pixelistan.Application.Interfaces;

namespace Pixelistan.Api.Modules.Pixels.Queries;

public record GetViewportQuery(int X, int Y, int Width, int Height) : IRequest<IReadOnlyList<PixelBlockDto>>;

public class GetViewportHandler(IPixelBlockRepository blocks, ICacheService cache)
    : IRequestHandler<GetViewportQuery, IReadOnlyList<PixelBlockDto>>
{
    public async Task<IReadOnlyList<PixelBlockDto>> Handle(GetViewportQuery req, CancellationToken ct)
    {
        var cacheKey = $"canvas:viewport:{req.X}:{req.Y}:{req.Width}:{req.Height}";
        var cached = await cache.GetAsync<IReadOnlyList<PixelBlockDto>>(cacheKey, ct);
        if (cached is not null) return cached;

        var blockList = await blocks.GetByViewportAsync(req.X, req.Y, req.Width, req.Height, ct);
        var dtos = blockList.Select(b => new PixelBlockDto(
            b.Id, b.X, b.Y, b.Width, b.Height, b.Title, b.Url,
            b.ImageUrl, b.Status, b.Owner.Username, b.PurchasePrice, b.Views, b.Clicks, b.CreatedAt
        )).ToList();

        await cache.SetAsync(cacheKey, dtos, TimeSpan.FromSeconds(30), ct);
        return dtos;
    }
}
```

```csharp
// backend/src/Pixelistan.Api/Modules/Pixels/Queries/GetPixelBlockQuery.cs
using MediatR;
using Pixelistan.Application.DTOs;
using Pixelistan.Application.Interfaces;
using Pixelistan.Infrastructure.Persistence;

namespace Pixelistan.Api.Modules.Pixels.Queries;

public record GetPixelBlockQuery(Guid Id) : IRequest<PixelBlockDto?>;

public class GetPixelBlockHandler(IPixelBlockRepository blocks, AppDbContext db)
    : IRequestHandler<GetPixelBlockQuery, PixelBlockDto?>
{
    public async Task<PixelBlockDto?> Handle(GetPixelBlockQuery req, CancellationToken ct)
    {
        var block = await blocks.GetByIdAsync(req.Id, ct);
        if (block is null) return null;

        // Track view
        block.Views++;
        await blocks.SaveChangesAsync(ct);

        return new PixelBlockDto(block.Id, block.X, block.Y, block.Width, block.Height,
            block.Title, block.Url, block.ImageUrl, block.Status, block.Owner.Username,
            block.PurchasePrice, block.Views, block.Clicks, block.CreatedAt);
    }
}
```

```csharp
// backend/src/Pixelistan.Api/Modules/Pixels/Queries/SearchPixelBlocksQuery.cs
using MediatR;
using Pixelistan.Application.DTOs;
using Pixelistan.Application.Interfaces;

namespace Pixelistan.Api.Modules.Pixels.Queries;

public record SearchPixelBlocksQuery(string Q) : IRequest<IReadOnlyList<PixelBlockDto>>;

public class SearchPixelBlocksHandler(IPixelBlockRepository blocks)
    : IRequestHandler<SearchPixelBlocksQuery, IReadOnlyList<PixelBlockDto>>
{
    public async Task<IReadOnlyList<PixelBlockDto>> Handle(SearchPixelBlocksQuery req, CancellationToken ct)
    {
        var results = await blocks.SearchAsync(req.Q, ct);
        return results.Select(b => new PixelBlockDto(b.Id, b.X, b.Y, b.Width, b.Height,
            b.Title, b.Url, b.ImageUrl, b.Status, b.Owner.Username,
            b.PurchasePrice, b.Views, b.Clicks, b.CreatedAt)).ToList();
    }
}
```

- [ ] **Step 4: Pixel endpoints**

```csharp
// backend/src/Pixelistan.Api/Modules/Pixels/PixelEndpoints.cs
using System.Security.Claims;
using MediatR;
using Pixelistan.Api.Modules.Pixels.Commands;
using Pixelistan.Api.Modules.Pixels.Queries;

namespace Pixelistan.Api.Modules.Pixels;

public static class PixelEndpoints
{
    public static IEndpointRouteBuilder MapPixelEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/pixels").WithTags("Pixels");

        group.MapGet("", async (int x, int y, int w, int h, IMediator mediator, CancellationToken ct) =>
            Results.Ok(await mediator.Send(new GetViewportQuery(x, y, w, h), ct)));

        group.MapGet("{id:guid}", async (Guid id, IMediator mediator, CancellationToken ct) =>
        {
            var result = await mediator.Send(new GetPixelBlockQuery(id), ct);
            return result is null ? Results.NotFound() : Results.Ok(result);
        });

        group.MapPost("/validate", async (ValidatePixelCommand command, IMediator mediator, CancellationToken ct) =>
            Results.Ok(await mediator.Send(command, ct)));

        group.MapPost("/purchase", async (PurchasePixelCommand command, ClaimsPrincipal user, IMediator mediator, CancellationToken ct) =>
        {
            var userId = Guid.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var result = await mediator.Send(command with { UserId = userId }, ct);
            return Results.Created($"/api/v1/pixels/{result.Id}", result);
        }).RequireAuthorization().RequireRateLimiting("purchase");

        group.MapGet("/search", async (string q, IMediator mediator, CancellationToken ct) =>
            Results.Ok(await mediator.Send(new SearchPixelBlocksQuery(q), ct)));

        return app;
    }
}
```

Add to `Program.cs`: `app.MapPixelEndpoints();`

- [ ] **Step 5: Commit**

```bash
cd /Users/cursed/Projects/Pixelistan
git add backend/src/Pixelistan.Api/Modules/Pixels/
git commit -m "feat: implement Pixels module (validate, purchase, viewport, search)"
```

---

### Task 6: Uploads module

**Files:**
- Create: `backend/src/Pixelistan.Api/Modules/Uploads/UploadEndpoints.cs`
- Create: `backend/src/Pixelistan.Api/Modules/Uploads/Commands/UploadImageCommand.cs`

- [ ] **Step 1: Upload command with ImageSharp processing**

```csharp
// backend/src/Pixelistan.Api/Modules/Uploads/Commands/UploadImageCommand.cs
using MediatR;
using Pixelistan.Application.Interfaces;
using Pixelistan.Domain.Entities;
using Pixelistan.Infrastructure.Persistence;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Webp;
using SixLabors.ImageSharp.Processing;

namespace Pixelistan.Api.Modules.Uploads.Commands;

public record UploadImageCommand(IFormFile File, Guid UserId) : IRequest<UploadResult>;
public record UploadResult(Guid UploadId, string Url, int Width, int Height);

public class UploadImageHandler(
    IStorageService storage,
    AppDbContext db,
    IConfiguration config) : IRequestHandler<UploadImageCommand, UploadResult>
{
    private static readonly HashSet<string> AllowedMimeTypes = ["image/jpeg", "image/png", "image/webp"];
    private static readonly byte[][] MagicBytes =
    [
        [0xFF, 0xD8, 0xFF],          // JPEG
        [0x89, 0x50, 0x4E, 0x47],    // PNG
        [0x52, 0x49, 0x46, 0x46],    // WEBP (RIFF)
    ];

    public async Task<UploadResult> Handle(UploadImageCommand req, CancellationToken ct)
    {
        if (req.File.Length > 5 * 1024 * 1024)
            throw new InvalidOperationException("File size exceeds 5MB limit");

        if (!AllowedMimeTypes.Contains(req.File.ContentType))
            throw new InvalidOperationException("Only JPEG, PNG, and WebP images are allowed");

        // Magic bytes validation
        await using var stream = req.File.OpenReadStream();
        var header = new byte[8];
        await stream.ReadAsync(header, ct);
        stream.Seek(0, SeekOrigin.Begin);

        var isValid = MagicBytes.Any(magic =>
            header.Take(magic.Length).SequenceEqual(magic));
        if (!isValid) throw new InvalidOperationException("Invalid file format");

        // Process image with ImageSharp
        using var image = await Image.LoadAsync(stream, ct);

        if (image.Width < 10 || image.Height < 10)
            throw new InvalidOperationException("Image must be at least 10x10 pixels");

        if (image.Width > 2000 || image.Height > 2000)
            image.Mutate(x => x.Resize(new ResizeOptions
            {
                Size = new Size(2000, 2000),
                Mode = ResizeMode.Max
            }));

        var processedStream = new MemoryStream();
        await image.SaveAsync(processedStream, new WebpEncoder { Quality = 85 }, ct);
        processedStream.Seek(0, SeekOrigin.Begin);

        var fileName = $"{Guid.NewGuid():N}.webp";
        var key = await storage.UploadAsync(processedStream, fileName, "image/webp", ct);
        var url = storage.GetPublicUrl(key);

        var upload = new Upload
        {
            UserId = req.UserId,
            OriginalUrl = url,
            ProcessedUrl = url,
            Width = image.Width,
            Height = image.Height,
            FileSize = processedStream.Length
        };
        await db.Uploads.AddAsync(upload, ct);
        await db.SaveChangesAsync(ct);

        return new UploadResult(upload.Id, url, image.Width, image.Height);
    }
}
```

- [ ] **Step 2: Upload endpoint**

```csharp
// backend/src/Pixelistan.Api/Modules/Uploads/UploadEndpoints.cs
using System.Security.Claims;
using MediatR;
using Pixelistan.Api.Modules.Uploads.Commands;

namespace Pixelistan.Api.Modules.Uploads;

public static class UploadEndpoints
{
    public static IEndpointRouteBuilder MapUploadEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/v1/uploads", async (IFormFile file, ClaimsPrincipal user, IMediator mediator, CancellationToken ct) =>
        {
            var userId = Guid.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var result = await mediator.Send(new UploadImageCommand(file, userId), ct);
            return Results.Ok(result);
        })
        .WithTags("Uploads")
        .RequireAuthorization()
        .RequireRateLimiting("upload")
        .DisableAntiforgery();

        return app;
    }
}
```

Add to `Program.cs`: `app.MapUploadEndpoints();`

- [ ] **Step 3: Commit**

```bash
cd /Users/cursed/Projects/Pixelistan
git add backend/src/Pixelistan.Api/Modules/Uploads/
git commit -m "feat: implement Uploads module with ImageSharp processing and magic bytes validation"
```

---

### Task 7: Users, Payments, and Admin modules

**Files:**
- Create: `backend/src/Pixelistan.Api/Modules/Users/UserEndpoints.cs`
- Create: `backend/src/Pixelistan.Api/Modules/Payments/PaymentEndpoints.cs`
- Create: `backend/src/Pixelistan.Api/Modules/Admin/AdminEndpoints.cs`

- [ ] **Step 1: Users module**

```csharp
// backend/src/Pixelistan.Api/Modules/Users/UserEndpoints.cs
using System.Security.Claims;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Pixelistan.Application.DTOs;
using Pixelistan.Application.Interfaces;
using Pixelistan.Domain.Enums;
using Pixelistan.Infrastructure.Persistence;

namespace Pixelistan.Api.Modules.Users;

public static class UserEndpoints
{
    public static IEndpointRouteBuilder MapUserEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/users").WithTags("Users").RequireAuthorization();

        group.MapGet("/me", async (ClaimsPrincipal user, IUserRepository users, CancellationToken ct) =>
        {
            var userId = Guid.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var u = await users.GetByIdAsync(userId, ct);
            if (u is null) return Results.NotFound();
            return Results.Ok(new UserDto(u.Id, u.Email, u.Username, u.Role.ToString(), u.CreatedAt));
        });

        group.MapGet("/me/pixels", async (ClaimsPrincipal user, IPixelBlockRepository blocks, CancellationToken ct) =>
        {
            var userId = Guid.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var pixelBlocks = await blocks.GetByOwnerAsync(userId, ct);
            var dtos = pixelBlocks.Select(b => new PixelBlockDto(b.Id, b.X, b.Y, b.Width, b.Height,
                b.Title, b.Url, b.ImageUrl, b.Status, "", b.PurchasePrice, b.Views, b.Clicks, b.CreatedAt));
            return Results.Ok(dtos);
        });

        return app;
    }
}
```

- [ ] **Step 2: Payments module**

```csharp
// backend/src/Pixelistan.Api/Modules/Payments/PaymentEndpoints.cs
using Microsoft.EntityFrameworkCore;
using Pixelistan.Infrastructure.Persistence;

namespace Pixelistan.Api.Modules.Payments;

public static class PaymentEndpoints
{
    public static IEndpointRouteBuilder MapPaymentEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/v1/payments/{id:guid}/status", async (Guid id, AppDbContext db, CancellationToken ct) =>
        {
            var payment = await db.Payments.FirstOrDefaultAsync(p => p.Id == id, ct);
            if (payment is null) return Results.NotFound();
            return Results.Ok(new { payment.Id, payment.Status, payment.Amount, payment.Provider });
        })
        .WithTags("Payments")
        .RequireAuthorization();

        return app;
    }
}
```

- [ ] **Step 3: Admin module**

```csharp
// backend/src/Pixelistan.Api/Modules/Admin/AdminEndpoints.cs
using Microsoft.EntityFrameworkCore;
using Pixelistan.Application.DTOs;
using Pixelistan.Application.Interfaces;
using Pixelistan.Domain.Enums;
using Pixelistan.Infrastructure.Persistence;

namespace Pixelistan.Api.Modules.Admin;

public static class AdminEndpoints
{
    public static IEndpointRouteBuilder MapAdminEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/admin").WithTags("Admin")
            .RequireAuthorization()
            .RequireAuthorization(policy => policy.RequireRole("Admin"));

        group.MapGet("/pixels", async (string? status, int page, int pageSize, IPixelBlockRepository blocks, CancellationToken ct) =>
        {
            var blockStatus = status switch
            {
                "pending" => PixelBlockStatus.PendingModeration,
                "active" => PixelBlockStatus.Active,
                "rejected" => PixelBlockStatus.Rejected,
                _ => PixelBlockStatus.PendingModeration
            };
            var result = await blocks.GetByStatusAsync(blockStatus, page > 0 ? page : 1, pageSize > 0 ? pageSize : 20, ct);
            return Results.Ok(result.Select(b => new PixelBlockDto(b.Id, b.X, b.Y, b.Width, b.Height,
                b.Title, b.Url, b.ImageUrl, b.Status, b.Owner?.Username ?? "", b.PurchasePrice, b.Views, b.Clicks, b.CreatedAt)));
        });

        group.MapPatch("/pixels/{id:guid}/moderate", async (Guid id, ModerateRequest req, AppDbContext db, ICacheService cache, CancellationToken ct) =>
        {
            var block = await db.PixelBlocks.FindAsync([id], ct);
            if (block is null) return Results.NotFound();
            block.Status = req.Action == "approve" ? PixelBlockStatus.Active : PixelBlockStatus.Rejected;
            block.UpdatedAt = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync(ct);
            await cache.RemoveByPatternAsync("canvas:viewport:*", ct);
            return Results.Ok(new { block.Id, block.Status });
        });

        group.MapPost("/users/{id:guid}/ban", async (Guid id, AppDbContext db, CancellationToken ct) =>
        {
            var user = await db.Users.FindAsync([id], ct);
            if (user is null) return Results.NotFound();
            user.IsBanned = true;
            await db.SaveChangesAsync(ct);
            return Results.Ok(new { user.Id, user.IsBanned });
        });

        group.MapGet("/stats", async (IPixelBlockRepository blocks, ICacheService cache, CancellationToken ct) =>
        {
            var cacheKey = "canvas:stats";
            var cached = await cache.GetAsync<StatsDto>(cacheKey, ct);
            if (cached is not null) return Results.Ok(cached);

            var totalBlocks = await blocks.GetTotalSoldAsync(ct);
            var totalPixels = await blocks.GetTotalPixelsSoldAsync(ct);
            var stats = new StatsDto(totalBlocks, totalPixels, 0, 0);
            await cache.SetAsync(cacheKey, stats, TimeSpan.FromSeconds(10), ct);
            return Results.Ok(stats);
        });

        return app;
    }
}

public record ModerateRequest(string Action);
```

- [ ] **Step 4: Wire all endpoints in Program.cs**

Replace the commented-out endpoint mappings in `Program.cs` with:

```csharp
// After app.MapHub<CanvasHub>("/hubs/canvas");
app.MapAuthEndpoints();
app.MapPixelEndpoints();
app.MapUploadEndpoints();
app.MapPaymentEndpoints();
app.MapUserEndpoints();
app.MapAdminEndpoints();
```

Add using statements at top of `Program.cs`:
```csharp
using Pixelistan.Api.Modules.Admin;
using Pixelistan.Api.Modules.Auth;
using Pixelistan.Api.Modules.Payments;
using Pixelistan.Api.Modules.Pixels;
using Pixelistan.Api.Modules.Uploads;
using Pixelistan.Api.Modules.Users;
```

- [ ] **Step 5: Full build verification**

```bash
cd /Users/cursed/Projects/Pixelistan/backend && dotnet build
```

Expected: `Build succeeded. 0 Error(s)`

Start backend with dev services running:
```bash
dotnet run --project src/Pixelistan.Api
```

Open `http://localhost:8080/swagger` — verify all endpoints are listed.

- [ ] **Step 6: Commit**

```bash
cd /Users/cursed/Projects/Pixelistan
git add backend/src/Pixelistan.Api/Modules/
git commit -m "feat: implement Users, Payments, Admin modules and wire all endpoints"
```

---

**Phase 2 Complete.** Full backend with JWT auth, 6 modules, rate limiting, SignalR, Redis caching, upload pipeline, and admin panel. Swagger at `/swagger` shows all endpoints.
