using Digipac.DTOs;
using Digipac.Security;
using Digipac.Services.Accounting;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Digipac.Controllers;

/// <summary>Tesorería: cuentas (bancos, caja chica, fondo de caja), libro de movimientos, traspasos y reposiciones (Contabilidad).</summary>
[ApiController]
[Route("api/treasury")]
[Authorize(Policy = AppPolicies.TreasuryRead)]
public sealed class TreasuryController(TreasuryService treasury) : ControllerBase
{
    [HttpGet("accounts")]
    public async Task<ActionResult<IReadOnlyList<TreasuryAccountResponse>>> Accounts([FromQuery] bool includeInactive = false, CancellationToken cancellationToken = default)
        => Ok(await treasury.ListAccountsAsync(includeInactive, cancellationToken));

    [HttpGet("accounts/{id:int}")]
    public async Task<ActionResult<TreasuryAccountResponse>> Account(int id, CancellationToken cancellationToken)
        => Ok(await treasury.GetAccountAsync(id, cancellationToken));

    [HttpPost("accounts")]
    [Authorize(Policy = AppPolicies.TreasuryWrite)]
    public async Task<ActionResult<TreasuryAccountResponse>> CreateAccount([FromBody] UpsertTreasuryAccountRequest request, CancellationToken cancellationToken)
    {
        var created = await treasury.CreateAccountAsync(request, cancellationToken);
        return CreatedAtAction(nameof(Account), new { id = created.Id }, created);
    }

    [HttpPut("accounts/{id:int}")]
    [Authorize(Policy = AppPolicies.TreasuryWrite)]
    public async Task<ActionResult<TreasuryAccountResponse>> UpdateAccount(int id, [FromBody] UpsertTreasuryAccountRequest request, CancellationToken cancellationToken)
        => Ok(await treasury.UpdateAccountAsync(id, request, cancellationToken));

    [HttpPost("accounts/{id:int}/deactivate")]
    [Authorize(Policy = AppPolicies.TreasuryWrite)]
    public async Task<ActionResult<TreasuryAccountResponse>> Deactivate(int id, CancellationToken cancellationToken)
        => Ok(await treasury.SetActiveAsync(id, false, cancellationToken));

    [HttpPost("accounts/{id:int}/activate")]
    [Authorize(Policy = AppPolicies.TreasuryWrite)]
    public async Task<ActionResult<TreasuryAccountResponse>> Activate(int id, CancellationToken cancellationToken)
        => Ok(await treasury.SetActiveAsync(id, true, cancellationToken));

    [HttpGet("accounts/{id:int}/ledger")]
    public async Task<ActionResult<TreasuryLedgerResponse>> Ledger(int id, [FromQuery] DateTime? from, [FromQuery] DateTime? to, CancellationToken cancellationToken)
        => Ok(await treasury.LedgerAsync(id, from, to, cancellationToken));

    [HttpPost("accounts/{id:int}/movements")]
    [Authorize(Policy = AppPolicies.TreasuryWrite)]
    public async Task<ActionResult<TreasuryMovementResponse>> Manual(int id, [FromBody] ManualTreasuryMovementRequest request, CancellationToken cancellationToken)
        => Ok(await treasury.ManualAsync(id, request, cancellationToken));

    /// <summary>Traspaso entre cuentas; si el destino es una caja chica queda como reposición.</summary>
    [HttpPost("transfers")]
    [Authorize(Policy = AppPolicies.TreasuryWrite)]
    public async Task<ActionResult<TreasuryTransferResponse>> Transfer([FromBody] TreasuryTransferRequest request, CancellationToken cancellationToken)
        => Ok(await treasury.TransferAsync(request, cancellationToken));

    [HttpGet("movements/{id:int}")]
    public async Task<ActionResult<TreasuryMovementResponse>> Movement(int id, CancellationToken cancellationToken)
        => Ok(await treasury.GetMovementAsync(id, cancellationToken));

    [HttpPost("movements/{id:int}/reverse")]
    [Authorize(Policy = AppPolicies.TreasuryWrite)]
    public async Task<ActionResult<IReadOnlyList<TreasuryMovementResponse>>> Reverse(int id, [FromBody] ReverseTreasuryMovementRequest request, CancellationToken cancellationToken)
        => Ok(await treasury.ReverseAsync(id, request, cancellationToken));
}

