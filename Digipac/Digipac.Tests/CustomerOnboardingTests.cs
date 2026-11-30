using System.Text;
using Digipac.DTOs;
using Digipac.Errors;
using Digipac.Models;
using Digipac.Security;
using Digipac.Services.Commercial;
using Digipac.Tests.TestSupport;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace Digipac.Tests;

/// <summary>Alta rápida de clientes y registro de los clientes existentes antes de la migración.</summary>
public sealed class CustomerOnboardingTests : IDisposable
{
    private readonly TestHarness _harness = new(AppRoles.Sales, "seller-1");
    private readonly SalesAccountingStack _stack;
    private readonly CustomerOnboardingService _onboarding;
    private readonly CustomerImportService _import;

    public CustomerOnboardingTests()
    {
        _stack = new SalesAccountingStack(_harness);
        var directory = new CustomerDirectoryService(_harness.Db, _harness.Clock, _harness.User);
        _onboarding = new CustomerOnboardingService(_harness.Db, _stack.Company, _harness.Clock, directory, NullLogger<CustomerOnboardingService>.Instance);
        _import = new CustomerImportService(_harness.Db, _stack.Company, _harness.Clock, _harness.User, _stack.CustomerCredit, NullLogger<CustomerImportService>.Instance);
    }

    public void Dispose() => _harness.Dispose();

    private Task<ImportReport> ImportAsync(string csv, bool dryRun = false) =>
        _import.ImportAsync(new MemoryStream(Encoding.UTF8.GetBytes(csv)), "clientes.csv", dryRun, TestHarness.Ct);

    [Fact]
    public async Task Quick_create_without_rfc_invoices_as_general_public_and_generates_a_code()
    {
        var created = await _onboarding.CreateAsync(new CreateCustomerRequest
        {
            LegalName = "Juan López (mostrador)", Phone = "+52 999 765 4321", DefaultDeliveryAddress = "Calle 21 #100, Chuburná", DefaultSector = "Norte",
        }, TestHarness.Ct);

        Assert.Equal(("Juan López (mostrador)", "9997654321", (string?)null), (created.LegalName, created.Phone, created.TaxId));
        Assert.Matches("^CLI-N\\d{6}$", created.CustomerCode);
        Assert.False(created.IsCreditCandidate);
        var receiver = Digipac.Services.Accounting.CfdiService.ReceiverFor(await _harness.Db.Customers.SingleAsync(item => item.Id == created.Id, TestHarness.Ct), _stack.Company);
        Assert.Equal(Digipac.Services.Accounting.SatCatalogs.GenericRfc, receiver.Rfc);
    }

    [Fact]
    public async Task Quick_create_with_rfc_requires_a_complete_fiscal_profile_and_rejects_duplicates()
    {
        var incomplete = await Assert.ThrowsAsync<BadRequestException>(() => _onboarding.CreateAsync(
            new CreateCustomerRequest { LegalName = "Grupo Constructor Ejemplo", TaxId = "GCE150319AB9" }, TestHarness.Ct));
        Assert.Contains("Régimen fiscal", incomplete.Message);

        var created = await _onboarding.CreateAsync(new CreateCustomerRequest
        {
            LegalName = "Grupo Constructor Ejemplo", TaxId = "gce150319ab9", FiscalRegime = "601", FiscalPostalCode = "97000",
        }, TestHarness.Ct);
        Assert.Equal(("CLI-GCE150319AB9", "GRUPO CONSTRUCTOR EJEMPLO"), (created.CustomerCode, created.LegalName));
        var stored = await _harness.Db.Customers.AsNoTracking().SingleAsync(item => item.Id == created.Id, TestHarness.Ct);
        Assert.Equal("G03", stored.CfdiUse);

        var sameRfc = await Assert.ThrowsAsync<ConflictException>(() => _onboarding.CreateAsync(
            new CreateCustomerRequest { LegalName = "Otro nombre", TaxId = "GCE150319AB9", FiscalRegime = "601", FiscalPostalCode = "97000" }, TestHarness.Ct));
        Assert.Contains("CLI-GCE150319AB9", sameRfc.Message);
        await Assert.ThrowsAsync<ConflictException>(() => _onboarding.CreateAsync(new CreateCustomerRequest { LegalName = "grupo constructor ejemplo" }, TestHarness.Ct));
        await Assert.ThrowsAsync<BadRequestException>(() => _onboarding.CreateAsync(new CreateCustomerRequest { LegalName = "Cliente X", Phone = "12345" }, TestHarness.Ct));
    }

