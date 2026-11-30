using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Threading.RateLimiting;
using Digipac.Data;
using Digipac.Errors;
using Digipac.Models;
using Digipac.Notifications;
using Digipac.Security;
using Digipac.Services;
using Digipac.Workflow;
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

// Desarrollo con `dotnet run`: las claves SMTP_* del .env de la raíz completan Email:Smtp (solo los valores vacíos).
string[] smtpFromDotEnv = [];
if (builder.Environment.IsDevelopment() && !builder.Configuration.GetValue("Email:Smtp:IgnoreDotEnv", false)
    && DotEnvSmtp.Find(builder.Environment.ContentRootPath) is { } dotEnvPath)
{
    var smtpValues = DotEnvSmtp.Values(File.ReadLines(dotEnvPath), builder.Configuration);
    if (smtpValues.Count > 0)
    {
        builder.Configuration.AddInMemoryCollection(smtpValues);
        smtpFromDotEnv = [.. smtpValues.Keys];
    }
}

// ---- MVC y formato de errores
builder.Services.AddControllers(options => options.Filters.Add<ReadOnlyRoleFilter>())
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles;
    })
    .ConfigureApiBehaviorOptions(options =>
    {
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
        if (!context.ProblemDetails.Extensions.ContainsKey("correlationId"))
        {
            RequestTrace.Enrich(context.ProblemDetails.Extensions, context.HttpContext);
        }

        context.ProblemDetails.Extensions.TryAdd("message", context.ProblemDetails.Detail ?? context.ProblemDetails.Title);
    };
});
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

builder.Services.Configure<Microsoft.Extensions.Logging.Console.SimpleConsoleFormatterOptions>(options =>
{
    options.IncludeScopes = true;
    options.UseUtcTimestamp = true;
    options.TimestampFormat = "yyyy-MM-dd HH:mm:ss.fff 'UTC' ";
});

// ---- CORS (SignalR requiere credenciales)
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
            // Content-Disposition: nombre de los PDF, XML y Excel descargados (CFDI, ticket, reporte fiscal).
            .WithExposedHeaders(RequestTrace.HeaderName, RequestTrace.CorrelationHeaderName, "Content-Disposition");
    });
});

// ---- Datos
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<AuditInterceptor>();
builder.Services.AddDbContext<AppDbContext>((services, options) =>
    // Sin EnableRetryOnFailure: es incompatible con las transacciones explícitas de los flujos de negocio.
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"))
        .AddInterceptors(services.GetRequiredService<AuditInterceptor>())
        .ConfigureWarnings(warnings => warnings.Ignore(RelationalEventId.PendingModelChangesWarning)));

builder.Services.AddOpenApi();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddMemoryCache();
builder.Services.AddHttpContextAccessor();
builder.Services.AddSignalR();

