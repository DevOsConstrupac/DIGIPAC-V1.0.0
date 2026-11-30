using System.Security.Cryptography;
using Digipac.Data;
using Digipac.DTOs;
using Digipac.Errors;
using Digipac.Models;
using Digipac.Security;
using Microsoft.EntityFrameworkCore;

namespace Digipac.Services.Accounting;

public static class ExpenseActions
{
    public const string Edit = "edit";
    public const string Submit = "submit";
    public const string Approve = "approve";
    public const string Reject = "reject";
    public const string Pay = "pay";
    public const string Cancel = "cancel";
}

/// <summary>Archivo guardado: ruta relativa a App_Data y tamaño (la huella SHA-256 la calcula el servicio).</summary>
public sealed record StoredExpenseFile(string RelativePath, long SizeBytes);

/// <summary>Dónde viven los comprobantes de gastos (App_Data/expenses en el servidor; carpeta temporal en pruebas).</summary>
public interface IExpenseFileStore
{
    Task<StoredExpenseFile> SaveAsync(int expenseId, byte[] content, string extension, CancellationToken cancellationToken);
    Stream? Open(string relativePath);
    void TryDelete(string relativePath);
}

/// <summary>App_Data/expenses/{gasto}/{guid}.ext: fuera de la web, en el mismo volumen que las evidencias.</summary>
public sealed class AppDataExpenseFileStore(IWebHostEnvironment environment) : IExpenseFileStore
{
    public const string Folder = "expenses";

    private string Root => Path.Combine(environment.ContentRootPath, "App_Data");

