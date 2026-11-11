using System.Diagnostics;
using System.Net;
using System.Text.Json;
using LOGAPI_CON.DTOs;
using LOGAPI_CON.Errors;
using LOGAPI_CON.Models;
using LOGAPI_CON.Notifications;
using LOGAPI_CON.Security;
using LOGAPI_CON.Services;
using LOGAPI_CON.Tests.TestSupport;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting.Internal;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace LOGAPI_CON.Tests;

/// <summary>Mesa de ayuda: folio, visibilidad, permisos, asignación y flujo de estatus.</summary>
public sealed class TicketServiceTests : IDisposable
{
    private readonly TestHarness _harness = new(AppRoles.IT, "it-1");
    private readonly TicketService _tickets;

    public TicketServiceTests()
    {
        _tickets = new TicketService(_harness.Db, _harness.User, _harness.Clock, NullLogger<TicketService>.Instance);
        _harness.Db.AuthUsers.AddRange(
            new AuthUser { Id = "it-1", Username = "soporte", Role = AppRoles.IT, PasswordHash = "x" },
            new AuthUser { Id = "admin-1", Username = "admin", Role = AppRoles.Administrator, PasswordHash = "x" },
            new AuthUser { Id = "sales-1", Username = "ventas", Role = AppRoles.Sales, PasswordHash = "x" },
            new AuthUser { Id = "it-off", Username = "exsoporte", Role = AppRoles.IT, PasswordHash = "x", IsActive = false });
        _harness.Db.SaveChanges();
    }

    public void Dispose() => _harness.Dispose();

    private Task<TicketResponse> CreateAsync(string title = "Impresora sin conexión", TicketPriority? priority = null) =>
        _tickets.CreateAsync(new CreateTicketRequest
        {
            Title = title,
            Description = "La impresora de la sucursal no imprime remisiones.",
            Priority = priority,
            Category = "printing",
        }, TestHarness.Ct);

    [Fact]
    public async Task Create_assigns_code_defaults_and_reporter()
    {
        var ticket = await CreateAsync();

        Assert.Equal("TK-000001", ticket.TicketCode);
        Assert.Equal(TicketStatus.New, ticket.Status);
        Assert.Equal(TicketPriority.Medium, ticket.Priority);
        Assert.Equal(TicketCategories.Printing, ticket.Category); // se normaliza sin importar mayúsculas
        Assert.Equal("it-1", ticket.ReportedByUserId);
        Assert.Equal("soporte", ticket.ReportedByUsername);
        Assert.Equal(TestHarness.NowUtc, ticket.CreatedAtUtc);
        Assert.Null(ticket.ResolvedAtUtc);
    }

    [Fact]
    public async Task Create_rejects_undefined_numeric_priority()
    {
        // El JSON acepta números; 9 no es una prioridad válida.
        await Assert.ThrowsAsync<BadRequestException>(() => CreateAsync(priority: (TicketPriority)9));
    }

    [Fact]
    public void Enums_keep_the_contract_values()
    {
        Assert.Equal([1, 2, 3, 4], Enum.GetValues<TicketPriority>().Select(value => (int)value).ToArray());
        Assert.Equal(["Low", "Medium", "High", "Critical"], Enum.GetNames<TicketPriority>());
        // Los valores guardados nunca cambian; Diagnóstico se agregó al final (5) para no reescribir datos.
        Assert.Equal([1, 2, 3, 4, 5], Enum.GetValues<TicketStatus>().Select(value => (int)value).ToArray());
        Assert.Equal(["New", "InProgress", "Resolved", "Closed", "Diagnosis"], Enum.GetNames<TicketStatus>());
    }

    [Theory]
    [InlineData("\"Critical\"", TicketPriority.Critical)]
    [InlineData("\"high\"", TicketPriority.High)]   // sin importar mayúsculas
    [InlineData("1", TicketPriority.Low)]             // también por número
    public void Priority_json_accepts_name_or_number(string json, TicketPriority expected)
    {
        Assert.Equal(expected, JsonSerializer.Deserialize<TicketPriority>(json));
    }

    [Fact]
    public void Status_serializes_by_name()
    {
        Assert.Equal("\"InProgress\"", JsonSerializer.Serialize(TicketStatus.InProgress));
    }

