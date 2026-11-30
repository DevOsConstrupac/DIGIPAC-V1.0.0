using Digipac.DTOs;
using Digipac.Models;
using Digipac.Services;
using Digipac.Services.Accounting;
using Microsoft.Extensions.Logging.Abstractions;

namespace Digipac.Tests.TestSupport;

/// <summary>
/// Ventas + contabilidad completos sobre la base en memoria del arnés, con PAC y pasarela Sandbox. El crédito usa el
/// historial crediticio entregado por el cliente (score <paramref name="historyScore"/>; null = documento sin score).
/// </summary>
public sealed class SalesAccountingStack
{
    public const string CreditRfc = "CSU0101011A1";

    public SalesAccountingStack(TestHarness harness, int? historyScore = 720, IFacturacionPacService? pac = null, CreditPolicy? policy = null,
        Microsoft.Extensions.Configuration.IConfiguration? configuration = null)
    {
        Harness = harness;
        Company = new CompanyFiscalProfile("ESCUELA KEMPER URGATE", "EKU9003173C9", "601", "42501", "A", "P");
        Pac = pac ?? new SandboxPacService(new FixedTimeProvider(TestHarness.NowUtc));
        HistoryScore = historyScore;
        Policy = policy ?? CreditPolicy.Default;
        Gateway = new SandboxPaymentGatewayService();

        Posting = new AccountingPostingService(harness.Db, harness.Clock);
        Cash = new CashRegisterService(harness.Db, harness.Clock, harness.User);
        Receivables = new ReceivablesService(harness.Db, harness.Clock, Policy);
        Consents = new BureauConsentService(harness.Db, harness.Clock, harness.User, new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build());
        Files = new MemoryCreditHistoryFileStore();
        Histories = new CreditHistoryService(harness.Db, harness.Clock, harness.User,
            configuration ?? new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build(), Files, NullLogger<CreditHistoryService>.Instance);
        Credit = new CreditEvaluationService(harness.Db, Policy, harness.Clock, harness.User, NullLogger<CreditEvaluationService>.Instance, Histories);
        Cfdi = new CfdiService(harness.Db, Pac, Company, Posting, harness.Clock, harness.User, NullLogger<CfdiService>.Instance);
        Accounting = new SalesAccountingService(harness.Db, Cfdi, Receivables, Cash, Posting, Credit, Company, NullLogger<SalesAccountingService>.Instance);
        Reports = new AccountingReportService(harness.Db, Company, Cash, Pac, harness.Clock, harness.User);
        CustomerCredit = new Digipac.Services.Commercial.CustomerCreditService(harness.Db, Policy, harness.Clock, harness.User, NullLogger<Digipac.Services.Commercial.CustomerCreditService>.Instance, Histories);
        Customers = new FiscalCustomerService(harness.Db, Company, harness.Clock, CustomerCredit);
        Sales = new SalesOrderService(harness.Db, harness.Transitions, harness.Notifications, harness.User, harness.Reservations,
            new PriceListService(harness.Db, harness.User, harness.Clock), harness.Clock, NullLogger<SalesOrderService>.Instance,
            new NullMaps(), new MeridaZoning(), Accounting, Gateway);
        Returns = new SalesReturnService(harness.Db, Cfdi, Posting, Cash, new InventoryPostingService(harness.Db), harness.Reservations,
            new Digipac.Security.UserScope(harness.Db, harness.User), harness.Clock, harness.User, NullLogger<SalesReturnService>.Instance);
        Bank = new BankReconciliationService(harness.Db, harness.Clock, harness.User, NullLogger<BankReconciliationService>.Instance);
    }

    public TestHarness Harness { get; }
    public CompanyFiscalProfile Company { get; }
    public IFacturacionPacService Pac { get; }
    /// <summary>Score del historial que se siembra con cada cliente de crédito (null = sin score).</summary>
    public int? HistoryScore { get; }
    public CreditHistoryService Histories { get; }
    public MemoryCreditHistoryFileStore Files { get; }
    public CreditPolicy Policy { get; }
    public SandboxPaymentGatewayService Gateway { get; }
    public AccountingPostingService Posting { get; }
    public CashRegisterService Cash { get; }
    public ReceivablesService Receivables { get; }
    public CreditEvaluationService Credit { get; }
    public CfdiService Cfdi { get; }
    public SalesAccountingService Accounting { get; }
    public AccountingReportService Reports { get; }
    public FiscalCustomerService Customers { get; }
    public Digipac.Services.Commercial.CustomerCreditService CustomerCredit { get; }
    public SalesOrderService Sales { get; }
    public BureauConsentService Consents { get; }
    public SalesReturnService Returns { get; }
    public BankReconciliationService Bank { get; }

