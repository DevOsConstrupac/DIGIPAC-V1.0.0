using Digipac.DTOs;
using Digipac.Security;
using Digipac.Services;
using Digipac.Services.Accounting;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Digipac.Controllers;

/// <summary>Módulo de sucursales: exclusivo de IT, Administración y Dirección (dueño).</summary>
[ApiController]
[Route("api/branches")]
[Authorize]
public sealed class BranchesController(BranchService branches) : ControllerBase
{
    /// <summary>Sucursales a las que el usuario puede cambiar de contexto (cualquier usuario autenticado ve la suya).</summary>
    [HttpGet("context")]
    public async Task<ActionResult<BranchContextResponse>> Context(CancellationToken cancellationToken) => Ok(await branches.ContextAsync(cancellationToken));

    [HttpGet]
    [Authorize(Policy = AppPolicies.BranchManagement)]
    public async Task<ActionResult<IReadOnlyList<BranchResponse>>> List(CancellationToken cancellationToken, [FromQuery] bool includeInactive = true)
        => Ok(await branches.ListAsync(includeInactive, cancellationToken));

    [HttpGet("{id:int}")]
    [Authorize(Policy = AppPolicies.BranchManagement)]
    public async Task<ActionResult<BranchResponse>> Get(int id, CancellationToken cancellationToken) => Ok(await branches.GetAsync(id, cancellationToken));

    [HttpPost]
    [Authorize(Policy = AppPolicies.BranchManagement)]
    [AllowReadOnlyRoles("Crear sucursales es función de IT, Administración y Dirección (dueño).")]
    public async Task<ActionResult<BranchResponse>> Create([FromBody] SaveBranchRequest request, CancellationToken cancellationToken)
    {
        var created = await branches.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = AppPolicies.BranchManagement)]
    [AllowReadOnlyRoles("Configurar sucursales es función de IT, Administración y Dirección (dueño).")]
    public async Task<ActionResult<BranchResponse>> Update(int id, [FromBody] SaveBranchRequest request, CancellationToken cancellationToken)
        => Ok(await branches.UpdateAsync(id, request, cancellationToken));
}

/// <summary>Devoluciones con nota de crédito (CFDI E) y reembolso.</summary>
[ApiController]
[Route("api/sales")]
[Authorize(Policy = AppPolicies.SalesReturns)]
public sealed class SalesReturnsController(SalesReturnService returns, IUserScope scope) : ControllerBase
{
    [HttpGet("orders/{orderId:int}/returnable")]
    public async Task<ActionResult<ReturnableSale>> Returnable(int orderId, CancellationToken cancellationToken)
        => Ok(await returns.GetReturnableAsync(orderId, cancellationToken));

    [HttpPost("orders/{orderId:int}/returns")]
    public async Task<ActionResult<SalesReturnResponse>> Create(int orderId, [FromBody] CreateSalesReturnRequest request, CancellationToken cancellationToken)
        => Ok(await returns.CreateAsync(orderId, request, cancellationToken));

    [HttpGet("returns")]
    public async Task<ActionResult<IReadOnlyList<SalesReturnResponse>>> List([FromQuery] int? warehouseId, CancellationToken cancellationToken)
        => Ok(await returns.ListAsync(null, null, await scope.ResolveWarehouseAsync(warehouseId, cancellationToken), cancellationToken));
}

/// <summary>Conciliación bancaria y cierre de periodo (Contabilidad).</summary>
[ApiController]
[Route("api/accounting/bank")]
[Authorize(Policy = AppPolicies.AccountingModule)]
public sealed class BankReconciliationController(BankReconciliationService reconciliation, IUserScope scope) : ControllerBase
{
    [HttpGet("reconciliation")]
    public async Task<ActionResult<ReconciliationResponse>> Get([FromQuery] DateTime? from, [FromQuery] DateTime? to, [FromQuery] int? warehouseId, CancellationToken cancellationToken)
        => Ok(await reconciliation.GetAsync(from, to, await scope.ResolveWarehouseAsync(warehouseId, cancellationToken), cancellationToken));

    [HttpPost("statements")]
    [Authorize(Policy = AppPolicies.AccountingWrite)]
    public async Task<ActionResult<ImportBankStatementResponse>> Import([FromBody] ImportBankStatementRequest request, CancellationToken cancellationToken)
        => Ok(await reconciliation.ImportAsync(request, cancellationToken));