// ---- Servicios de dominio
builder.Services.AddScoped<ICurrentUser, CurrentUser>();
builder.Services.AddScoped<IUserScope, UserScope>();
builder.Services.AddScoped<Digipac.Workflow.TaskAssignmentService>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<IBusinessClock, BusinessClock>();
builder.Services.AddHttpClient<IMapsService, GoogleMapsService>(client => client.Timeout = TimeSpan.FromSeconds(15));
builder.Services.AddScoped<RoutePlanningService>();
builder.Services.AddScoped<ConsolidationService>();
builder.Services.AddScoped<LoadAssignmentService>();
builder.Services.AddScoped<ExtraordinaryRouteService>();
builder.Services.AddSingleton<IEvidenceStorage, FileSystemEvidenceStorage>();
builder.Services.AddScoped<DeliveryEvidenceService>();
builder.Services.AddScoped<LogisticsIncidentService>();
builder.Services.AddScoped<LoadReturnService>();
builder.Services.AddSingleton(services => MeridaZoning.FromConfiguration(services.GetRequiredService<IConfiguration>()));
builder.Services.AddScoped<OrderStatusService>();
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddScoped<LoadLifecycleService>();
builder.Services.AddScoped<OrderTransitionService>();
builder.Services.AddScoped<PartialDeliveryService>();
builder.Services.AddScoped<InventoryPostingService>();
builder.Services.AddScoped<SalesReservationService>();
builder.Services.AddScoped<PurchaseOrderService>();
builder.Services.AddScoped<SupplierService>();
builder.Services.AddScoped<Digipac.Services.Accounting.PayablesService>();
builder.Services.AddScoped<Digipac.Services.Accounting.TreasuryService>();
builder.Services.AddScoped<Digipac.Services.Accounting.ExpenseService>();
builder.Services.AddScoped<Digipac.Services.Accounting.CashShiftService>();
builder.Services.AddScoped<Digipac.Services.Accounting.SupplierReturnService>();
builder.Services.AddSingleton<Digipac.Services.Accounting.IExpenseFileStore, Digipac.Services.Accounting.AppDataExpenseFileStore>();
builder.Services.AddScoped<WarehouseTransferService>();
builder.Services.AddScoped<MaterialHoldService>();
builder.Services.AddScoped<DepartmentSupplyService>();
builder.Services.AddScoped<InventoryAuditOrderService>();
builder.Services.AddScoped<InventoryFindingService>();
builder.Services.AddScoped<Digipac.Services.Imports.BranchImportService>();
builder.Services.AddScoped<Digipac.Services.Imports.StockImportService>();
builder.Services.AddScoped<PriceListService>();
builder.Services.AddScoped<TelemetryService>();
builder.Services.AddScoped<TicketService>();
builder.Services.AddScoped<SystemIncidentService>();
builder.Services.AddSingleton<IIncidentReporter, ScopedIncidentReporter>();
builder.Services.AddScoped<ErrorLogService>();
builder.Services.AddSingleton<IErrorLogWriter, ScopedErrorLogWriter>();
builder.Services.AddScoped<MaterialLifecycleService>();
builder.Services.AddScoped<SalesOrderService>();
builder.Services.AddScoped<DemoScenarioSeeder>();

// ---- Contabilidad, facturación CFDI 4.0, CxC y crédito
builder.Services.AddSingleton(services => Digipac.Services.Accounting.CompanyFiscalProfile.FromConfiguration(services.GetRequiredService<IConfiguration>()));
builder.Services.AddSingleton(services => Digipac.Services.Accounting.CreditPolicy.FromConfiguration(services.GetRequiredService<IConfiguration>()));
var pacSettings = Digipac.Services.Accounting.PacSettings.FromConfiguration(builder.Configuration);
pacSettings.EnsureUsable();
builder.Services.AddSingleton(pacSettings);
if (pacSettings.SandboxMode)
{
    builder.Services.AddSingleton<Digipac.Services.Accounting.IFacturacionPacService, Digipac.Services.Accounting.SandboxPacService>();
}
else
{
    builder.Services.AddHttpClient<Digipac.Services.Accounting.IFacturacionPacService, Digipac.Services.Accounting.RestPacService>(
        client => Digipac.Services.Accounting.RestPacService.Configure(client, pacSettings));
}

