using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Threading.RateLimiting;
using LOGAPI_CON.Data;
using LOGAPI_CON.Errors;
using LOGAPI_CON.Models;
using LOGAPI_CON.Notifications;
using LOGAPI_CON.Security;
using LOGAPI_CON.Services;
using LOGAPI_CON.Workflow;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);

// ---------------------------------------------------------------- MVC + contratos de error
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles;
    })
    .ConfigureApiBehaviorOptions(options =>
    {
        // 400 de validación de DTOs con el mismo formato que el resto de errores (+ "message" legible).
        options.InvalidModelStateResponseFactory = context =>
        {
            var problem = new ValidationProblemDetails(context.ModelState)
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Hay datos inválidos en la solicitud",
                Instance = context.HttpContext.Request.Path
            };

            var firstError = problem.Errors.SelectMany(entry => entry.Value).FirstOrDefault();
            problem.Extensions["errorCode"] = "request.validation_failed";
            problem.Extensions["message"] = firstError ?? problem.Title;
            RequestTrace.Enrich(problem.Extensions, context.HttpContext);

            return new BadRequestObjectResult(problem) { ContentTypes = { "application/problem+json" } };
        };
    });

builder.Services.AddProblemDetails(options =>
{
    options.CustomizeProblemDetails = context =>
    {
        // Un único folio en todas las respuestas de error (validación, 401/403, 404, 429 y excepciones).
        // traceId, correlationId y timestamp (si el GlobalExceptionHandler ya los puso, se conservan iguales).
        if (!context.ProblemDetails.Extensions.ContainsKey("correlationId"))
        {
            RequestTrace.Enrich(context.ProblemDetails.Extensions, context.HttpContext);
        }

        context.ProblemDetails.Extensions.TryAdd("message", context.ProblemDetails.Detail ?? context.ProblemDetails.Title);
    };
});
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

// Bitácora: cada línea lleva el ámbito de la petición (TraceId, método y ruta), con hora UTC.
builder.Services.Configure<Microsoft.Extensions.Logging.Console.SimpleConsoleFormatterOptions>(options =>
{
    options.IncludeScopes = true;
    options.UseUtcTimestamp = true;
    options.TimestampFormat = "yyyy-MM-dd HH:mm:ss.fff 'UTC' ";
});

// ---------------------------------------------------------------- CORS (SignalR requiere credenciales)
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
                      ?? ["http://localhost:4200", "https://construpac.com", "https://www.construpac.com"];

builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
    {
        policy.WithOrigins(allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials()
            .WithExposedHeaders(RequestTrace.HeaderName, RequestTrace.CorrelationHeaderName);
    });
});

// ---------------------------------------------------------------- Datos
// Auditoría transversal: el interceptor registra quién cambió qué y cuándo en cada SaveChanges.
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<AuditInterceptor>();
builder.Services.AddDbContext<AppDbContext>((services, options) =>
    // Sin EnableRetryOnFailure: es incompatible con las transacciones explícitas que usan los flujos de negocio.
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"))
        .AddInterceptors(services.GetRequiredService<AuditInterceptor>())
        .ConfigureWarnings(warnings => warnings.Ignore(RelationalEventId.PendingModelChangesWarning)));

builder.Services.AddOpenApi();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddMemoryCache();
builder.Services.AddHttpContextAccessor();
builder.Services.AddSignalR();