    [Fact]
    public async Task Import_registers_existing_customers_idempotently_and_queues_credit_for_direction()
    {
        const string csv = "Clave,RazonSocial,RFC,RegimenFiscal,CPFiscal,Telefono,Frecuente,IngresoMensual,LimiteCredito,DiasCredito\r\n" +
                           "C-0102,Grupo Constructor Ejemplo,GCE150319AB9,601,97000,9991234567,Sí,250000,100000,30\r\n" +
                           "C-0103,Juan López,,,,999 765 4321,No,,,\r\n";

        var preview = await ImportAsync(csv, dryRun: true);
        Assert.Equal((false, 2, 0), (preview.Applied, preview.Created, preview.ErrorCount));
        Assert.Equal(0, await _harness.Db.Customers.CountAsync(item => item.CustomerCode.StartsWith("C-0"), TestHarness.Ct));

        var report = await ImportAsync(csv);
        Assert.Equal((true, 2, 0, 0), (report.Applied, report.Created, report.Updated, report.ErrorCount));
        var frequent = await _harness.Db.Customers.AsNoTracking().SingleAsync(item => item.CustomerCode == "C-0102", TestHarness.Ct);
        Assert.Equal((true, 250_000m, false), (frequent.FrequencyOverride, frequent.DeclaredMonthlyIncome, frequent.IsCreditCandidate));

        // La línea importada no se aplica: queda pendiente de Dirección y el importador no puede autorizarla.
        var request = await _harness.Db.CreditLineRequests.AsNoTracking().SingleAsync(item => item.CustomerId == frequent.Id, TestHarness.Ct);
        Assert.Equal((CreditLineRequestStatus.Pending, 100_000m, 30, "seller-1"), (request.Status, request.RequestedLimit, request.RequestedDays, request.RequestedByUserId));
        Assert.Contains("Importación de clientes existentes", request.Reason);

        // Reimportar no duplica: busca por clave y solo actualiza lo que cambió.
        var again = await ImportAsync(csv.Replace("9991234567", "9990001122"));
        Assert.Equal((0, 1, 1), (again.Created, again.Updated, again.Unchanged));
        Assert.Equal(1, await _harness.Db.CreditLineRequests.CountAsync(item => item.CustomerId == frequent.Id, TestHarness.Ct));
    }

    [Fact]
    public async Task Import_is_all_or_nothing_and_reports_each_problem()
    {
        const string csv = "RazonSocial,RFC,RegimenFiscal,CPFiscal,Telefono,LimiteCredito,DiasCredito\r\n" +
                           "Cliente Bueno,,,,9991234567,,\r\n" +
                           "Cliente RFC incompleto,GCE150319AB9,,,,,\r\n" +
                           "Cliente Bueno,,,,123,50000,\r\n";

        var report = await ImportAsync(csv);

        Assert.False(report.Applied);
        Assert.Contains(report.Errors, error => error is { Row: 3, Column: "RFC" });
        Assert.Contains(report.Errors, error => error is { Row: 4, Column: "Telefono" });
        Assert.Contains(report.Errors, error => error is { Row: 4, Column: "DiasCredito" });
        Assert.Contains(report.Errors, error => error is { Row: 4, Column: "RazonSocial" } && error.Message.Contains("fila 2"));
        Assert.False(await _harness.Db.Customers.AnyAsync(item => item.LegalName == "Cliente Bueno", TestHarness.Ct));
    }
}