/// <summary>
/// Gastos: Contabilidad captura, envía, paga y cancela; aprueban el gerente del departamento o un Supervisor (hasta el
/// umbral) y Dirección / Administración (por encima). Quién aprueba lo decide ExpenseService.
/// </summary>
[ApiController]
[Route("api/expenses")]
[Authorize(Policy = AppPolicies.ExpensesRead)]
public sealed class ExpensesController(ExpenseService expenses) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ExpenseResponse>>> List([FromQuery] string? status, [FromQuery] int? warehouseId, [FromQuery] int? departmentId,
        [FromQuery] int? categoryId, [FromQuery] DateTime? from, [FromQuery] DateTime? to, [FromQuery] string? search, CancellationToken cancellationToken)
        => Ok(await expenses.ListAsync(status, warehouseId, departmentId, categoryId, from, to, search, cancellationToken));

    [HttpPost("categories")]
    [Authorize(Policy = AppPolicies.ExpensesWrite)]
    public async Task<ActionResult<ExpenseCategoryResponse>> CreateCategory([FromBody] UpsertExpenseCategoryRequest request, CancellationToken cancellationToken)
        => Ok(await expenses.UpsertCategoryAsync(null, request, cancellationToken));

    [HttpPut("categories/{id:int}")]
    [Authorize(Policy = AppPolicies.ExpensesWrite)]
    public async Task<ActionResult<ExpenseCategoryResponse>> UpdateCategory(int id, [FromBody] UpsertExpenseCategoryRequest request, CancellationToken cancellationToken)
        => Ok(await expenses.UpsertCategoryAsync(id, request, cancellationToken));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ExpenseResponse>> Get(int id, CancellationToken cancellationToken)
        => Ok(await expenses.GetAsync(id, cancellationToken));

    [HttpGet("{id:int}/attachment")]
    public async Task<IActionResult> Attachment(int id, CancellationToken cancellationToken)
    {
        var (content, contentType, fileName) = await expenses.OpenAttachmentAsync(id, cancellationToken);
        return File(content, contentType, fileName);
    }

    [HttpGet("{id:int}/xml")]
    public async Task<IActionResult> Xml(int id, CancellationToken cancellationToken)
    {
        var (content, fileName) = await expenses.XmlAsync(id, cancellationToken);
        return File(content, "application/xml", fileName);
    }

    [HttpPost]
    [Authorize(Policy = AppPolicies.ExpensesWrite)]
    [RequestSizeLimit(4_000_000)]
    public async Task<ActionResult<ExpenseResponse>> Create([FromBody] UpsertExpenseRequest request, CancellationToken cancellationToken)
    {
        var created = await expenses.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = AppPolicies.ExpensesWrite)]
    [RequestSizeLimit(4_000_000)]
    public async Task<ActionResult<ExpenseResponse>> Update(int id, [FromBody] UpsertExpenseRequest request, CancellationToken cancellationToken)
        => Ok(await expenses.UpdateAsync(id, request, cancellationToken));

    [HttpPost("{id:int}/attachment")]
    [Authorize(Policy = AppPolicies.ExpensesWrite)]
    [RequestSizeLimit(ExpenseService.MaxAttachmentBytes + 1_000_000)]
    public async Task<ActionResult<ExpenseResponse>> Attach(int id, IFormFile? file, CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0) return BadRequest(new { message = "Selecciona el archivo del comprobante.", errorCode = "expenses.file_required" });
        await using var stream = file.OpenReadStream();
        return Ok(await expenses.AttachAsync(id, stream, file.FileName, cancellationToken));
    }

    [HttpPost("{id:int}/submit")]
    [Authorize(Policy = AppPolicies.ExpensesWrite)]
    public async Task<ActionResult<ExpenseResponse>> Submit(int id, CancellationToken cancellationToken)
        => Ok(await expenses.SubmitAsync(id, cancellationToken));

    [HttpPost("{id:int}/pay")]
    [Authorize(Policy = AppPolicies.ExpensesWrite)]
    public async Task<ActionResult<ExpenseResponse>> Pay(int id, [FromBody] PayExpenseRequest request, CancellationToken cancellationToken)
        => Ok(await expenses.PayAsync(id, request, cancellationToken));

    [HttpPost("{id:int}/cancel")]
    [Authorize(Policy = AppPolicies.ExpensesWrite)]
    public async Task<ActionResult<ExpenseResponse>> Cancel(int id, [FromBody] CancelPayablesDocumentRequest request, CancellationToken cancellationToken)
        => Ok(await expenses.CancelAsync(id, request, cancellationToken));
}

/// <summary>
/// Aprobación de gastos para cualquier usuario con sesión: el gerente de un departamento puede tener cualquier rol.
/// ExpenseService valida en cada llamada que el usuario pueda aprobar ese gasto (umbral, rol, departamento, no propio).
/// </summary>
[ApiController]
[Route("api/expenses")]
[Authorize]
public sealed class ExpenseApprovalsController(ExpenseService expenses) : ControllerBase
{
    /// <summary>Gastos enviados que el usuario puede aprobar.</summary>
    [HttpGet("approvals")]
    public async Task<ActionResult<IReadOnlyList<ExpenseResponse>>> Approvals(CancellationToken cancellationToken)
        => Ok(await expenses.PendingApprovalAsync(cancellationToken));

    [HttpGet("categories")]
    public async Task<ActionResult<IReadOnlyList<ExpenseCategoryResponse>>> Categories([FromQuery] bool includeInactive = false, CancellationToken cancellationToken = default)
        => Ok(await expenses.CategoriesAsync(includeInactive, cancellationToken));

    [HttpPost("{id:int}/approve")]
    [AllowReadOnlyRoles("Aprobar gastos por encima del umbral es función de Dirección y Administración.")]
    public async Task<ActionResult<ExpenseResponse>> Approve(int id, [FromBody] ExpenseDecisionRequest request, CancellationToken cancellationToken)
        => Ok(await expenses.ApproveAsync(id, request, cancellationToken));

    [HttpPost("{id:int}/reject")]
    [AllowReadOnlyRoles("Rechazar gastos es función de quien los aprueba, incluidas Dirección y Administración.")]
    public async Task<ActionResult<ExpenseResponse>> Reject(int id, [FromBody] ExpenseDecisionRequest request, CancellationToken cancellationToken)
        => Ok(await expenses.RejectAsync(id, request, cancellationToken));
}