// Sin consulta automática al buró: la evaluación usa el historial crediticio que entrega el cliente (PDF opcional en App_Data).
builder.Services.AddSingleton<Digipac.Services.Accounting.ICreditHistoryFileStore, Digipac.Services.Accounting.AppDataCreditHistoryFileStore>();
builder.Services.AddScoped<Digipac.Services.Accounting.CreditHistoryService>();
builder.Services.AddSingleton<Digipac.Services.Accounting.IPaymentGatewayService, Digipac.Services.Accounting.SandboxPaymentGatewayService>();
builder.Services.AddScoped<Digipac.Services.Accounting.AccountingPostingService>();
builder.Services.AddScoped<Digipac.Services.Accounting.CashRegisterService>();
builder.Services.AddScoped<Digipac.Services.Accounting.ReceivablesService>();
builder.Services.AddScoped<Digipac.Services.Accounting.CreditEvaluationService>();
builder.Services.AddScoped<Digipac.Services.Accounting.CfdiService>();
builder.Services.AddScoped<Digipac.Services.Accounting.SalesAccountingService>();
builder.Services.AddScoped<Digipac.Services.Accounting.FiscalCustomerService>();
builder.Services.AddScoped<Digipac.Services.Accounting.AccountingReportService>();
builder.Services.AddScoped<Digipac.Services.Commercial.QuoteService>();
builder.Services.AddScoped<Digipac.Services.Commercial.CustomerDirectoryService>();
builder.Services.AddScoped<Digipac.Services.Commercial.CustomerCreditService>();
builder.Services.AddScoped<Digipac.Services.Commercial.CustomerOnboardingService>();
builder.Services.AddScoped<Digipac.Services.Commercial.CustomerImportService>();
builder.Services.AddScoped<Digipac.Services.Commercial.MaterialBulkService>();
builder.Services.AddScoped<Digipac.Services.Commercial.InventoryAuditService>();
builder.Services.AddScoped<Digipac.Services.Commercial.OfficeSupplyService>();
builder.Services.AddScoped<Digipac.Services.Accounting.SalesReturnService>();
builder.Services.AddScoped<Digipac.Services.Accounting.BankReconciliationService>();
builder.Services.AddScoped<Digipac.Services.Accounting.BureauConsentService>();
builder.Services.AddScoped<Digipac.Services.BranchService>();
builder.Services.AddHostedService<Digipac.Services.Accounting.CfdiStampingWorker>();
builder.Services.AddHostedService<SupplyReplenishmentWorker>();
builder.Services.AddHostedService<AuditReminderWorker>();
builder.Services.AddScoped<SalesAnalyticsService>();
builder.Services.AddScoped<Digipac.Services.Reports.ExecutiveReportService>();
builder.Services.AddScoped<Digipac.Services.Reports.PurchasingTreasuryReportService>();
builder.Services.AddScoped<LogisticsBoardService>();
builder.Services.AddScoped<CustomerPortalService>();
builder.Services.AddScoped<Digipac.Services.Imports.MaterialCatalogImportService>();
builder.Services.AddScoped<Digipac.Services.Imports.PriceListImportService>();
builder.Services.AddScoped<SystemHealthService>();
builder.Services.AddSingleton<HubConnectionTracker>();
builder.Services.AddHttpClient(SystemHealthService.ProbeClientName, client => client.Timeout = TimeSpan.FromSeconds(5));
builder.Services.AddScoped<WorkflowService>();

builder.Services.AddScoped<IOrderRepository, SqlOrderRepository>();
builder.Services.AddScoped<IVehicleRepository, SqlVehicleRepository>();
builder.Services.AddScoped<IAuthUserRepository, SqlAuthUserRepository>();
builder.Services.AddScoped<IAuthService, AuthService>();
// Sesión (renovación silenciosa, límite de jornada) y reloj checador: Auth:Session:* y TimeClock:* (ver SessionPolicy).
builder.Services.AddSingleton(Digipac.Services.Sessions.SessionPolicy.From(builder.Configuration));
builder.Services.AddScoped<Digipac.Services.Sessions.TimeClockService>();
builder.Services.AddScoped<Digipac.Services.Sessions.TimeClockInsightsService>();
builder.Services.AddScoped<Digipac.Services.Sessions.UserSessionService>();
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

// ---- Proxy reverso: IP real del cliente desde X-Forwarded-For (solo de proxies de confianza)
builder.Services.Configure<Microsoft.AspNetCore.Builder.ForwardedHeadersOptions>(options =>
    ForwardedHeadersSetup.Configure(options, builder.Configuration));