// ---------------------------------------------------------------- Servicios de dominio
builder.Services.AddScoped<ICurrentUser, CurrentUser>();
builder.Services.AddScoped<IUserScope, UserScope>(); // vista global (Administración, Dirección, IT) o por sucursal
builder.Services.AddScoped<LOGAPI_CON.Workflow.TaskAssignmentService>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<IBusinessClock, BusinessClock>(); // Zona de negocio: Business:TimeZone (America/Merida por defecto)
builder.Services.AddHttpClient<IMapsService, GoogleMapsService>(client => client.Timeout = TimeSpan.FromSeconds(15));
builder.Services.AddScoped<RoutePlanningService>();
// Zonas logísticas de Mérida y cargo "Fuera de Mérida" (Logistics:OutsideMerida, Logistics:PerifericoPolygon).
builder.Services.AddSingleton(services => MeridaZoning.FromConfiguration(services.GetRequiredService<IConfiguration>()));
builder.Services.AddScoped<OrderStatusService>();
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddScoped<LoadLifecycleService>();
builder.Services.AddScoped<OrderTransitionService>();
builder.Services.AddScoped<PartialDeliveryService>();
builder.Services.AddScoped<InventoryPostingService>();
builder.Services.AddScoped<SalesReservationService>();
builder.Services.AddScoped<PurchaseOrderService>();
builder.Services.AddScoped<WarehouseTransferService>();
builder.Services.AddScoped<PriceListService>();
builder.Services.AddScoped<TelemetryService>();
builder.Services.AddScoped<TicketService>();
builder.Services.AddScoped<SystemIncidentService>();
builder.Services.AddSingleton<IIncidentReporter, ScopedIncidentReporter>();
builder.Services.AddScoped<ErrorLogService>();
builder.Services.AddSingleton<IErrorLogWriter, ScopedErrorLogWriter>();
builder.Services.AddScoped<MaterialLifecycleService>();
builder.Services.AddScoped<SalesOrderService>();
builder.Services.AddScoped<SalesAnalyticsService>();
builder.Services.AddScoped<LogisticsBoardService>();
builder.Services.AddScoped<CustomerPortalService>();
builder.Services.AddScoped<LOGAPI_CON.Services.Imports.MaterialCatalogImportService>();
builder.Services.AddScoped<LOGAPI_CON.Services.Imports.PriceListImportService>();
builder.Services.AddScoped<SystemHealthService>();
builder.Services.AddSingleton<HubConnectionTracker>();
builder.Services.AddHttpClient(SystemHealthService.ProbeClientName, client => client.Timeout = TimeSpan.FromSeconds(5));
builder.Services.AddScoped<WorkflowService>();

builder.Services.AddScoped<IOrderRepository, SqlOrderRepository>();
builder.Services.AddScoped<IVehicleRepository, SqlVehicleRepository>();
builder.Services.AddScoped<IAuthUserRepository, SqlAuthUserRepository>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IPasswordResetSender, SmtpPasswordResetSender>();
builder.Services.AddScoped<PasswordResetService>();
builder.Services.AddSingleton<IPasswordHasher<AuthUser>, PasswordHasher<AuthUser>>();

builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Autenticación mediante token JWT."
    });

    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", document)] = new List<string>()
    });
});

// ---------------------------------------------------------------- Límite de intentos de login (fuerza bruta)
builder.Services.AddRateLimiter(options =>
{
    options.AddPolicy("login", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 10,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0
        }));

    // Recuperación de contraseña: 5 intentos cada 15 minutos por IP (solicitar, validar y confirmar).
    options.AddPolicy(LOGAPI_CON.Controllers.AuthController.PasswordResetRateLimit, context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 5,
            Window = TimeSpan.FromMinutes(15),
            QueueLimit = 0
        }));

    // Reportes de error del navegador: 30 por minuto por IP (evita inundar la bitácora técnica).
    options.AddPolicy(LOGAPI_CON.Controllers.DiagnosticsController.ClientErrorRateLimit, context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 30,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0
        }));

    // Portal público de clientes: 20 consultas por minuto por IP (impide adivinar celular + folio).
    options.AddPolicy(LOGAPI_CON.Controllers.PublicOrdersController.RateLimitPolicy, context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 20,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0
        }));

    options.OnRejected = async (context, cancellationToken) =>
    {
        context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;

        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
        {
            context.HttpContext.Response.Headers.RetryAfter = ((int)retryAfter.TotalSeconds).ToString();
        }

        await WriteProblemAsync(context.HttpContext, StatusCodes.Status429TooManyRequests, "auth.too_many_attempts",
            "Demasiados intentos", "Demasiados intentos de inicio de sesión. Espera un minuto e inténtalo de nuevo.");
    };
});

// ---------------------------------------------------------------- JWT
var issuer = builder.Configuration["Auth:Jwt:Issuer"];
var audience = builder.Configuration["Auth:Jwt:Audience"];
var signingKey = builder.Configuration["Auth:Jwt:SigningKey"];