    [Fact]
    public async Task List_filters_by_status_and_priority()
    {
        await CreateAsync("Monitor parpadea", TicketPriority.Low);
        var critical = await CreateAsync("Servidor caído", TicketPriority.Critical);
        await _tickets.AdvanceAsync(critical.Id, null, TestHarness.Ct);
        await _tickets.AdvanceAsync(critical.Id, null, TestHarness.Ct);

        var inProgress = await _tickets.ListAsync(TicketStatus.InProgress, null, null, null, null, TestHarness.Ct);
        Assert.Equal("Servidor caído", Assert.Single(inProgress.Items).Title);

        var low = await _tickets.ListAsync(null, TicketPriority.Low, null, null, null, TestHarness.Ct);
        Assert.Equal("Monitor parpadea", Assert.Single(low.Items).Title);

        await Assert.ThrowsAsync<BadRequestException>(() =>
            _tickets.ListAsync((TicketStatus)0, null, null, null, null, TestHarness.Ct));
    }

    [Fact]
    public async Task Regular_users_only_see_their_own_tickets_support_sees_all()
    {
        await CreateAsync("Ticket de IT");
        _harness.ActAs(AppRoles.Sales, "sales-1");
        await CreateAsync("Ticket de ventas", TicketPriority.Critical);

        var own = await _tickets.ListAsync(null, null, null, null, null, TestHarness.Ct);
        Assert.Single(own.Items);
        Assert.Equal("Ticket de ventas", own.Items[0].Title);

        _harness.ActAs(AppRoles.Administrator, "admin-1");
        var all = await _tickets.ListAsync(null, null, null, null, null, TestHarness.Ct);
        Assert.Equal(2, all.Items.Count);
        Assert.Equal(2, all.Summary.New);
        Assert.Equal(1, all.Summary.OpenCritical);
        Assert.Equal(2, all.Summary.Unassigned);
    }

    [Fact]
    public async Task Regular_users_cannot_assign_or_change_status()
    {
        var ticket = await CreateAsync();
        _harness.ActAs(AppRoles.Sales, "sales-1");

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            _tickets.AssignAsync(ticket.Id, new AssignTicketRequest { AssignedToUserId = "it-1" }, TestHarness.Ct));
        await Assert.ThrowsAsync<ForbiddenException>(() =>
            _tickets.AdvanceAsync(ticket.Id, null, TestHarness.Ct));
    }

    [Theory]
    [InlineData("sales-1")]  // no es personal de soporte
    [InlineData("it-off")]   // desactivado
    public async Task Assign_rejects_users_outside_active_support(string assigneeId)
    {
        var ticket = await CreateAsync();

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _tickets.AssignAsync(ticket.Id, new AssignTicketRequest { AssignedToUserId = assigneeId }, TestHarness.Ct));
    }

    [Fact]
    public async Task Assign_to_support_user_and_unassign()
    {
        var ticket = await CreateAsync();

        var assigned = await _tickets.AssignAsync(ticket.Id, new AssignTicketRequest { AssignedToUserId = "admin-1" }, TestHarness.Ct);
        Assert.Equal("admin-1", assigned.AssignedToUserId);
        Assert.Equal("admin", assigned.AssignedToUsername);

        var cleared = await _tickets.AssignAsync(ticket.Id, new AssignTicketRequest { AssignedToUserId = null }, TestHarness.Ct);
        Assert.Null(cleared.AssignedToUserId);
    }

    [Fact]
    public async Task Tickets_advance_strictly_stage_by_stage_until_archived()
    {
        var ticket = await CreateAsync();

        // Sin saltos ni retrocesos: de Nuevo solo se pasa a Diagnóstico.
        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _tickets.UpdateStatusAsync(ticket.Id, new UpdateTicketStatusRequest { Status = TicketStatus.InProgress }, TestHarness.Ct));
        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _tickets.UpdateStatusAsync(ticket.Id, new UpdateTicketStatusRequest { Status = TicketStatus.Closed, Notes = "x" }, TestHarness.Ct));

        var diagnosis = await _tickets.AdvanceAsync(ticket.Id, null, TestHarness.Ct);
        Assert.Equal(TicketStatus.Diagnosis, diagnosis.Status);
        Assert.Equal("it-1", diagnosis.AssignedToUserId); // quien lo toma queda como responsable

        var attending = await _tickets.AdvanceAsync(ticket.Id, null, TestHarness.Ct);
        Assert.Equal(TicketStatus.InProgress, attending.Status);

        // Para pasar a validación hay que describir la solución.
        await Assert.ThrowsAsync<BadRequestException>(() => _tickets.AdvanceAsync(ticket.Id, null, TestHarness.Ct));
        var validation = await _tickets.AdvanceAsync(ticket.Id, "Se reinstaló el controlador.", TestHarness.Ct);
        Assert.Equal(TicketStatus.Resolved, validation.Status);
        Assert.Equal(TestHarness.NowUtc, validation.ResolvedAtUtc);
        Assert.Equal("Se reinstaló el controlador.", validation.ResolutionNotes);

        var archived = await _tickets.AdvanceAsync(ticket.Id, null, TestHarness.Ct);
        Assert.Equal(TicketStatus.Closed, archived.Status);
        Assert.Equal("Se reinstaló el controlador.", archived.ResolutionNotes);

        await Assert.ThrowsAsync<BusinessRuleException>(() => _tickets.AdvanceAsync(ticket.Id, null, TestHarness.Ct));
        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _tickets.UpdateStatusAsync(ticket.Id, new UpdateTicketStatusRequest { Status = TicketStatus.InProgress }, TestHarness.Ct));
    }

    [Fact]
    public void Stage_order_is_the_documented_flow()
    {
        Assert.Equal(
            [TicketStatus.New, TicketStatus.Diagnosis, TicketStatus.InProgress, TicketStatus.Resolved, TicketStatus.Closed],
            TicketWorkflow.Stages);
        Assert.Null(TicketWorkflow.Next(TicketStatus.Closed));
    }

    [Fact]
    public async Task Assignees_are_active_support_staff_only()
    {
        var assignees = await _tickets.GetAssigneesAsync(TestHarness.Ct);
        Assert.Equal(["admin", "soporte"], assignees.Select(item => item.Username).ToArray());
    }
}

