using System.Text;
using LauncherHero.Pro.Identity.Api;
using LauncherHero.Pro.Identity.Application;
using LauncherHero.Pro.Identity.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using LauncherHero.Pro.Identity.Infrastructure;
using LauncherHero.Pro.Identity.Infrastructure.Middleware;
using LauncherHero.Pro.Identity.Infrastructure.Services;
using LauncherHero.Pro.Shared.Infrastructure;
using LauncherHero.Pro.Shared.Infrastructure.Idempotency;
using LauncherHero.Pro.Shared.Infrastructure.Logging;
using LauncherHero.Pro.Shared.Infrastructure.Middleware;
using LauncherHero.Pro.Shared.Security;
using LauncherHero.Pro.WebAPI.Endpoints;
using LauncherHero.Pro.WebAPI.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using System.Text.Json;

var builder = WebApplication.CreateBuilder(args);

// ── Logging ──────────────────────────────────────────────────────────────────
builder.Host.AddProLogging();

// ── Swagger / OpenAPI ────────────────────────────────────────────────────────
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "LauncherHero Pro API",
        Version = "v1"
    });

    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        In = ParameterLocation.Header,
        Description = "Enter: Bearer {your JWT token}",
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        BearerFormat = "JWT",
        Scheme = "bearer"
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

// ── JWT Authentication (strict production settings) ──────────────────────────
var jwtSection = builder.Configuration.GetSection(JwtOptions.SectionName);
var jwtOptions = jwtSection.Get<JwtOptions>()!;

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(opts =>
    {
        opts.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtOptions.Issuer,
            ValidAudience = jwtOptions.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(jwtOptions.SecretKey)),
            ClockSkew = TimeSpan.Zero  // no tolerance — token expires exactly on time
        };

        opts.Events = new JwtBearerEvents
        {
            OnChallenge = ctx =>
            {
                ctx.HandleResponse();
                ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
                ctx.Response.ContentType = "application/problem+json";
                var body = """{"type":"https://tools.ietf.org/html/rfc7235#section-3.1","title":"Unauthorized","status":401}""";
                return ctx.Response.WriteAsync(body);
            }
        };
    });

// ── Authorization Policies ───────────────────────────────────────────────────
builder.Services.AddAuthorization(opts =>
{
    opts.AddPolicy(AppPolicies.RequireUser,
        p => p.RequireAuthenticatedUser().RequireRole(AppRoles.User, AppRoles.Admin));
    opts.AddPolicy(AppPolicies.RequireAdmin,
        p => p.RequireAuthenticatedUser().RequireRole(AppRoles.Admin));
});

builder.Services.AddProblemDetails();
builder.Services.AddHttpContextAccessor();

// ── Shared Infrastructure (Redis) ────────────────────────────────────────────
builder.Services.AddSharedInfrastructure(builder.Configuration);

// ── Rate Limiting ────────────────────────────────────────────────────────────
builder.Services.AddRedisRateLimiting(builder.Configuration);

// ── Modules ──────────────────────────────────────────────────────────────────
builder.Services.AddIdentityApplication();
builder.Services.AddIdentityInfrastructure(builder.Configuration);

var app = builder.Build();

app.UseMiddleware<CorrelationIdMiddleware>();
app.UseProRequestLogging();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "LauncherHero Pro v1"));
}

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseMiddleware<SessionValidationMiddleware>();
app.UseMiddleware<IdempotencyMiddleware>();
app.UseAuthorization();
app.UseRateLimiter();
app.UseExceptionHandler();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
    await db.Database.MigrateAsync();
}

app.MapIdentityModule();
app.MapTestEndpoints();

app.MapHealthChecks("/health", new HealthCheckOptions
{
    ResponseWriter = async (ctx, report) =>
    {
        ctx.Response.ContentType = "application/json";
        var result = JsonSerializer.Serialize(new
        {
            status  = report.Status.ToString(),
            checks  = report.Entries.Select(e => new
            {
                name    = e.Key,
                status  = e.Value.Status.ToString(),
                duration = e.Value.Duration.TotalMilliseconds
            })
        });
        await ctx.Response.WriteAsync(result);
    }
});

app.Run();
