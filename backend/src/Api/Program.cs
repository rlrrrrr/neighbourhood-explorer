using System.Net;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.EntityFrameworkCore;
using NeighbourhoodExplorer.Api;
using NeighbourhoodExplorer.Api.Features.Accounts;
using NeighbourhoodExplorer.Api.Features.Chat;
using NeighbourhoodExplorer.Api.Features.Geography;
using NeighbourhoodExplorer.Api.Features.Matching;
using NeighbourhoodExplorer.Api.Features.Metrics;
using NeighbourhoodExplorer.Api.Features.PreferenceParsing;
using NeighbourhoodExplorer.Api.Features.Reviews;
using NeighbourhoodExplorer.Api.Features.Trending;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);

var aiOptions = AiOptions.FromConfiguration(builder.Configuration);
aiOptions.Validate();

builder.Services.AddSingleton(aiOptions);
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<AiAvailability>();
if (aiOptions.Enabled && aiOptions.UsesRemoteModel)
{
    builder.Services.AddHttpClient(
        "clef",
        client => ClefLlamaServerJudgmentModel.ConfigureHttpClient(client, aiOptions));
}
builder.Services.AddSingleton<IJudgmentModel>(services => !aiOptions.Enabled
    ? new DisabledJudgmentModel()
    : aiOptions.UsesRemoteModel
        ? new ClefLlamaServerJudgmentModel(
            services.GetRequiredService<IHttpClientFactory>().CreateClient("clef"),
            aiOptions)
        : new FakeJudgmentModel());
builder.Services.AddSingleton<ChatTurnPipeline>();
builder.Services.AddSingleton<SessionMemoryStore>();
builder.Services.AddSingleton<AiJobStore>();
builder.Services.AddSingleton<AiJobQueue>();
builder.Services.AddHostedService<AiJobWorker>();
if (aiOptions.Enabled && aiOptions.UsesRemoteModel)
{
    builder.Services.AddHostedService<AiWarmupService>();
}

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
    ?? ["http://localhost:5173"];

builder.Services.AddCors(options =>
    options.AddPolicy("frontend", policy => policy
        .WithOrigins(allowedOrigins)
        .AllowAnyHeader()
        .AllowAnyMethod()
        .AllowCredentials()));

var knownProxies = builder.Configuration["FORWARDED_HEADERS_KNOWN_PROXIES"];

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;

    foreach (var entry in (knownProxies ?? string.Empty).Split(
        ',',
        StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
    {
        if (!IPAddress.TryParse(entry, out var address))
        {
            throw new InvalidOperationException(
                $"FORWARDED_HEADERS_KNOWN_PROXIES contient une adresse IP invalide : {entry}");
        }

        options.KnownProxies.Add(address);
    }
});

builder.Services.AddResponseCompression(options =>
{
    options.EnableForHttps = true;
    options.MimeTypes = ResponseCompressionDefaults.MimeTypes.Concat(["application/geo+json"]);
});

var databaseConnectionString = builder.Configuration["DATABASE_CONNECTION_STRING"];
if (string.IsNullOrWhiteSpace(databaseConnectionString))
{
    databaseConnectionString = null;
}

builder.Services.AddSingleton(_ => new DatabaseConnection(
    databaseConnectionString is null
        ? null
        : new NpgsqlDataSourceBuilder(databaseConnectionString).Build()));

if (databaseConnectionString is not null)
{
    builder.Services.AddDbContext<AccountsDbContext>(options =>
        options.UseNpgsql(databaseConnectionString));

    builder.Services
        .AddIdentity<ApplicationUser, IdentityRole>(options =>
        {
            options.Password.RequiredLength = 12;
            options.Password.RequireDigit = false;
            options.Password.RequireLowercase = false;
            options.Password.RequireUppercase = false;
            options.Password.RequireNonAlphanumeric = false;

            options.Lockout.MaxFailedAccessAttempts = 5;
            options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            options.Lockout.AllowedForNewUsers = true;

            options.User.RequireUniqueEmail = true;
            options.SignIn.RequireConfirmedEmail = true;
        })
        .AddEntityFrameworkStores<AccountsDbContext>()
        .AddDefaultTokenProviders()
        .AddPasswordValidator<CommonPasswordValidator>();

    builder.Services.ConfigureApplicationCookie(options =>
    {
        options.Cookie.Name = "ne.session";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
            ? CookieSecurePolicy.None
            : CookieSecurePolicy.SameAsRequest;
        options.ExpireTimeSpan = TimeSpan.FromDays(14);
        options.SlidingExpiration = true;

        options.Events.OnRedirectToLogin = async context =>
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsJsonAsync(new ApiError("not_authenticated", []));
        };

        options.Events.OnRedirectToAccessDenied = async context =>
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            await context.Response.WriteAsJsonAsync(new ApiError("not_authenticated", []));
        };
    });

    builder.Services.AddAntiforgery(options =>
    {
        options.HeaderName = "X-CSRF-TOKEN";
        options.Cookie.Name = "ne.csrf";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
            ? CookieSecurePolicy.None
            : CookieSecurePolicy.SameAsRequest;
    });

    builder.Services.AddRateLimiter(options =>
    {
        options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
        options.AddPolicy("auth", context => RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
            }));

        options.OnRejected = async (context, cancellationToken) =>
        {
            context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
            await context.HttpContext.Response.WriteAsJsonAsync(
                new ApiError("rate_limited", []),
                cancellationToken);
        };
    });

    builder.Services.AddAuthorization();
    builder.Services.AddSingleton<AdminAccounts>();
    builder.Services.AddScoped<AccountEmailDelivery>();
    builder.Services.AddScoped<IEmailSender, FakeEmailSender>();
    builder.Services.AddSingleton<ITargetCatalog, AdminAreaTargetCatalog>();
    builder.Services.AddScoped<AntiforgeryFilter>();
}