    /// <summary>Cliente con perfil fiscal y, salvo que se indique, historial crediticio entregado y vigente.</summary>
    public async Task<Customer> CreditCustomerAsync(decimal monthlyIncome, string rfc = CreditRfc, bool candidate = true, bool history = true)
    {
        var customer = new Customer
        {
            CustomerCode = $"CLI-{rfc}",
            LegalName = "CONSTRUCTORA DEL SURESTE",
            TaxId = rfc,
            FiscalRegime = rfc.Length == 12 ? "601" : "612",
            CfdiUse = "G01",
            FiscalPostalCode = "97000",
            ContactName = "Compras",
            Phone = "9991234567",
            Email = "compras@example.com",
            DefaultDeliveryAddress = "Calle 60 #500, Centro",
            IsCreditCandidate = candidate,
            CreditDays = 30,
            DeclaredMonthlyIncome = monthlyIncome,
        };

        Harness.Db.Customers.Add(customer);
        await Harness.Db.SaveChangesAsync(TestHarness.Ct);
        if (history)
        {
            Harness.Db.CreditHistoryReviews.Add(new CreditHistoryReview
            {
                CustomerId = customer.Id, DocumentType = CreditHistoryDocumentType.CustomerReport, DocumentReference = $"BC-{rfc}",
                ReportDate = TestHarness.NowUtc.Date.AddDays(-5), Score = HistoryScore, Verdict = CreditHistoryVerdict.Favorable,
                ReviewedByUserId = "seed", ReviewedAtUtc = TestHarness.NowUtc.AddDays(-1), ExpiresAtUtc = TestHarness.NowUtc.AddDays(89),
            });
            await Harness.Db.SaveChangesAsync(TestHarness.Ct);
        }

        return customer;
    }

    public Task<CreditEvaluationResponse> EvaluateAsync(Customer customer, decimal requested, decimal? income = null) =>
        Credit.EvaluateAsync(new CreditEvaluationRequest { CustomerId = customer.Id, RequestedAmount = requested, DeclaredMonthlyIncome = income }, TestHarness.Ct);

    /// <summary>Cliente candidato con evaluación aprobada para el monto indicado.</summary>
    public async Task<(Customer Customer, int EvaluationId)> ApprovedCreditAsync(decimal financed)
    {
        var customer = await CreditCustomerAsync(monthlyIncome: Math.Max(100_000m, financed * 2));
        var evaluation = await EvaluateAsync(customer, financed);
        return (customer, evaluation.Id);
    }
}

/// <summary>PDF del historial en memoria (las pruebas no escriben en App_Data).</summary>
public sealed class MemoryCreditHistoryFileStore : ICreditHistoryFileStore
{
    public Dictionary<string, byte[]> Files { get; } = [];

    public async Task<StoredCreditDocument> SaveAsync(int customerId, Stream content, CancellationToken cancellationToken)
    {
        using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer, cancellationToken);
        var path = $"credit-history/{customerId}/{Guid.NewGuid():N}.pdf";
        Files[path] = buffer.ToArray();
        return new StoredCreditDocument(path, buffer.Length, string.Empty);
    }

    public Stream? Open(string relativePath) => Files.TryGetValue(relativePath, out var bytes) ? new MemoryStream(bytes) : null;
}

/// <summary>PAC que puede simular caídas: con Fail=true responde como si el servicio no estuviera disponible.</summary>
public sealed class ToggleablePac(IFacturacionPacService inner) : IFacturacionPacService
{
    public bool Fail { get; set; }

    public string ProviderName => inner.ProviderName;

    public bool IsSandbox => inner.IsSandbox;

    public Task<PacStampResult> TimbrarAsync(string xml, CancellationToken cancellationToken) =>
        Fail ? Task.FromResult(PacStampResult.Fail("PAC_UNAVAILABLE", "Servicio del PAC no disponible (simulado).")) : inner.TimbrarAsync(xml, cancellationToken);

    /// <summary>Veces que se pidió timbrar (para comprobar que un reintento no timbra dos veces).</summary>
    public int StampCalls { get; private set; }

    /// <summary>Simula «el PAC timbró pero la respuesta se perdió»: timbra en el PAC y devuelve una falla de red.</summary>
    public bool LoseNextResponse { get; set; }

    public async Task<PacStampResult> TimbrarAsync(string xml, string idempotencyKey, CancellationToken cancellationToken)
    {
        StampCalls++;
        if (Fail) return PacStampResult.Fail("PAC_UNAVAILABLE", "Servicio del PAC no disponible (simulado).");
        var result = await inner.TimbrarAsync(xml, idempotencyKey, cancellationToken);
        if (!LoseNextResponse) return result;
        LoseNextResponse = false;
        return PacStampResult.Fail("PAC_TIMEOUT", "Se agotó el tiempo de espera (simulado) después de timbrar.");
    }

    public Task<PacStampResult?> ConsultarAsync(string idempotencyKey, CancellationToken cancellationToken) => inner.ConsultarAsync(idempotencyKey, cancellationToken);

    public Task<PacCancelResult> CancelarAsync(string uuid, string issuerRfc, string reason, string? replacementUuid, CancellationToken cancellationToken) =>
        inner.CancelarAsync(uuid, issuerRfc, reason, replacementUuid, cancellationToken);
}
