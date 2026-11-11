using System.Security.Claims;
using System.Text.Json;
using LOGAPI_CON.Data;
using LOGAPI_CON.Models;
using LOGAPI_CON.Security;
using LOGAPI_CON.Services;
using LOGAPI_CON.Tests.TestSupport;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace LOGAPI_CON.Tests;

/// <summary>Bitácora técnica del Health Dashboard: campos obligatorios y agrupación de repeticiones.</summary>
public sealed class ErrorLogTests : IDisposable
{
    private readonly TestHarness _harness = new();
    private ErrorLogService Service => new(_harness.Db, _harness.Clock);

    public void Dispose() => _harness.Dispose();

    private static ErrorLogInput Ui(string message, string correlation) => new(
        ErrorSources.Ui, "SalesDashboardPage (/sales-dashboard)", message, "TypeError",
        "TypeError: Cannot read properties of undefined\n    at totals (sales-dashboard-page.ts:80:26)", correlation,
        "1.0.0", "user-1", "ventas01", "Chrome", "/sales-dashboard", null);

    [Fact]
    public async Task Records_time_location_correlation_stack_and_version()
    {
        await Service.RecordAsync(Ui("Cannot read properties of undefined (reading 'reduce')", "abc123"), TestHarness.Ct);

        var entry = Assert.Single(_harness.Db.ErrorLogs);
        Assert.Equal(TestHarness.NowUtc, entry.OccurredAtUtc);
        Assert.Equal("SalesDashboardPage (/sales-dashboard)", entry.Location);
        Assert.Equal("abc123", entry.CorrelationId);
        Assert.Contains("sales-dashboard-page.ts:80", entry.StackTrace);
        Assert.Equal("1.0.0", entry.AppVersion);
        Assert.Equal(ErrorSources.Ui, entry.Source);
    }

    [Fact]
    public async Task Repetitions_of_the_same_error_are_grouped_with_the_latest_correlation_id()
    {
        for (var i = 0; i < 87; i++) // como el bucle de renderizado que inundaba de avisos la pantalla
        {
            await Service.RecordAsync(Ui("Cannot read properties of undefined (reading 'reduce')", $"corr-{i}"), TestHarness.Ct);
        }
        await Service.RecordAsync(Ui("Otro error distinto", "x"), TestHarness.Ct);

        var page = await Service.ListAsync(ErrorSources.Ui, null, 1, 50, TestHarness.Ct);

        Assert.Equal(2, page.Total);
        var grouped = page.Items.Single(item => item.OccurrenceCount == 87);
        Assert.Equal("corr-86", grouped.CorrelationId);
        Assert.Equal(88, page.Last24hBySource[ErrorSources.Ui]);
    }

    [Fact]
    public void Api_version_comes_from_the_assembly()
    {
        Assert.Equal("1.0.0", ErrorLogService.ApiVersion);
    }
}

/// <summary>Auditoría transversal: cada SaveChanges deja quién, qué, cuándo y sobre qué entidad.</summary>
public sealed class AuditTrailTests : IDisposable
{
    private readonly AppDbContext _db;

    public AuditTrailTests()
    {
        var http = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(
            [
                new Claim(ClaimTypes.NameIdentifier, "it-7"),
                new Claim("unique_name", "soporte.it"),
                new Claim(ClaimTypes.Role, AppRoles.IT),
            ], "test")),
        };
        http.Request.Method = "PUT";
        http.Request.Path = "/api/vehicles/1";

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"audit-{Guid.NewGuid():N}")
            .ConfigureWarnings(warnings => warnings.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .AddInterceptors(new AuditInterceptor(new HttpContextAccessor { HttpContext = http }))
            .Options;
        _db = new AppDbContext(options);
    }

    public void Dispose() => _db.Dispose();

    [Fact]
    public async Task Create_update_and_delete_are_audited_with_user_entity_and_changes()
    {
        var vehicle = new Vehicle { Name = "Camión 01", Brand = "Isuzu", Model = "ELF", LicensePlate = "YUC-001", Capacity = 3500, RowVersion = TestHarness.NewVersion() };
        _db.Vehicles.Add(vehicle);
        await _db.SaveChangesAsync();

        vehicle.IsActive = false;
        vehicle.AvailabilityReason = "Baja por siniestro";
        await _db.SaveChangesAsync();

        _db.Vehicles.Remove(vehicle);
        await _db.SaveChangesAsync();

        var audit = await _db.AuditEntries.OrderBy(item => item.Id).ToListAsync();
        Assert.Equal(["Create", "Update", "Delete"], audit.Select(item => item.Action));
        Assert.All(audit, item =>
        {
            Assert.Equal("Vehicle", item.EntityType);
            Assert.Equal(vehicle.Id.ToString(), item.EntityKey);   // llave real, generada al guardar
            Assert.Equal("soporte.it", item.Username);
            Assert.Equal("it-7", item.UserId);
            Assert.Equal(AppRoles.IT, item.Role);
            Assert.Equal("PUT /api/vehicles/1", item.Origin);
        });

        var update = JsonSerializer.Deserialize<Dictionary<string, JsonElement[]>>(audit[1].Changes!)!;
        Assert.True(update["IsActive"][0].GetBoolean());
        Assert.False(update["IsActive"][1].GetBoolean());
        Assert.Equal("Baja por siniestro", update["AvailabilityReason"][1].GetString());
        Assert.DoesNotContain("RowVersion", audit[0].Changes!);
    }

    [Fact]
    public async Task Secrets_are_never_copied_and_technical_tables_are_skipped()
    {
        _db.AuthUsers.Add(new AuthUser { Id = "u1", Username = "ventas01", PasswordHash = "HASH-SECRETO", Role = AppRoles.Sales });
        _db.ErrorLogs.Add(new ErrorLogEntry { Source = "Ui", Location = "x", Message = "y", AppVersion = "1", Fingerprint = "f" });
        await _db.SaveChangesAsync();

        var entry = Assert.Single(await _db.AuditEntries.ToListAsync());
        Assert.Equal("AuthUser", entry.EntityType);
        Assert.DoesNotContain("HASH-SECRETO", entry.Changes);
        Assert.Contains("***", entry.Changes);
    }
}