var app = builder.Build();

app.UseForwardedHeaders();
app.Use(async (context, next) =>
{
    context.Response.Headers.XContentTypeOptions = "nosniff";
    context.Response.Headers.XFrameOptions = "DENY";
    context.Response.Headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
    await next();
});
app.UseResponseCompression();

if (databaseConnectionString is not null)
{
    const int maximumAttempts = 3;
    for (var attempt = 1; ; attempt++)
    {
        try
        {
            using var migrationScope = app.Services.CreateScope();
            await migrationScope.ServiceProvider
                .GetRequiredService<AccountsDbContext>()
                .Database.MigrateAsync();

            await AdminRoleBootstrapper.ApplyAsync(app.Services, builder.Configuration);
            break;
        }
        catch (Exception exception) when (exception is TimeoutException or NpgsqlException { IsTransient: true })
        {
            if (attempt >= maximumAttempts)
            {
                app.Logger.LogError(
                    exception,
                    "Base de données injoignable au démarrage après {Attempts} tentatives : migrations et rôles non appliqués.",
                    maximumAttempts);
                break;
            }

            app.Logger.LogWarning(
                exception,
                "Base de données injoignable au démarrage (tentative {Attempt}/{Attempts}) : nouvelle tentative dans 2 s.",
                attempt,
                maximumAttempts);
            await Task.Delay(TimeSpan.FromSeconds(2));
        }
    }
}

app.UseCors("frontend");

app.UseExceptionHandler(errorApp => errorApp.Run(async context =>
{
    var exception = context.Features.Get<IExceptionHandlerFeature>()?.Error;
    var databaseUnavailable = exception is TimeoutException
        || exception is NpgsqlException { IsTransient: true };

    await Results.Problem(
        statusCode: databaseUnavailable
            ? StatusCodes.Status503ServiceUnavailable
            : StatusCodes.Status500InternalServerError,
        title: databaseUnavailable ? "Service indisponible" : "Erreur interne",
        detail: databaseUnavailable
            ? "La base de données n'est pas joignable."
            : "Une erreur interne est survenue.",
        extensions: new Dictionary<string, object?>
        {
            ["code"] = databaseUnavailable ? "database_unavailable" : "internal_error",
        }).ExecuteAsync(context);
}));

if (databaseConnectionString is not null)
{
    app.UseRateLimiter();
    app.UseAuthentication();
    app.UseAuthorization();
}

app.MapGet("/api/v1/health", async (
    DatabaseConnection databaseConnection,
    IConfiguration configuration,
    AiOptions configuredAi,
    AiAvailability availability,
    ILogger<Program> logger,
    CancellationToken cancellationToken) =>
{
    var database = "unavailable";
    var dataSource = databaseConnection.DataSource;
    if (dataSource is not null)
    {
        try
        {
            await using var command = dataSource.CreateCommand("SELECT 1");
            await command.ExecuteScalarAsync(cancellationToken);
            database = "ok";
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Database readiness probe failed");
        }
    }

    var ai = configuredAi.Enabled ? availability.Status : "disabled";
    var configuredDataVersion = configuration["DATA_VERSION"];
    var dataVersion = string.IsNullOrWhiteSpace(configuredDataVersion) ? null : configuredDataVersion;

    return Results.Ok(new HealthResponse(database, dataVersion, ai));
});

app.MapMetricsEndpoints();
app.MapGeographyEndpoints();
app.MapMatchingEndpoints();
app.MapChatEndpoints();

if (databaseConnectionString is not null)
{
    app.MapAccountsEndpoints();
    app.MapReviewsEndpoints();
    app.MapTrendingEndpoints();
}

app.Run();

public partial class Program;