// ---- Límites de peticiones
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

    options.AddPolicy(Digipac.Controllers.AuthController.PasswordResetRateLimit, context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 5,
            Window = TimeSpan.FromMinutes(15),
            QueueLimit = 0
        }));

    options.AddPolicy(Digipac.Controllers.DiagnosticsController.ClientErrorRateLimit, context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 30,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0
        }));

    // Portal público: limitado por IP para que no se pueda adivinar celular + folio.
    options.AddPolicy(Digipac.Controllers.PublicOrdersController.RateLimitPolicy, context => RateLimitPartition.GetFixedWindowLimiter(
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

// ---- JWT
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
        // SignalR por WebSocket no puede mandar el header Authorization; el token llega en el query string.
        OnMessageReceived = context =>
        {
            var accessToken = context.Request.Query["access_token"];

            if (!string.IsNullOrEmpty(accessToken) && context.HttpContext.Request.Path.StartsWithSegments(NotificationsHub.Path))
            {
                context.Token = accessToken;
            }

            return Task.CompletedTask;
        },

        // Revalida estado y rol contra la base (caché de 30 s): una cuenta desactivada o con rol cambiado pierde el acceso sin esperar a que expire el token.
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

builder.Services.AddAuthorization(AppPolicies.Configure);

var app = builder.Build();

// Recuperación de contraseña: deja claro en la bitácora cómo se entregan los enlaces (sin fallos silenciosos).
using (var startupScope = app.Services.CreateScope())
{
    if (startupScope.ServiceProvider.GetRequiredService<IPasswordResetSender>() is SmtpPasswordResetSender mailer)
    {
        if (smtpFromDotEnv.Length > 0)
        {
            app.Logger.LogInformation("SMTP tomado del archivo .env (solo nombres de clave): {Keys}", string.Join(", ", smtpFromDotEnv));
        }

        var mail = mailer.Settings;
        if (mail.HasHost && mail.Problems.Count > 0)
        {
            app.Logger.LogError("Correo de restablecimiento de contraseña: {Mode}", mailer.DeliveryMode);
        }
        else if (!mail.HasHost)
        {
            app.Logger.LogWarning("Correo de restablecimiento de contraseña: {Mode}. {Problems}", mailer.DeliveryMode, string.Join(" ", mail.Problems));
        }
        else
        {
            app.Logger.LogInformation("Correo de restablecimiento de contraseña: {Mode}", mailer.DeliveryMode);
        }
    }
}

{
    var crashLogger = app.Services.GetRequiredService<ILoggerFactory>().CreateLogger("Digipac.UnhandledExceptions");
    TaskScheduler.UnobservedTaskException += (_, args) =>
    {
        crashLogger.LogError(args.Exception, "Excepción no observada en una tarea en segundo plano");
        args.SetObserved();
    };
    AppDomain.CurrentDomain.UnhandledException += (_, args) =>
        crashLogger.LogCritical(args.ExceptionObject as Exception,
            "Excepción no controlada fuera del pipeline HTTP (IsTerminating={IsTerminating})", args.IsTerminating);
}

// ---- Arranque: migraciones y datos iniciales
try
{
    await DatabaseInitializer.InitializeAsync(app.Services, app.Environment.ContentRootPath, app.Lifetime.ApplicationStopping);
}
catch (Exception exception)
{
    app.Services.GetRequiredService<ILoggerFactory>().CreateLogger("Digipac.Startup")
        .LogCritical(exception, "No se pudo inicializar la base de datos. La API no arrancará.");
    throw;
}

// ---- Pipeline
// ForwardedHeaders antes que todo: la bitácora, la auditoría y los límites por IP deben ver la IP real del cliente.
app.UseForwardedHeaders();
// RequestTracing va justo después: su ámbito de bitácora debe envolver también al manejador de excepciones.
app.UseMiddleware<RequestTracingMiddleware>();
app.UseExceptionHandler();
app.UseStatusCodePages();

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