if (string.IsNullOrWhiteSpace(issuer) || string.IsNullOrWhiteSpace(audience) || string.IsNullOrWhiteSpace(signingKey))
{
    throw new InvalidOperationException("Falta la configuracion de JWT en User secrets o en la configuracion de retorno.");
}

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidIssuer = issuer,
        ValidateAudience = true,
        ValidAudience = audience,
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey)),
        ValidateLifetime = true,
        ClockSkew = TimeSpan.FromSeconds(30),
        RoleClaimType = ClaimTypes.Role
    };

    options.Events = new JwtBearerEvents
    {
        // SignalR en WebSocket no puede enviar el header Authorization: el token viaja en el query string.
        OnMessageReceived = context =>
        {
            var accessToken = context.Request.Query["access_token"];

            if (!string.IsNullOrEmpty(accessToken) && context.HttpContext.Request.Path.StartsWithSegments(NotificationsHub.Path))
            {
                context.Token = accessToken;
            }

            return Task.CompletedTask;
        },

        // Un usuario desactivado o con rol cambiado pierde el acceso en ≤ 30 s, sin esperar a que expire el token.
        OnTokenValidated = async context =>
        {
            var userId = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier)
                       ?? context.Principal?.FindFirstValue(JwtRegisteredClaimNames.Sub);
            var tokenRole = context.Principal?.FindFirstValue(ClaimTypes.Role);

            if (string.IsNullOrWhiteSpace(userId))
            {
                context.Fail("Token sin identificador de usuario.");
                return;
            }

            var cache = context.HttpContext.RequestServices.GetRequiredService<IMemoryCache>();
            var state = await cache.GetOrCreateAsync($"auth-user-state:{userId}", async entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(30);
                var db = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();

                return await db.AuthUsers.AsNoTracking()
                    .Where(user => user.Id == userId)
                    .Select(user => new AuthUserState(user.IsActive, user.Role))
                    .FirstOrDefaultAsync(context.HttpContext.RequestAborted);
            });

            if (state is null || !state.IsActive)
            {
                context.Fail("La cuenta fue desactivada.");
                return;
            }

            if (!string.Equals(state.Role.Trim(), tokenRole, StringComparison.Ordinal))
            {
                context.Fail("El rol del usuario cambió; inicia sesión de nuevo.");
            }
        },

        OnChallenge = async context =>
        {
            context.HandleResponse();

            if (context.Response.HasStarted)
            {
                return;
            }

            var expired = context.AuthenticateFailure is SecurityTokenExpiredException;
            await WriteProblemAsync(context.HttpContext, StatusCodes.Status401Unauthorized,
                expired ? "auth.token_expired" : "auth.unauthorized",
                "No autenticado",
                expired
                    ? "Tu sesión expiró. Inicia sesión de nuevo."
                    : context.AuthenticateFailure?.Message is { Length: > 0 } reason && !reason.StartsWith("IDX", StringComparison.Ordinal)
                        ? reason
                        : "Debes iniciar sesión para continuar.");
        },

        OnForbidden = context => WriteProblemAsync(context.HttpContext, StatusCodes.Status403Forbidden,
            "auth.forbidden", "Acceso denegado", "Tu rol no tiene permiso para realizar esta acción.")
    };
});

// Políticas por módulo: una sola definición en AppPolicies (el frontend replica las listas en core/security/access.ts).
builder.Services.AddAuthorization(AppPolicies.Configure);

var app = builder.Build();

// Fallos fuera del pipeline HTTP (tareas en segundo plano, hilos propios): también quedan en bitácora.
{
    var crashLogger = app.Services.GetRequiredService<ILoggerFactory>().CreateLogger("LOGAPI_CON.UnhandledExceptions");
    TaskScheduler.UnobservedTaskException += (_, args) =>
    {
        crashLogger.LogError(args.Exception, "Excepción no observada en una tarea en segundo plano");
        args.SetObserved();
    };
    AppDomain.CurrentDomain.UnhandledException += (_, args) =>
        crashLogger.LogCritical(args.ExceptionObject as Exception,
            "Excepción no controlada fuera del pipeline HTTP (IsTerminating={IsTerminating})", args.IsTerminating);
}