/// <summary>Panel de diagnóstico: clasificación GPS y verificación completa sobre EF InMemory.</summary>
public sealed class SystemHealthTests : IDisposable
{
    private static readonly DateTime Now = TestHarness.NowUtc;
    private static readonly TimeSpan Threshold = TimeSpan.FromMinutes(10);
    private readonly TestHarness _harness = new();

    public void Dispose() => _harness.Dispose();

    [Theory]
    [InlineData(3, true, GpsHealthStatuses.Online)]
    [InlineData(10, true, GpsHealthStatuses.Online)]
    [InlineData(11, true, GpsHealthStatuses.Stale)]
    [InlineData(60 * 24 + 1, true, GpsHealthStatuses.Offline)]
    [InlineData(5, false, GpsHealthStatuses.Online)] // teléfono del chofer sin equipo instalado
    public void ClassifyGps_uses_age_of_last_reading(int minutesAgo, bool hasDevice, string expected)
    {
        Assert.Equal(expected, SystemHealthService.ClassifyGps(Now.AddMinutes(-minutesAgo), hasDevice, Now, Threshold));
    }

    [Theory]
    [InlineData(true, GpsHealthStatuses.NoData)]
    [InlineData(false, GpsHealthStatuses.NoDevice)]
    public void ClassifyGps_without_readings(bool hasDevice, string expected)
    {
        Assert.Equal(expected, SystemHealthService.ClassifyGps(null, hasDevice, Now, Threshold));
    }

    [Fact]
    public void Worst_level_wins()
    {
        Assert.Equal(HealthLevels.Healthy, SystemHealthService.Worst(HealthLevels.Healthy, HealthLevels.Healthy));
        Assert.Equal(HealthLevels.Degraded, SystemHealthService.Worst(HealthLevels.Healthy, HealthLevels.Degraded));
        Assert.Equal(HealthLevels.Unhealthy, SystemHealthService.Worst(HealthLevels.Degraded, HealthLevels.Unhealthy));
    }