    public async Task<StoredExpenseFile> SaveAsync(int expenseId, byte[] content, string extension, CancellationToken cancellationToken)
    {
        var relative = Path.Combine(Folder, expenseId.ToString(), $"{Guid.NewGuid():N}{extension}");
        var full = Path.Combine(Root, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        await using (var file = new FileStream(full, FileMode.CreateNew, FileAccess.Write, FileShare.None))
        {
            await file.WriteAsync(content, cancellationToken);
        }

        return new StoredExpenseFile(relative.Replace('\\', '/'), content.LongLength);
    }

    public Stream? Open(string relativePath)
    {
        var full = Safe(relativePath);
        return full is not null && File.Exists(full) ? File.OpenRead(full) : null;
    }

    public void TryDelete(string relativePath)
    {
        try
        {
            if (Safe(relativePath) is { } full) File.Delete(full);
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    /// <summary>Nunca se sale de App_Data/expenses aunque la ruta guardada fuera manipulada.</summary>
    private string? Safe(string relativePath)
    {
        var root = Path.GetFullPath(Path.Combine(Root, Folder)) + Path.DirectorySeparatorChar;
        var full = Path.GetFullPath(Path.Combine(Root, relativePath));
        return full.StartsWith(root, StringComparison.Ordinal) ? full : null;
    }
}

/// <summary>
/// Gastos: Borrador → Enviado → Aprobado / Rechazado → Pagado. Hasta el umbral (Expenses:DirectionThresholdMxn,
/// 5,000 MXN) aprueba el gerente del departamento o un Supervisor; por encima, Dirección o Administración. Nadie
/// aprueba lo que él mismo capturó o envió. Al pagar se registra la salida en tesorería y la póliza; cancelar un gasto
/// pagado revierte ambas.
/// </summary>
public sealed class ExpenseService(
    AppDbContext db,
    ICurrentUser currentUser,
    IBusinessClock clock,
    AccountingPostingService accounting,
    TreasuryService treasury,
    CompanyFiscalProfile company,
    IConfiguration configuration,
    IExpenseFileStore files)
{
    public const long MaxAttachmentBytes = 10 * 1024 * 1024;
    public const int RejectionNotesMinLength = 10;

    private static readonly string[] Writers = [AppRoles.IT, AppRoles.Accounting];
    private static readonly string[] Directors = [AppRoles.Administrator, AppRoles.Direction];

    public decimal DirectionThresholdMxn => configuration.GetValue("Expenses:DirectionThresholdMxn", 5000m);

    // ---------------------------------------------------------------- Categorías

    public async Task<IReadOnlyList<ExpenseCategoryResponse>> CategoriesAsync(bool includeInactive, CancellationToken cancellationToken)
    {
        var query = db.ExpenseCategories.AsNoTracking();
        if (!includeInactive) query = query.Where(item => item.IsActive);
        return await query.OrderBy(item => item.Name)
            .Select(item => new ExpenseCategoryResponse(item.Id, item.Code, item.Name, item.LedgerAccountCode, item.LedgerAccountName, item.IsDeductible, item.IsActive))
            .ToListAsync(cancellationToken);
    }

    public async Task<ExpenseCategoryResponse> UpsertCategoryAsync(int? id, UpsertExpenseCategoryRequest request, CancellationToken cancellationToken)
    {
        var code = request.Code.Trim().ToUpperInvariant();
        if (await db.ExpenseCategories.AnyAsync(item => item.Code == code && item.Id != (id ?? 0), cancellationToken))
        {
            throw new ConflictException($"Ya existe la categoría {code}.", "expenses.duplicate_category");
        }

        var category = id is { } existing
            ? await db.ExpenseCategories.FirstOrDefaultAsync(item => item.Id == existing, cancellationToken)
              ?? throw new NotFoundException($"No existe la categoría #{existing}.", "expenses.category_not_found")
            : db.ExpenseCategories.Add(new ExpenseCategory()).Entity;
        category.Code = code;
        category.Name = request.Name.Trim();
        category.LedgerAccountCode = request.LedgerAccountCode.Trim();
        category.LedgerAccountName = request.LedgerAccountName.Trim();
        category.IsDeductible = request.IsDeductible;
        category.IsActive = request.IsActive;
        await db.SaveChangesAsync(cancellationToken);
        return new ExpenseCategoryResponse(category.Id, category.Code, category.Name, category.LedgerAccountCode, category.LedgerAccountName,
            category.IsDeductible, category.IsActive);
    }

    // ---------------------------------------------------------------- Consulta

    public async Task<IReadOnlyList<ExpenseResponse>> ListAsync(string? status, int? warehouseId, int? departmentId, int? categoryId, DateTime? from, DateTime? to,
        string? search, CancellationToken cancellationToken)
    {
        var query = Query();
        if (!string.IsNullOrWhiteSpace(status))
        {
            query = Enum.TryParse<ExpenseStatus>(status, ignoreCase: true, out var parsed)
                ? query.Where(item => item.Status == parsed)
                : throw new BadRequestException($"Estatus desconocido: {status}.", "expenses.invalid_status");
        }

        if (warehouseId is { } warehouse) query = query.Where(item => item.WarehouseId == warehouse);
        if (departmentId is { } department) query = query.Where(item => item.DepartmentId == department);
        if (categoryId is { } category) query = query.Where(item => item.CategoryId == category);
        if (from is { } start) query = query.Where(item => item.ExpenseDate >= start.Date);
        if (to is { } end) query = query.Where(item => item.ExpenseDate <= end.Date);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var text = search.Trim();
            query = query.Where(item => item.Description.Contains(text) || item.PayeeName.Contains(text) || (item.Uuid != null && item.Uuid.Contains(text))
                                        || (item.PayeeRfc != null && item.PayeeRfc.Contains(text)));
        }

        var items = await query.OrderByDescending(item => item.ExpenseDate).ThenByDescending(item => item.Id).Take(500).ToListAsync(cancellationToken);
        return await ToResponsesAsync(items, cancellationToken);
    }

    /// <summary>Gastos enviados que el usuario actual puede aprobar (por rol, por umbral o como gerente del departamento).</summary>
    public async Task<IReadOnlyList<ExpenseResponse>> PendingApprovalAsync(CancellationToken cancellationToken)
    {
        var items = await Query().Where(item => item.Status == ExpenseStatus.Submitted)
            .OrderBy(item => item.SubmittedAtUtc).Take(500).ToListAsync(cancellationToken);
        var managed = await ManagedDepartmentsAsync(cancellationToken);
        return await ToResponsesAsync(items.Where(item => CanApprove(item, managed) is null).ToList(), cancellationToken);
    }

    public async Task<ExpenseResponse> GetAsync(int id, CancellationToken cancellationToken)
    {
        var expense = await Query().FirstOrDefaultAsync(item => item.Id == id, cancellationToken)
                      ?? throw new NotFoundException($"No existe el gasto #{id}.", "expenses.not_found");
        return (await ToResponsesAsync([expense], cancellationToken))[0];
    }

    public async Task<(Stream Content, string ContentType, string FileName)> OpenAttachmentAsync(int id, CancellationToken cancellationToken)
    {
        var expense = await db.Expenses.AsNoTracking().FirstOrDefaultAsync(item => item.Id == id, cancellationToken)
                      ?? throw new NotFoundException($"No existe el gasto #{id}.", "expenses.not_found");
        if (expense.AttachmentPath is null) throw new NotFoundException("El gasto no tiene comprobante adjunto.", "expenses.no_attachment");
        var stream = files.Open(expense.AttachmentPath)
                     ?? throw new NotFoundException("El archivo del comprobante no está disponible.", "expenses.attachment_missing");
        return (stream, expense.AttachmentContentType ?? "application/octet-stream", expense.AttachmentFileName ?? $"gasto-{expense.Id}");
    }

    public async Task<(byte[] Content, string FileName)> XmlAsync(int id, CancellationToken cancellationToken)
    {
        var expense = await db.Expenses.AsNoTracking().FirstOrDefaultAsync(item => item.Id == id, cancellationToken)
                      ?? throw new NotFoundException($"No existe el gasto #{id}.", "expenses.not_found");
        if (string.IsNullOrEmpty(expense.XmlContent)) throw new NotFoundException("El gasto no tiene XML CFDI.", "expenses.no_xml");
        return (System.Text.Encoding.UTF8.GetBytes(expense.XmlContent), $"{expense.Uuid ?? expense.Folio}.xml");
    }

    // ---------------------------------------------------------------- Captura

    public async Task<ExpenseResponse> CreateAsync(UpsertExpenseRequest request, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();
        var expense = new Expense { CreatedByUserId = userId, CreatedAtUtc = clock.UtcNow };
        await FillAsync(expense, request, cancellationToken);
        db.Expenses.Add(expense);
        await db.SaveChangesAsync(cancellationToken);
        return await GetAsync(expense.Id, cancellationToken);
    }

    public async Task<ExpenseResponse> UpdateAsync(int id, UpsertExpenseRequest request, CancellationToken cancellationToken)
    {
        var expense = await TrackedAsync(id, cancellationToken);
        if (expense.Status != ExpenseStatus.Draft) throw new ConflictException("Solo se edita un gasto en borrador.", "expenses.not_draft");
        await FillAsync(expense, request, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        return await GetAsync(id, cancellationToken);
    }

    /// <summary>Foto (JPG, PNG, WEBP) o PDF del comprobante, hasta 10 MB; se valida la firma real del archivo.</summary>
    public async Task<ExpenseResponse> AttachAsync(int id, Stream content, string? fileName, CancellationToken cancellationToken)
    {
        var expense = await TrackedAsync(id, cancellationToken);
        if (expense.Status != ExpenseStatus.Draft) throw new ConflictException("El comprobante se adjunta mientras el gasto está en borrador.", "expenses.not_draft");

        using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer, cancellationToken);
        if (buffer.Length == 0) throw new BadRequestException("Selecciona el archivo del comprobante.", "expenses.file_required");
        if (buffer.Length > MaxAttachmentBytes) throw new BadRequestException("El comprobante excede el tamaño máximo de 10 MB.", "expenses.file_too_large");
        var bytes = buffer.ToArray();
        var type = bytes.AsSpan().StartsWith("%PDF-"u8) ? ("application/pdf", ".pdf") : DeliveryEvidenceService.DetectImageType(bytes);
        if (type is not var (contentType, extension))
        {
            throw new BadRequestException("El comprobante debe ser una foto (JPG, PNG, WEBP) o un PDF.", "expenses.invalid_file");
        }

        var hash = Convert.ToHexString(SHA256.HashData(bytes));
        var duplicate = await db.Expenses.AsNoTracking()
            .Where(item => item.Id != id && item.AttachmentSha256 == hash && item.Status != ExpenseStatus.Cancelled && item.Status != ExpenseStatus.Rejected)
            .Select(item => new { item.Id, item.FolioPrefix }).FirstOrDefaultAsync(cancellationToken);
        if (duplicate is not null)
        {
            throw new ConflictException($"Este comprobante ya está en el gasto {Folios.Build(duplicate.FolioPrefix, FolioTypes.Expense, duplicate.Id)}.",
                "expenses.duplicate_attachment");
        }

        var stored = await files.SaveAsync(expense.Id, bytes, extension, cancellationToken);
        var previous = expense.AttachmentPath;
        expense.AttachmentPath = stored.RelativePath;
        expense.AttachmentFileName = Truncate(Path.GetFileName(string.IsNullOrWhiteSpace(fileName) ? $"comprobante{extension}" : fileName), 255);
        expense.AttachmentContentType = contentType;
        expense.AttachmentSizeBytes = stored.SizeBytes;
        expense.AttachmentSha256 = hash;
        if (expense.VoucherKind == ExpenseVoucherKind.None) expense.VoucherKind = ExpenseVoucherKind.Ticket;
        await db.SaveChangesAsync(cancellationToken);
        if (previous is not null) files.TryDelete(previous);
        return await GetAsync(id, cancellationToken);
    }

    // ---------------------------------------------------------------- Flujo

    public async Task<ExpenseResponse> SubmitAsync(int id, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();
        var expense = await TrackedAsync(id, cancellationToken);
        if (expense.Status != ExpenseStatus.Draft) throw new ConflictException("Solo se envía un gasto en borrador.", "expenses.not_draft");
        if (expense.VoucherKind == ExpenseVoucherKind.None)
        {
            throw new BusinessRuleException("Adjunta el comprobante (XML CFDI, foto o PDF) antes de enviar el gasto.", "expenses.voucher_required");
        }

        expense.Status = ExpenseStatus.Submitted;
        expense.RequiredApproval = expense.TotalMxn > DirectionThresholdMxn ? ExpenseApprovalLevel.Direction : ExpenseApprovalLevel.Manager;
        expense.SubmittedAtUtc = clock.UtcNow;
        expense.SubmittedByUserId = userId;
        await db.SaveChangesAsync(cancellationToken);
        return await GetAsync(id, cancellationToken);
    }

    public async Task<ExpenseResponse> ApproveAsync(int id, ExpenseDecisionRequest request, CancellationToken cancellationToken) =>
        await ReviewAsync(id, request, approve: true, cancellationToken);

    public async Task<ExpenseResponse> RejectAsync(int id, ExpenseDecisionRequest request, CancellationToken cancellationToken)
    {
        if ((request.Notes?.Trim().Length ?? 0) < RejectionNotesMinLength)
        {
            throw new BadRequestException($"Indica el motivo del rechazo (al menos {RejectionNotesMinLength} caracteres).", "expenses.rejection_notes_required");
        }

        return await ReviewAsync(id, request, approve: false, cancellationToken);
    }

    public async Task<ExpenseResponse> PayAsync(int id, PayExpenseRequest request, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();
        var expense = await TrackedAsync(id, cancellationToken);
        if (expense.Status != ExpenseStatus.Approved) throw new ConflictException("Solo se paga un gasto aprobado.", "expenses.not_approved");
        var account = await treasury.RequireAccountAsync(request.TreasuryAccountId, expense.Currency, cancellationToken);
        var date = (request.PaymentDate ?? clock.Today).Date;
        if (date > clock.Today) throw new BadRequestException("La fecha de pago no puede ser futura.", "expenses.future_payment_date");
        await EnsureOpenPeriodAsync(date, cancellationToken);
        await EnsureOpenPeriodAsync(clock.Today, cancellationToken);

        expense.TreasuryAccountId = account.Id;
        expense.PaymentReference = Clean(request.PaymentReference);
        expense.PaidAtUtc = clock.UtcNow;
        expense.PaidByUserId = userId;
        expense.Status = ExpenseStatus.Paid;

        await using var transaction = await BeginAsync(cancellationToken);
        await treasury.RecordAsync(account, TreasuryMovementKind.Expense, -expense.Total, date, $"Gasto {expense.Folio}: {expense.Description}",
            expense.PaymentReference ?? expense.Uuid, TreasurySources.Expense, expense.Id, userId, cancellationToken: cancellationToken);
        accounting.PostExpense(expense, TreasuryService.Ledger(account), userId);
        await db.SaveChangesAsync(cancellationToken);
        if (transaction is not null) await transaction.CommitAsync(cancellationToken);
        return await GetAsync(id, cancellationToken);
    }

    /// <summary>Cancela un gasto no pagado, o uno pagado revirtiendo su salida de tesorería y su póliza.</summary>
    public async Task<ExpenseResponse> CancelAsync(int id, CancelPayablesDocumentRequest request, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();
        var expense = await TrackedAsync(id, cancellationToken);
        if (expense.Status is ExpenseStatus.Cancelled or ExpenseStatus.Rejected)
        {
            throw new ConflictException($"El gasto {expense.Folio} ya está {(expense.Status == ExpenseStatus.Cancelled ? "cancelado" : "rechazado")}.", "expenses.not_cancellable");
        }

        var reason = request.Reason.Trim();
        await using var transaction = await BeginAsync(cancellationToken);
        if (expense.Status == ExpenseStatus.Paid)
        {
            await EnsureOpenPeriodAsync(clock.Today, cancellationToken);
            await treasury.ReverseSourceAsync(TreasurySources.Expense, expense.Id, reason, userId, cancellationToken);
            await accounting.ReverseAsync(AccountingSources.Expense, expense.Id, AccountingSources.TreasuryReversal, reason, userId, cancellationToken);
        }

        expense.Status = ExpenseStatus.Cancelled;
        expense.CancelledAtUtc = clock.UtcNow;
        expense.CancelledByUserId = userId;
        expense.CancellationReason = reason;
        await db.SaveChangesAsync(cancellationToken);
        if (transaction is not null) await transaction.CommitAsync(cancellationToken);
        return await GetAsync(id, cancellationToken);
    }

    // ---------------------------------------------------------------- Internos

    private async Task<ExpenseResponse> ReviewAsync(int id, ExpenseDecisionRequest request, bool approve, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();
        var expense = await TrackedAsync(id, cancellationToken);
        if (expense.Status != ExpenseStatus.Submitted) throw new ConflictException("El gasto no está pendiente de aprobación.", "expenses.not_submitted");
        if (CanApprove(expense, await ManagedDepartmentsAsync(cancellationToken)) is { } problem)
        {
            throw new ForbiddenException(problem.Message, problem.Code);
        }

        expense.Status = approve ? ExpenseStatus.Approved : ExpenseStatus.Rejected;
        expense.ReviewedByUserId = userId;
        expense.ReviewedAtUtc = clock.UtcNow;
        expense.ReviewNotes = Clean(request.Notes);
        await db.SaveChangesAsync(cancellationToken);
        return await GetAsync(id, cancellationToken);
    }

    /// <summary>Null si el usuario actual puede aprobar el gasto; si no, el motivo.</summary>
    private (string Message, string Code)? CanApprove(Expense expense, IReadOnlySet<int> managedDepartments)
    {
        var userId = currentUser.Id;
        if (userId is null) return ("Inicia sesión.", "auth.required");
        if (userId == expense.CreatedByUserId || userId == expense.SubmittedByUserId)
        {
            return ("No puedes aprobar un gasto que tú capturaste o enviaste.", "expenses.self_approval");
        }

        if (currentUser.IsInAnyRole(Directors)) return null;
        if (expense.RequiredApproval == ExpenseApprovalLevel.Direction)
        {
            return ($"El gasto supera {DirectionThresholdMxn:C} MXN: lo aprueba Dirección o Administración.", "expenses.direction_required");
        }

        if (currentUser.IsInRole(AppRoles.Supervisor)) return null;
        return expense.DepartmentId is { } department && managedDepartments.Contains(department)
            ? null
            : ("Lo aprueba el gerente del departamento, un Supervisor o Dirección.", "expenses.not_approver");
    }

    private async Task<IReadOnlySet<int>> ManagedDepartmentsAsync(CancellationToken cancellationToken)
    {
        var userId = currentUser.Id;
        if (userId is null) return new HashSet<int>();
        return (await db.Set<Department>().AsNoTracking().Where(item => item.ManagerUserId == userId && item.IsActive)
            .Select(item => item.Id).ToListAsync(cancellationToken)).ToHashSet();
    }

    private async Task FillAsync(Expense expense, UpsertExpenseRequest request, CancellationToken cancellationToken)
    {
        var warehouse = await db.Warehouses.AsNoTracking().FirstOrDefaultAsync(item => item.Id == request.WarehouseId, cancellationToken)
                        ?? throw new NotFoundException($"No existe el almacén #{request.WarehouseId}.", "expenses.warehouse_not_found");
        var category = await db.ExpenseCategories.FirstOrDefaultAsync(item => item.Id == request.CategoryId, cancellationToken)
                       ?? throw new NotFoundException($"No existe la categoría #{request.CategoryId}.", "expenses.category_not_found");
        if (!category.IsActive) throw new BusinessRuleException($"La categoría {category.Name} está inactiva.", "expenses.category_inactive");
        if (request.DepartmentId is { } departmentId)
        {
            var department = await db.Set<Department>().AsNoTracking().FirstOrDefaultAsync(item => item.Id == departmentId, cancellationToken)
                             ?? throw new NotFoundException($"No existe el departamento #{departmentId}.", "expenses.department_not_found");
            if (department.WarehouseId != warehouse.Id)
            {
                throw new BusinessRuleException($"El departamento {department.Name} es de otra sucursal.", "expenses.department_other_warehouse");
            }
        }

        expense.WarehouseId = warehouse.Id;
        expense.FolioPrefix ??= warehouse.FolioPrefix;
        expense.DepartmentId = request.DepartmentId;
        expense.CategoryId = category.Id;
        expense.Category = category;
        expense.Description = request.Description.Trim();
        expense.Notes = Clean(request.Notes);

        if (!string.IsNullOrWhiteSpace(request.Xml))
        {
            var cfdi = SupplierCfdiReader.Read(request.Xml);
            if (!string.Equals(cfdi.ReceiverRfc, company.Rfc, StringComparison.OrdinalIgnoreCase))
            {
                throw new BusinessRuleException($"El CFDI está a nombre de {cfdi.ReceiverRfc}, no de la empresa ({company.Rfc}).", "expenses.xml_receiver_mismatch");
            }

            var uuid = cfdi.Uuid.ToUpperInvariant();
            var usedByExpense = await db.Expenses.AnyAsync(item => item.Id != expense.Id && item.Uuid == uuid && item.Status != ExpenseStatus.Cancelled
                                                                   && item.Status != ExpenseStatus.Rejected, cancellationToken);
            var usedByInvoice = await db.SupplierInvoices.AnyAsync(item => item.Uuid == uuid && item.Status != SupplierInvoiceStatus.Cancelled
                                                                           && item.Status != SupplierInvoiceStatus.Rejected, cancellationToken);
            if (usedByExpense || usedByInvoice)
            {
                throw new ConflictException($"El CFDI {uuid} ya está registrado como {(usedByExpense ? "gasto" : "factura de proveedor")}.", "expenses.duplicate_uuid");
            }

            var currency = Currencies.Normalize(cfdi.Currency);
            if (!Currencies.IsSupported(currency)) throw new BadRequestException($"Moneda no soportada: {currency}.", "expenses.currency_not_supported");
            expense.VoucherKind = ExpenseVoucherKind.Cfdi;
            expense.Uuid = uuid;
            expense.XmlContent = request.Xml.TrimStart('﻿');
            expense.PayeeName = Truncate(cfdi.IssuerName, 250);
            expense.PayeeRfc = cfdi.IssuerRfc;
            expense.ExpenseDate = cfdi.IssueDate.Date;
            expense.Currency = currency;
            expense.ExchangeRate = Rate(currency, cfdi.ExchangeRate ?? request.ExchangeRate);
            expense.Subtotal = cfdi.Subtotal - cfdi.Discount;
            expense.TaxAmount = cfdi.TaxTransferred;
            expense.WithheldVat = cfdi.WithheldVat;
            expense.WithheldIsr = cfdi.WithheldIsr;
        }
        else
        {
            if (request.Subtotal is not > 0) throw new BadRequestException("Captura el importe del gasto.", "expenses.amount_required");
            if (string.IsNullOrWhiteSpace(request.PayeeName)) throw new BadRequestException("Indica a quién se pagó.", "expenses.payee_required");
            var currency = Currencies.Normalize(request.Currency);
            if (!Currencies.IsSupported(currency)) throw new BadRequestException($"Moneda no soportada: {currency}.", "expenses.currency_not_supported");
            if (expense.VoucherKind == ExpenseVoucherKind.Cfdi)
            {
                expense.VoucherKind = expense.AttachmentPath is null ? ExpenseVoucherKind.None : ExpenseVoucherKind.Ticket;
                expense.Uuid = null;
                expense.XmlContent = null;
            }

            expense.PayeeName = request.PayeeName.Trim();
            expense.PayeeRfc = Clean(request.PayeeRfc)?.ToUpperInvariant();
            expense.ExpenseDate = (request.ExpenseDate ?? clock.Today).Date;
            expense.Currency = currency;
            expense.ExchangeRate = Rate(currency, request.ExchangeRate);
            expense.Subtotal = Money(request.Subtotal.Value);
            expense.TaxAmount = Money(request.TaxAmount ?? 0m);
            expense.WithheldVat = Money(request.WithheldVat ?? 0m);
            expense.WithheldIsr = Money(request.WithheldIsr ?? 0m);
        }

        if (expense.ExpenseDate > clock.Today) throw new BadRequestException("La fecha del gasto no puede ser futura.", "expenses.future_date");
        expense.Total = expense.Subtotal + expense.TaxAmount - expense.WithheldVat - expense.WithheldIsr;
        if (expense.Total <= 0) throw new BadRequestException("El total del gasto debe ser mayor que cero.", "expenses.invalid_total");
        expense.TotalMxn = AccountingPostingService.ExpenseMxn(expense).Paid;
        expense.IsDeductible = expense.VoucherKind == ExpenseVoucherKind.Cfdi && category.IsDeductible;
    }

    private async Task<List<ExpenseResponse>> ToResponsesAsync(IReadOnlyList<Expense> expenses, CancellationToken cancellationToken)
    {
        var warehouseIds = expenses.Select(item => item.WarehouseId).Distinct().ToList();
        var warehouses = await db.Warehouses.AsNoTracking().Where(item => warehouseIds.Contains(item.Id)).ToDictionaryAsync(item => item.Id, item => item.Name, cancellationToken);
        var departmentIds = expenses.Where(item => item.DepartmentId != null).Select(item => item.DepartmentId!.Value).Distinct().ToList();
        var departments = await db.Set<Department>().AsNoTracking().Where(item => departmentIds.Contains(item.Id))
            .ToDictionaryAsync(item => item.Id, item => item.Name, cancellationToken);
        var ids = expenses.Select(item => item.Id).ToList();
        var movements = (await db.TreasuryMovements.AsNoTracking()
                .Where(item => item.SourceType == TreasurySources.Expense && item.SourceId != null && ids.Contains(item.SourceId.Value) && item.Kind == TreasuryMovementKind.Expense)
                .ToListAsync(cancellationToken))
            .GroupBy(item => item.SourceId!.Value).ToDictionary(group => group.Key, group => group.First().Folio);
        var textIds = ids.Select(item => item.ToString()).ToList();
        var entries = (await db.AccountingEntries.AsNoTracking().Where(item => item.SourceType == AccountingSources.Expense && textIds.Contains(item.SourceId))
                .Select(item => new { item.Id, item.Type, item.SourceId }).ToListAsync(cancellationToken))
            .GroupBy(item => item.SourceId).ToDictionary(group => group.Key, group => new AccountingEntry { Id = group.First().Id, Type = group.First().Type }.Folio);
        var managed = await ManagedDepartmentsAsync(cancellationToken);
        var canWrite = currentUser.IsInAnyRole(Writers);

        return expenses.Select(item =>
        {
            var actions = new List<string>();
            if (canWrite && item.Status == ExpenseStatus.Draft) actions.AddRange([ExpenseActions.Edit, ExpenseActions.Submit]);
            if (item.Status == ExpenseStatus.Submitted && CanApprove(item, managed) is null) actions.AddRange([ExpenseActions.Approve, ExpenseActions.Reject]);
            if (canWrite && item.Status == ExpenseStatus.Approved) actions.Add(ExpenseActions.Pay);
            if (canWrite && item.Status is ExpenseStatus.Draft or ExpenseStatus.Submitted or ExpenseStatus.Approved or ExpenseStatus.Paid) actions.Add(ExpenseActions.Cancel);
            return new ExpenseResponse(item.Id, item.Folio, item.WarehouseId, warehouses.GetValueOrDefault(item.WarehouseId), item.DepartmentId,
                item.DepartmentId is { } department ? departments.GetValueOrDefault(department) : null, item.CategoryId, item.Category.Name, item.Description,
                item.ExpenseDate, item.PayeeName, item.PayeeRfc, item.Currency, item.ExchangeRate, item.Subtotal, item.TaxAmount, item.WithheldVat,
                item.WithheldIsr, item.Total, item.TotalMxn, item.VoucherKind.ToString(), item.Uuid, !string.IsNullOrEmpty(item.XmlContent),
                item.AttachmentPath is not null, item.AttachmentFileName, item.IsDeductible, item.Status.ToString(), item.RequiredApproval.ToString(),
                item.SubmittedAtUtc, item.SubmittedByUserId, item.ReviewedByUserId, item.ReviewedAtUtc, item.ReviewNotes, item.TreasuryAccountId,
                item.TreasuryAccount?.Name, item.PaymentReference, item.PaidAtUtc, movements.GetValueOrDefault(item.Id),
                entries.GetValueOrDefault(item.Id.ToString()), item.Notes, item.CreatedByUserId, item.CreatedAtUtc, item.CancellationReason, actions);
        }).ToList();
    }

    private IQueryable<Expense> Query() => db.Expenses.AsNoTracking().Include(item => item.Category).Include(item => item.TreasuryAccount);

    private async Task<Expense> TrackedAsync(int id, CancellationToken cancellationToken) =>
        await db.Expenses.Include(item => item.Category).FirstOrDefaultAsync(item => item.Id == id, cancellationToken)
        ?? throw new NotFoundException($"No existe el gasto #{id}.", "expenses.not_found");

    private static decimal Rate(string currency, decimal? requested) =>
        currency == Currencies.Mxn
            ? 1m
            : requested is > 0 ? requested.Value : throw new BadRequestException($"Indica el tipo de cambio para {currency}.", "expenses.exchange_rate_required");

    private async Task EnsureOpenPeriodAsync(DateTime date, CancellationToken cancellationToken)
    {
        if (await db.AccountingPeriodCloses.AnyAsync(item => item.Year == date.Year && item.Month == date.Month, cancellationToken))
        {
            throw new ConflictException($"El periodo {date:MM/yyyy} está cerrado: no admite pagos de gastos.", "period.closed");
        }
    }

    private async Task<Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction?> BeginAsync(CancellationToken cancellationToken) =>
        db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(cancellationToken) : null;

    private static decimal Money(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string Truncate(string value, int length) => value.Length > length ? value[..length] : value;
}