// ---------------------------------------------------------------- Arranque: migraciones y usuario inicial
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var configuration = scope.ServiceProvider.GetRequiredService<IConfiguration>();
    var passwordHasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<AuthUser>>();
    var startupLogger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("Startup");

    try
    {
        // La API ya NO modifica el esquema al arrancar salvo que se habilite explícitamente
        // (Database:ApplyMigrationsOnStartup=true). Por defecto las migraciones se aplican a mano
        // (dotnet ef database update / script idempotente) y aquí solo se verifica que no falte ninguna.
        if (configuration.GetValue("Database:ApplyMigrationsOnStartup", false))
        {
            await db.Database.MigrateAsync();
        }
        else
        {
            var pending = (await db.Database.GetPendingMigrationsAsync()).ToList();

            if (pending.Count > 0)
            {
                throw new InvalidOperationException(
                    $"La base de datos tiene {pending.Count} migración(es) pendiente(s): {string.Join(", ", pending)}. " +
                    "Aplícalas con 'dotnet ef database update' (o el script de 'dotnet ef migrations script --idempotent') " +
                    "o define Database:ApplyMigrationsOnStartup=true para que la API las aplique al arrancar.");
            }
        }
        // El esquema completo lo administran las migraciones de EF; aquí solo se siembra el catálogo.
        await MaterialCatalogSeed.ApplyAsync(db, Path.Combine(app.Environment.ContentRootPath, "Database", "002_ImportMaterials.sql"));

        // Datos de demostración para Ventas (almacenes, materiales con existencia, clientes, proveedores y precios).
        // Idempotente; solo cuando se habilita explícitamente (appsettings.Development.json lo activa).
        if (configuration.GetValue("Database:SeedSampleData", false))
        {
            await SalesSampleDataSeed.ApplyAsync(db, DateTime.UtcNow);
            startupLogger.LogInformation("Datos iniciales de ventas verificados (Database:SeedSampleData).");
        }

        if (!await db.AuthUsers.AnyAsync())
        {
            var username = configuration["Auth:BootstrapUser:Username"];
            var password = configuration["Auth:BootstrapUser:Password"];

            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                throw new InvalidOperationException("Faltan las credenciales del usuario IT inicial.");
            }

            var bootstrapUser = new AuthUser
            {
                Id = Guid.NewGuid().ToString("N"),
                Username = username.Trim(),
                Role = AppRoles.IT,
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
            };

            bootstrapUser.PasswordHash = passwordHasher.HashPassword(bootstrapUser, password);
            db.AuthUsers.Add(bootstrapUser);
            await db.SaveChangesAsync();
        }
    }
    catch (Exception exception)
    {
        startupLogger.LogCritical(exception, "No se pudo inicializar la base de datos. La API no arrancará.");
        throw;
    }
}

// ---------------------------------------------------------------- Pipeline
// Primero: el ámbito de bitácora con TraceId debe envolver también al manejador de excepciones.
app.UseMiddleware<RequestTracingMiddleware>();
app.UseExceptionHandler();
app.UseStatusCodePages(); // 404/405 sin cuerpo → ProblemDetails

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwagger();
    app.UseSwaggerUI();
}
else
{
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.Use(async (context, next) =>
{
    var headers = context.Response.Headers;
    headers.XContentTypeOptions = "nosniff";
    headers.XFrameOptions = "DENY";
    headers["Referrer-Policy"] = "no-referrer";
    headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";

    if (!app.Environment.IsDevelopment())
    {
        headers.ContentSecurityPolicy = "default-src 'none'; frame-ancestors 'none'";
    }

    await next();
});

app.UseCors("Frontend");
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHub<NotificationsHub>(NotificationsHub.Path);

app.Run();

static Task WriteProblemAsync(HttpContext context, int status, string code, string title, string detail)
{
    if (context.Response.HasStarted)
    {
        return Task.CompletedTask;
    }

    context.Response.StatusCode = status;

    var problems = context.RequestServices.GetRequiredService<IProblemDetailsService>();

    return problems.WriteAsync(new ProblemDetailsContext
    {
        HttpContext = context,
        ProblemDetails = new ProblemDetails
        {
            Status = status,
            Title = title,
            Detail = detail,
            Instance = context.Request.Path,
            Extensions = { ["errorCode"] = code, ["message"] = detail }
        }
    }).AsTask();
}

internal sealed record AuthUserState(bool IsActive, string Role);