    [Fact]
    public async Task Check_reports_each_component()
    {
        var db = _harness.Db;
        Vehicle Unit(string name, string? device, bool active = true) =>
            new() { Name = name, LicensePlate = name, Brand = "Volvo", Model = "FH", Capacity = 1000, GpsDeviceId = device, IsActive = active, RowVersion = TestHarness.NewVersion() };

        var online = Unit("A-online", "IMEI-1");
        var stale = Unit("B-stale", "IMEI-2");
        var noData = Unit("C-nodata", "IMEI-3");
        var noDevice = Unit("D-nodevice", null);
        var inactive = Unit("E-inactive", "IMEI-5", active: false);
        db.Vehicles.AddRange(online, stale, noData, noDevice, inactive);
        await db.SaveChangesAsync(TestHarness.Ct);

        VehiclePosition Reading(Vehicle vehicle, int minutesAgo) => new()
        {
            VehicleId = vehicle.Id, Latitude = 20.97m, Longitude = -89.62m, Source = TelemetrySources.Device,
            RecordedAtUtc = Now.AddMinutes(-minutesAgo), ReceivedAtUtc = Now.AddMinutes(-minutesAgo).AddSeconds(4),
        };
        db.VehiclePositions.AddRange(Reading(online, 30), Reading(online, 3), Reading(stale, 120));
        await db.SaveChangesAsync(TestHarness.Ct);

        var tracker = new HubConnectionTracker(new FixedTimeProvider(Now));
        tracker.Connected("c1", "u1", AppRoles.IT);
        tracker.Connected("c2", "u1", AppRoles.IT);
        tracker.Connected("c3", "u2", AppRoles.Logistics);
        tracker.Disconnected("c3", abnormal: true);

        var service = new SystemHealthService(
            db, tracker, new FakeMaps(configured: true), new FakeHttpClientFactory(HttpStatusCode.NotFound),
            new MemoryCache(new MemoryCacheOptions()), new ConfigurationBuilder().Build(), _harness.Clock,
            new HostingEnvironment { EnvironmentName = "Testing" }, NullLogger<SystemHealthService>.Instance);

        var health = await service.CheckAsync(TestHarness.Ct);

        Assert.True(health.Database.CanConnect);
        Assert.Equal(HealthLevels.Healthy, health.Database.Status);

        Assert.Equal(2, health.SignalR.ActiveConnections);
        Assert.Equal(1, health.SignalR.ConnectedUsers);
        Assert.Equal(1, health.SignalR.AbnormalDisconnects);

        Assert.True(health.GoogleMaps.Reachable); // un 404 también demuestra conectividad
        Assert.Equal(HealthLevels.Healthy, health.GoogleMaps.Status);

        var gps = health.Gps;
        Assert.Equal(4, gps.TotalUnits); // la unidad dada de baja no se vigila
        Assert.Equal((1, 1, 1, 1), (gps.Online, gps.Stale, gps.NoData, gps.NoDevice));
        var first = gps.Units.Single(unit => unit.VehicleId == online.Id);
        Assert.Equal(3, first.MinutesSinceLastReading);
        Assert.Equal(4, first.IngestDelaySeconds);
        Assert.Equal(2, first.ReadingsLast24h);
        Assert.Equal(HealthLevels.Degraded, gps.Status);

        Assert.Equal(HealthLevels.Degraded, health.Status);
    }

    [Fact]
    public async Task Unreachable_google_degrades_without_failing()
    {
        var service = new SystemHealthService(
            _harness.Db, new HubConnectionTracker(TimeProvider.System), new FakeMaps(configured: true), new FakeHttpClientFactory(null),
            new MemoryCache(new MemoryCacheOptions()), new ConfigurationBuilder().Build(), _harness.Clock,
            new HostingEnvironment { EnvironmentName = "Testing" }, NullLogger<SystemHealthService>.Instance);

        var health = await service.CheckAsync(TestHarness.Ct);

        Assert.False(health.GoogleMaps.Reachable);
        Assert.Equal(HealthLevels.Degraded, health.GoogleMaps.Status);
        Assert.Equal(HealthLevels.Healthy, health.Gps.Status); // sin unidades no hay nada que vigilar
    }