    [HttpPost("auto-match")]
    [Authorize(Policy = AppPolicies.AccountingWrite)]
    public async Task<ActionResult<object>> AutoMatch(CancellationToken cancellationToken)
        => Ok(new { matched = await reconciliation.AutoMatchAsync(null, cancellationToken) });

    [HttpPost("lines/{id:int}/match")]
    [Authorize(Policy = AppPolicies.AccountingWrite)]
    public async Task<ActionResult<BankLineResponse>> Match(int id, [FromBody] MatchBankLineRequest request, CancellationToken cancellationToken)
        => Ok(await reconciliation.MatchAsync(id, request, cancellationToken));

    /// <summary>Concilia un cargo o abono contra movimientos de tesorería (pagos a proveedor, gastos, traspasos).</summary>
    [HttpPost("lines/{id:int}/match-treasury")]
    [Authorize(Policy = AppPolicies.AccountingWrite)]
    public async Task<ActionResult<BankLineResponse>> MatchTreasury(int id, [FromBody] MatchTreasuryMovementsRequest request, CancellationToken cancellationToken)
        => Ok(await reconciliation.MatchTreasuryAsync(id, request, cancellationToken));

    [HttpPost("lines/{id:int}/unmatch")]
    [Authorize(Policy = AppPolicies.AccountingWrite)]
    public async Task<ActionResult<BankLineResponse>> Unmatch(int id, CancellationToken cancellationToken)
        => Ok(await reconciliation.UnmatchAsync(id, cancellationToken));

    [HttpPost("lines/{id:int}/ignore")]
    [Authorize(Policy = AppPolicies.AccountingWrite)]
    public async Task<ActionResult<BankLineResponse>> Ignore(int id, [FromBody] IgnoreBankLineRequest request, CancellationToken cancellationToken)
        => Ok(await reconciliation.IgnoreAsync(id, request, cancellationToken));

    [HttpPost("periods/close")]
    [Authorize(Policy = AppPolicies.AccountingWrite)]
    public async Task<ActionResult<PeriodCloseResponse>> ClosePeriod([FromBody] ClosePeriodRequest request, CancellationToken cancellationToken)
        => Ok(await reconciliation.ClosePeriodAsync(request, cancellationToken));
}

/// <summary>Autorización explícita del cliente para consultar el buró.</summary>
[ApiController]
[Route("api/customer-directory/{customerId:int}/bureau-consent")]
[Authorize(Policy = AppPolicies.CreditEvaluation)]
public sealed class BureauConsentController(BureauConsentService consents) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<BureauConsentResponse?>> Current(int customerId, CancellationToken cancellationToken)
        => Ok(await consents.CurrentAsync(customerId, cancellationToken));

    [HttpPost]
    public async Task<ActionResult<BureauConsentResponse>> Record(int customerId, [FromBody] BureauConsentRequest request, CancellationToken cancellationToken)
        => Ok(await consents.RecordAsync(customerId, request, cancellationToken));
}

/// <summary>
/// Datos muestra realistas de Mérida para probar Contabilidad y Logística. Solo existe en Development (o con
/// DemoData:Enabled=true) y solo para IT y Dirección. Idempotente: repetirlo no duplica nada.
/// </summary>
[ApiController]
[Route("api/dev/demo-data")]
[Authorize(Roles = AppRoles.IT + "," + AppRoles.Direction)]
public sealed class DemoDataController(DemoScenarioSeeder seeder, IHostEnvironment environment, IConfiguration configuration) : ControllerBase
{
    public static bool IsEnabled(IHostEnvironment environment, IConfiguration configuration) =>
        environment.IsDevelopment() || configuration.GetValue("DemoData:Enabled", false);

    [HttpPost]
    [AllowReadOnlyRoles("Dirección (solo lectura) puede cargar los datos muestra de desarrollo para revisar los flujos.")]
    public async Task<ActionResult<DemoSeedResult>> Seed(CancellationToken cancellationToken) =>
        IsEnabled(environment, configuration) ? Ok(await seeder.ApplyAsync(cancellationToken)) : NotFound();
}