    private sealed class FakeMaps(bool configured) : IMapsService
    {
        public bool IsConfigured => configured;
        public Task<RouteResult> CalculateRouteAsync(string origin, IReadOnlyList<string> stops, string destination, bool optimizeOrder, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
        public Task<RouteMatrix> ComputeRouteMatrixAsync(IReadOnlyList<string> origins, IReadOnlyList<string> destinations, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }

    /// <summary>Responde con <paramref name="status"/>; null simula un error de red.</summary>
    private sealed class FakeHttpClientFactory(HttpStatusCode? status) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(new Handler(status));

        private sealed class Handler(HttpStatusCode? status) : HttpMessageHandler
        {
            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
                status is { } code
                    ? Task.FromResult(new HttpResponseMessage(code))
                    : throw new HttpRequestException("Sin red");
        }
    }
}

/// <summary>Manejador global: el folio W3C llega al cliente y queda en la bitácora.</summary>
public sealed class GlobalExceptionHandlerTests
{
    [Fact]
    public async Task Unexpected_error_returns_structured_json_with_the_logged_trace_id()
    {
        using var activity = new Activity("request").SetIdFormat(ActivityIdFormat.W3C).Start();
        var logs = new CapturingLoggerProvider();
        var services = new ServiceCollection()
            .AddLogging(builder => builder.AddProvider(logs))
            .AddProblemDetails()
            .BuildServiceProvider();

        var context = new DefaultHttpContext { RequestServices = services };
        context.Request.Method = "POST";
        context.Request.Path = "/api/tickets";
        context.Request.QueryString = new QueryString("?access_token=secreto&page=2");
        context.Response.Body = new MemoryStream();

        var handler = new GlobalExceptionHandler(
            services.GetRequiredService<IProblemDetailsService>(),
            services.GetRequiredService<ILogger<GlobalExceptionHandler>>());

        var handled = await handler.TryHandleAsync(context, new InvalidOperationException("detalle interno"), CancellationToken.None);

        Assert.True(handled);
        Assert.Equal(StatusCodes.Status500InternalServerError, context.Response.StatusCode);

        context.Response.Body.Position = 0;
        using var json = await JsonDocument.ParseAsync(context.Response.Body);
        var root = json.RootElement;
        var traceId = root.GetProperty("traceId").GetString();

        Assert.Equal(activity.Id, traceId);
        Assert.StartsWith("00-", traceId);
        Assert.Equal("server.unexpected", root.GetProperty("errorCode").GetString());
        Assert.False(string.IsNullOrWhiteSpace(root.GetProperty("message").GetString()));
        Assert.True(root.TryGetProperty("timestamp", out _));
        Assert.True(root.TryGetProperty("timestampUtc", out _)); // alias que ya consume el frontend
        Assert.Equal(500, root.GetProperty("status").GetInt32());
        Assert.False(string.IsNullOrWhiteSpace(root.GetProperty("title").GetString()));
        var correlationId = root.GetProperty("correlationId").GetString();
        Assert.Equal(RequestTrace.ShortId(traceId!), correlationId); // 32 hex, legible y buscable
        Assert.DoesNotContain("detalle interno", root.GetRawText()); // nunca se expone el mensaje interno

        var entry = Assert.Single(logs.Entries, item => item.Level == LogLevel.Error);
        Assert.Contains(traceId!, entry.Message);
        Assert.Contains(correlationId!, entry.Message);
        Assert.Contains("detalle interno", entry.Message);   // la bitácora sí conserva el detalle
        Assert.Contains("access_token=***", entry.Message);  // sin filtrar el token de SignalR
        Assert.DoesNotContain("secreto", entry.Message);
    }

    [Fact]
    public void Correlation_id_honors_a_safe_inbound_header_and_rejects_injection()
    {
        var safe = new DefaultHttpContext();
        safe.Request.Headers[RequestTrace.CorrelationHeaderName] = "suc-merida.42_A";
        Assert.Equal("suc-merida.42_A", RequestTrace.CorrelationIdFor(safe));

        var unsafeContext = new DefaultHttpContext { TraceIdentifier = "0HN:00000007" };
        unsafeContext.Request.Headers[RequestTrace.CorrelationHeaderName] = "x\r\nSet-Cookie: a=b";
        Assert.Equal("0HN:00000007", RequestTrace.CorrelationIdFor(unsafeContext));

        Assert.False(RequestTrace.IsSafeCorrelationId(new string('a', 65)));
    }

    [Fact]
    public void Short_id_extracts_the_w3c_trace_id()
    {
        Assert.Equal("568c85a0a1b2c3d4e5f60718293a4b5c",
            RequestTrace.ShortId("00-568c85a0a1b2c3d4e5f60718293a4b5c-0123456789abcdef-00"));
        Assert.Equal("0HN:00000001", RequestTrace.ShortId("0HN:00000001"));
    }

    private sealed class CapturingLoggerProvider : ILoggerProvider
    {
        public List<(LogLevel Level, string Message)> Entries { get; } = [];
        public ILogger CreateLogger(string categoryName) => new Logger(Entries);
        public void Dispose() { }

        private sealed class Logger(List<(LogLevel, string)> entries) : ILogger
        {
            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
            public bool IsEnabled(LogLevel logLevel) => true;

            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
            {
                lock (entries) entries.Add((logLevel, formatter(state, exception)));
            }
        }
    }
}
