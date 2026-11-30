using Digipac.Data;
using Digipac.DTOs;
using Digipac.Errors;
using Digipac.Models;
using Digipac.Security;
using Microsoft.EntityFrameworkCore;

namespace Digipac.Services.Accounting;

/// <summary>
/// Tesorería: cuentas (bancos, caja chica, fondo de caja) y su libro inmutable de movimientos. Los pagos a proveedor y
/// los gastos registran su salida aquí; los traspasos (y la reposición de caja chica) mueven saldo entre cuentas. Un
/// error nunca se edita: se revierte con un movimiento de signo contrario y su póliza se revierte también.
/// </summary>
public sealed class TreasuryService(AppDbContext db, ICurrentUser currentUser, IBusinessClock clock, AccountingPostingService accounting)
{
    private static readonly HashSet<string> ManualSources = [TreasurySources.Manual, TreasurySources.Transfer];

    // ---------------------------------------------------------------- Cuentas

    public async Task<IReadOnlyList<TreasuryAccountResponse>> ListAccountsAsync(bool includeInactive, CancellationToken cancellationToken)
    {
        var query = db.TreasuryAccounts.AsNoTracking();
        if (!includeInactive) query = query.Where(item => item.IsActive);
        var accounts = await query.OrderBy(item => item.Kind).ThenBy(item => item.Code).ToListAsync(cancellationToken);
        return await ToAccountResponsesAsync(accounts, cancellationToken);
    }

    public async Task<TreasuryAccountResponse> GetAccountAsync(int id, CancellationToken cancellationToken)
    {
        var account = await db.TreasuryAccounts.AsNoTracking().FirstOrDefaultAsync(item => item.Id == id, cancellationToken)
                      ?? throw new NotFoundException($"No existe la cuenta de tesorería #{id}.", "treasury.account_not_found");
        return (await ToAccountResponsesAsync([account], cancellationToken))[0];
    }

    public async Task<TreasuryAccountResponse> CreateAccountAsync(UpsertTreasuryAccountRequest request, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();
        var code = request.Code.Trim().ToUpperInvariant();
        if (await db.TreasuryAccounts.AnyAsync(item => item.Code == code, cancellationToken))
        {
            throw new ConflictException($"Ya existe una cuenta de tesorería con la clave {code}.", "treasury.duplicate_code");
        }

        var currency = Currencies.Normalize(request.Currency);
        if (!Currencies.IsSupported(currency)) throw new BadRequestException($"Moneda no soportada: {currency}.", "treasury.currency_not_supported");
        var cash = request.Kind is TreasuryAccountKind.PettyCash or TreasuryAccountKind.CashFund;
        if (cash && currency != Currencies.Mxn) throw new BadRequestException("La caja chica y el fondo de caja se manejan en MXN.", "treasury.cash_currency");
        if (cash && request.WarehouseId is null) throw new BadRequestException("Indica la sucursal de la caja.", "treasury.warehouse_required");
        if (request.WarehouseId is { } warehouseId && !await db.Warehouses.AnyAsync(item => item.Id == warehouseId, cancellationToken))
        {
            throw new NotFoundException($"No existe el almacén #{warehouseId}.", "treasury.warehouse_not_found");
        }

        var ledger = DefaultLedger(request.Kind, currency);
        var account = new TreasuryAccount
        {
            Code = code,
            Name = request.Name.Trim(),
            Kind = request.Kind,
            WarehouseId = request.WarehouseId,
            Currency = currency,
            BankName = Clean(request.BankName),
            BankAccount = ValidBankAccount(request.BankAccount, request.Kind, currency),
            LedgerAccountCode = Clean(request.LedgerAccountCode) ?? ledger.Code,
            LedgerAccountName = Clean(request.LedgerAccountName) ?? ledger.Name,
            FundAmount = cash ? Money(request.FundAmount) : 0m,
            CustodianUserId = Clean(request.CustodianUserId),
            Notes = Clean(request.Notes),
            CreatedByUserId = userId,
            CreatedAtUtc = clock.UtcNow,
        };

        await using var transaction = await BeginAsync(cancellationToken);
        db.TreasuryAccounts.Add(account);
        await db.SaveChangesAsync(cancellationToken);
        if (request.OpeningBalance is > 0 and var opening)
        {
            var date = (request.OpeningDate ?? clock.Today).Date;
            if (date > clock.Today) throw new BadRequestException("La fecha del saldo inicial no puede ser futura.", "treasury.future_date");
            await RecordAsync(account, TreasuryMovementKind.OpeningBalance, Money(opening), date, "Saldo inicial", null, TreasurySources.Manual, null, userId,
                cancellationToken: cancellationToken);
            await db.SaveChangesAsync(cancellationToken);
        }

        if (transaction is not null) await transaction.CommitAsync(cancellationToken);
        return await GetAccountAsync(account.Id, cancellationToken);
    }

    /// <summary>Tipo, moneda y sucursal no cambian una vez creada; la cuenta contable solo mientras no tenga movimientos con póliza.</summary>
    public async Task<TreasuryAccountResponse> UpdateAccountAsync(int id, UpsertTreasuryAccountRequest request, CancellationToken cancellationToken)
    {
        var account = await db.TreasuryAccounts.FirstOrDefaultAsync(item => item.Id == id, cancellationToken)
                      ?? throw new NotFoundException($"No existe la cuenta de tesorería #{id}.", "treasury.account_not_found");
        var currency = Currencies.Normalize(request.Currency ?? account.Currency);
        if (request.Kind != account.Kind || currency != account.Currency || request.WarehouseId != account.WarehouseId)
        {
            throw new BusinessRuleException("El tipo, la moneda y la sucursal de una cuenta no se cambian: da de alta otra cuenta.", "treasury.immutable_fields");
        }

        var code = request.Code.Trim().ToUpperInvariant();
        if (code != account.Code && await db.TreasuryAccounts.AnyAsync(item => item.Code == code && item.Id != id, cancellationToken))
        {
            throw new ConflictException($"Ya existe una cuenta de tesorería con la clave {code}.", "treasury.duplicate_code");
        }

        var ledgerCode = Clean(request.LedgerAccountCode) ?? account.LedgerAccountCode;
        if (ledgerCode != account.LedgerAccountCode
            && await db.TreasuryMovements.AnyAsync(item => item.TreasuryAccountId == id && item.Kind != TreasuryMovementKind.OpeningBalance, cancellationToken))
        {
            throw new BusinessRuleException("La cuenta ya tiene movimientos con póliza: su cuenta contable no se cambia.", "treasury.ledger_locked");
        }

        account.Code = code;
        account.Name = request.Name.Trim();
        account.BankName = Clean(request.BankName);
        if (!string.IsNullOrWhiteSpace(request.BankAccount)) account.BankAccount = ValidBankAccount(request.BankAccount, account.Kind, account.Currency);
        account.LedgerAccountCode = ledgerCode;
        account.LedgerAccountName = Clean(request.LedgerAccountName) ?? account.LedgerAccountName;
        account.FundAmount = account.IsCash ? Money(request.FundAmount) : 0m;
        account.CustodianUserId = Clean(request.CustodianUserId);
        account.Notes = Clean(request.Notes);
        account.UpdatedAtUtc = clock.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return await GetAccountAsync(id, cancellationToken);
    }

    public async Task<TreasuryAccountResponse> SetActiveAsync(int id, bool active, CancellationToken cancellationToken)
    {
        var account = await db.TreasuryAccounts.FirstOrDefaultAsync(item => item.Id == id, cancellationToken)
                      ?? throw new NotFoundException($"No existe la cuenta de tesorería #{id}.", "treasury.account_not_found");
        if (!active && account.Balance != 0)
        {
            throw new BusinessRuleException($"La cuenta tiene saldo {account.Balance:0.00} {account.Currency}: traspásalo antes de darla de baja.", "treasury.balance_not_zero");
        }

        account.IsActive = active;
        account.UpdatedAtUtc = clock.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return await GetAccountAsync(id, cancellationToken);
    }

    // ---------------------------------------------------------------- Libro

    public async Task<TreasuryLedgerResponse> LedgerAsync(int accountId, DateTime? from, DateTime? to, CancellationToken cancellationToken)
    {
        var account = await GetAccountAsync(accountId, cancellationToken);
        var today = clock.Today;
        var start = (from ?? new DateTime(today.Year, today.Month, 1)).Date;
        var end = (to ?? today).Date;
        if (end < start) (start, end) = (end, start);

        var opening = await db.TreasuryMovements.Where(item => item.TreasuryAccountId == accountId && item.MovementDate < start)
            .SumAsync(item => (decimal?)item.Amount, cancellationToken) ?? 0m;
        var movements = await db.TreasuryMovements.AsNoTracking().Include(item => item.TreasuryAccount)
            .Where(item => item.TreasuryAccountId == accountId && item.MovementDate >= start && item.MovementDate <= end)
            .OrderBy(item => item.MovementDate).ThenBy(item => item.Id).Take(2000).ToListAsync(cancellationToken);
        var inflows = movements.Where(item => item.Amount > 0).Sum(item => item.Amount);
        var outflows = -movements.Where(item => item.Amount < 0).Sum(item => item.Amount);
        return new TreasuryLedgerResponse(account, start, end, opening, inflows, outflows, opening + inflows - outflows,
            await ToMovementResponsesAsync(movements, cancellationToken));
    }

    // ---------------------------------------------------------------- Movimientos manuales y traspasos

    public async Task<TreasuryMovementResponse> ManualAsync(int accountId, ManualTreasuryMovementRequest request, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();
        if (request.Kind is not (TreasuryMovementKind.Deposit or TreasuryMovementKind.Withdrawal))
        {
            throw new BadRequestException("Un movimiento manual es un depósito o un retiro.", "treasury.invalid_kind");
        }

        var account = await RequireAccountAsync(accountId, null, cancellationToken);
        var date = await ValidDateAsync(request.MovementDate, cancellationToken);
        var amount = Money(request.Amount);
        var amountMxn = account.Currency == Currencies.Mxn
            ? amount
            : request.ExchangeRate is > 0 and var rate ? Money(amount * rate)
                : throw new BadRequestException($"Indica el tipo de cambio para {account.Currency}.", "treasury.exchange_rate_required");
        var counterpart = new LedgerAccount(request.CounterpartAccountCode.Trim(), request.CounterpartAccountName.Trim());
        if (counterpart.Code == account.LedgerAccountCode)
        {
            throw new BadRequestException("La contrapartida no puede ser la misma cuenta contable de la cuenta de tesorería.", "treasury.same_counterpart");
        }

        await using var transaction = await BeginAsync(cancellationToken);
        var movement = await RecordAsync(account, request.Kind, request.Kind == TreasuryMovementKind.Deposit ? amount : -amount, date, request.Description.Trim(),
            Clean(request.Reference), TreasurySources.Manual, null, userId, counterpart: counterpart, cancellationToken: cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        accounting.PostTreasuryManual(movement, Ledger(account), counterpart, amountMxn, account.WarehouseId, userId);
        await db.SaveChangesAsync(cancellationToken);
        if (transaction is not null) await transaction.CommitAsync(cancellationToken);
        return await GetMovementAsync(movement.Id, cancellationToken);
    }

    /// <summary>Traspaso entre cuentas de la misma moneda. Si el destino es una caja chica, la entrada es una reposición.</summary>
    public async Task<TreasuryTransferResponse> TransferAsync(TreasuryTransferRequest request, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();
        if (request.FromAccountId == request.ToAccountId) throw new BadRequestException("El origen y el destino deben ser distintos.", "treasury.same_account");
        var from = await RequireAccountAsync(request.FromAccountId, null, cancellationToken);
        var to = await RequireAccountAsync(request.ToAccountId, from.Currency, cancellationToken);
        if (from.Currency != Currencies.Mxn && from.LedgerAccountCode != to.LedgerAccountCode)
        {
            throw new BusinessRuleException("Un traspaso en USD solo se registra entre cuentas con la misma cuenta contable; regístralo con póliza manual.",
                "treasury.foreign_transfer");
        }

        var date = await ValidDateAsync(request.MovementDate, cancellationToken);
        var amount = Money(request.Amount);
        var replenishment = to.Kind == TreasuryAccountKind.PettyCash;
        var description = Clean(request.Description) ?? (replenishment ? $"Reposición de {to.Name} desde {from.Name}" : $"Traspaso de {from.Name} a {to.Name}");
        var group = Guid.NewGuid();
        var reference = Clean(request.Reference);

        await using var transaction = await BeginAsync(cancellationToken);
        var outgoing = await RecordAsync(from, TreasuryMovementKind.TransferOut, -amount, date, description, reference, TreasurySources.Transfer, null, userId,
            group, cancellationToken: cancellationToken);
        var incoming = await RecordAsync(to, replenishment ? TreasuryMovementKind.Replenishment : TreasuryMovementKind.TransferIn, amount, date, description,
            reference, TreasurySources.Transfer, null, userId, group, cancellationToken: cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        accounting.PostTreasuryTransfer(outgoing, Ledger(from), Ledger(to), amount, to.WarehouseId ?? from.WarehouseId, userId);
        await db.SaveChangesAsync(cancellationToken);
        if (transaction is not null) await transaction.CommitAsync(cancellationToken);
        return new TreasuryTransferResponse(await GetMovementAsync(outgoing.Id, cancellationToken), await GetMovementAsync(incoming.Id, cancellationToken));
    }

    /// <summary>Revierte un movimiento manual o un traspaso (las dos patas). Pagos y gastos se revierten cancelando su documento.</summary>
    public async Task<IReadOnlyList<TreasuryMovementResponse>> ReverseAsync(int movementId, ReverseTreasuryMovementRequest request, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();
        var movement = await db.TreasuryMovements.AsNoTracking().FirstOrDefaultAsync(item => item.Id == movementId, cancellationToken)
                       ?? throw new NotFoundException($"No existe el movimiento de tesorería #{movementId}.", "treasury.movement_not_found");
        if (movement.SourceType is null || !ManualSources.Contains(movement.SourceType) || movement.Kind is TreasuryMovementKind.Reversal or TreasuryMovementKind.OpeningBalance)
        {
            throw new BusinessRuleException("Este movimiento se revierte cancelando el pago o el gasto que lo originó.", "treasury.not_reversible");
        }

        var legs = movement.TransferGroup is { } group
            ? await db.TreasuryMovements.AsNoTracking().Where(item => item.TransferGroup == group && item.Kind != TreasuryMovementKind.Reversal)
                .OrderBy(item => item.Id).ToListAsync(cancellationToken)
            : [movement];

        await using var transaction = await BeginAsync(cancellationToken);
        var reversals = await ReverseMovementsAsync(legs, request.Reason.Trim(), userId, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        await accounting.ReverseAsync(AccountingSources.Treasury, legs[0].Id, AccountingSources.TreasuryReversal, request.Reason.Trim(), userId, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        if (transaction is not null) await transaction.CommitAsync(cancellationToken);
        return await ToMovementResponsesAsync(await db.TreasuryMovements.AsNoTracking().Include(item => item.TreasuryAccount)
            .Where(item => reversals.Select(reversal => reversal.Id).Contains(item.Id)).ToListAsync(cancellationToken), cancellationToken);
    }

    public async Task<TreasuryMovementResponse> GetMovementAsync(int id, CancellationToken cancellationToken)
    {
        var movement = await db.TreasuryMovements.AsNoTracking().Include(item => item.TreasuryAccount).FirstOrDefaultAsync(item => item.Id == id, cancellationToken)
                       ?? throw new NotFoundException($"No existe el movimiento de tesorería #{id}.", "treasury.movement_not_found");
        return (await ToMovementResponsesAsync([movement], cancellationToken))[0];
    }

    // ---------------------------------------------------------------- Uso desde pagos a proveedor y gastos

    /// <summary>Cuenta activa (rastreada) y, si se indica, de la moneda pedida.</summary>
    public async Task<TreasuryAccount> RequireAccountAsync(int id, string? currency, CancellationToken cancellationToken)
    {
        var account = await db.TreasuryAccounts.FirstOrDefaultAsync(item => item.Id == id, cancellationToken)
                      ?? throw new NotFoundException($"No existe la cuenta de tesorería #{id}.", "treasury.account_not_found");
        if (!account.IsActive) throw new BusinessRuleException($"La cuenta {account.Name} está dada de baja.", "treasury.account_inactive");
        if (currency is not null && account.Currency != currency)
        {
            throw new BusinessRuleException($"La cuenta {account.Name} es en {account.Currency} y el documento en {currency}.", "treasury.currency_mismatch");
        }

        return account;
    }

    /// <summary>
    /// Agrega un movimiento (sin guardar) y actualiza el saldo de la cuenta. Las cajas nunca quedan en negativo; la
    /// concurrencia la cuida el RowVersion de la cuenta (dos salidas simultáneas: una recibe 409).
    /// </summary>
    public async Task<TreasuryMovement> RecordAsync(TreasuryAccount account, TreasuryMovementKind kind, decimal signedAmount, DateTime date, string description,
        string? reference, string sourceType, int? sourceId, string userId, Guid? transferGroup = null, int? reversalOfId = null, LedgerAccount? counterpart = null,
        CancellationToken cancellationToken = default)
    {
        var amount = Money(signedAmount);
        if (amount == 0) throw new BadRequestException("El importe debe ser distinto de cero.", "treasury.zero_amount");
        if (account.IsCash && account.Balance + amount < 0)
        {
            throw new BusinessRuleException($"{account.Name} tiene {account.Balance:0.00} {account.Currency}: no alcanza para {-amount:0.00}.", "treasury.insufficient_funds");
        }

        var prefix = account.WarehouseId is { } warehouseId
            ? await db.Warehouses.AsNoTracking().Where(item => item.Id == warehouseId).Select(item => item.FolioPrefix).FirstOrDefaultAsync(cancellationToken)
            : null;
        account.Balance += amount;
        var movement = new TreasuryMovement
        {
            TreasuryAccount = account,
            FolioPrefix = prefix,
            MovementDate = date.Date,
            Kind = kind,
            Amount = amount,
            BalanceAfter = account.Balance,
            Currency = account.Currency,
            Reference = reference is { Length: > 60 } ? reference[..60] : reference,
            Description = description.Length > 300 ? description[..300] : description,
            CounterpartAccountCode = counterpart?.Code,
            CounterpartAccountName = counterpart?.Name,
            SourceType = sourceType,
            SourceId = sourceId,
            TransferGroup = transferGroup,
            ReversalOfId = reversalOfId,
            CreatedByUserId = userId,
            CreatedAtUtc = clock.UtcNow,
        };
        db.TreasuryMovements.Add(movement);
        return movement;
    }

    /// <summary>Revierte los movimientos vigentes de un documento (pago a proveedor o gasto cancelado). Sin movimientos no hace nada.</summary>
    public async Task ReverseSourceAsync(string sourceType, int sourceId, string reason, string userId, CancellationToken cancellationToken)
    {
        var movements = await db.TreasuryMovements.AsNoTracking()
            .Where(item => item.SourceType == sourceType && item.SourceId == sourceId && item.Kind != TreasuryMovementKind.Reversal)
            .ToListAsync(cancellationToken);
        if (movements.Count > 0) await ReverseMovementsAsync(movements, reason, userId, cancellationToken);
    }

    public static LedgerAccount Ledger(TreasuryAccount account) => new(account.LedgerAccountCode, account.LedgerAccountName);

    public static LedgerAccount DefaultLedger(TreasuryAccountKind kind, string currency) => kind switch
    {
        TreasuryAccountKind.Bank => currency == Currencies.Mxn ? ChartOfAccounts.Banks : ChartOfAccounts.ForeignBanks,
        _ => ChartOfAccounts.Cash,
    };

    // ---------------------------------------------------------------- Internos

    private async Task<List<TreasuryMovement>> ReverseMovementsAsync(IReadOnlyList<TreasuryMovement> movements, string reason, string userId, CancellationToken cancellationToken)
    {
        var ids = movements.Select(item => item.Id).ToList();
        if (await db.TreasuryMovements.AnyAsync(item => item.ReversalOfId != null && ids.Contains(item.ReversalOfId.Value), cancellationToken))
        {
            throw new ConflictException("El movimiento ya fue revertido.", "treasury.already_reversed");
        }

        if (await db.TreasuryBankMatches.AnyAsync(item => ids.Contains(item.TreasuryMovementId), cancellationToken))
        {
            throw new ConflictException("El movimiento ya está conciliado con el estado de cuenta: desconcílialo antes de revertirlo.", "treasury.movement_reconciled");
        }

        foreach (var movement in movements) await EnsureOpenPeriodAsync(movement.MovementDate, cancellationToken);
        await EnsureOpenPeriodAsync(clock.Today, cancellationToken);

        var reversals = new List<TreasuryMovement>();
        // Primero las entradas: así, revertir una reposición de caja chica valida que la caja aún tenga el efectivo.
        foreach (var movement in movements.OrderByDescending(item => item.Amount))
        {
            var account = await db.TreasuryAccounts.FirstAsync(item => item.Id == movement.TreasuryAccountId, cancellationToken);
            reversals.Add(await RecordAsync(account, TreasuryMovementKind.Reversal, -movement.Amount, clock.Today, $"Reversa de {movement.Folio}: {reason}",
                movement.Reference, movement.SourceType ?? TreasurySources.Manual, movement.SourceId, userId, movement.TransferGroup, movement.Id,
                cancellationToken: cancellationToken));
        }

        return reversals;
    }

    private async Task<DateTime> ValidDateAsync(DateTime? requested, CancellationToken cancellationToken)
    {
        var date = (requested ?? clock.Today).Date;
        if (date > clock.Today) throw new BadRequestException("La fecha del movimiento no puede ser futura.", "treasury.future_date");
        await EnsureOpenPeriodAsync(date, cancellationToken);
        await EnsureOpenPeriodAsync(clock.Today, cancellationToken);
        return date;
    }

    private async Task<IReadOnlyList<TreasuryAccountResponse>> ToAccountResponsesAsync(IReadOnlyList<TreasuryAccount> accounts, CancellationToken cancellationToken)
    {
        var ids = accounts.Select(item => item.Id).ToList();
        var warehouseIds = accounts.Where(item => item.WarehouseId != null).Select(item => item.WarehouseId!.Value).Distinct().ToList();
        var warehouses = await db.Warehouses.AsNoTracking().Where(item => warehouseIds.Contains(item.Id))
            .ToDictionaryAsync(item => item.Id, item => item.Name, cancellationToken);
        var last = await db.TreasuryMovements.AsNoTracking().Where(item => ids.Contains(item.TreasuryAccountId))
            .GroupBy(item => item.TreasuryAccountId).Select(group => new { group.Key, Date = group.Max(item => item.MovementDate) })
            .ToDictionaryAsync(item => item.Key, item => item.Date, cancellationToken);
        var matched = db.TreasuryBankMatches.Select(item => item.TreasuryMovementId);
        var pending = await db.TreasuryMovements.AsNoTracking()
            .Where(item => ids.Contains(item.TreasuryAccountId) && item.TreasuryAccount.Kind == TreasuryAccountKind.Bank
                           && item.Kind != TreasuryMovementKind.OpeningBalance && !matched.Contains(item.Id))
            .GroupBy(item => item.TreasuryAccountId).Select(group => new { group.Key, Count = group.Count() })
            .ToDictionaryAsync(item => item.Key, item => item.Count, cancellationToken);

        return accounts.Select(account => new TreasuryAccountResponse(account.Id, account.Code, account.Name, account.Kind.ToString(), account.WarehouseId,
            account.WarehouseId is { } warehouseId ? warehouses.GetValueOrDefault(warehouseId) : null, account.Currency, account.BankName,
            SupplierService.Mask(account.BankAccount), account.LedgerAccountCode, account.LedgerAccountName, account.FundAmount, account.Balance,
            account.IsCash && account.FundAmount > account.Balance ? account.FundAmount - account.Balance : 0m, account.CustodianUserId, account.Notes,
            account.IsActive, last.TryGetValue(account.Id, out var date) ? date : null, pending.GetValueOrDefault(account.Id))).ToList();
    }

    public async Task<IReadOnlyList<TreasuryMovementResponse>> ToMovementResponsesAsync(IReadOnlyList<TreasuryMovement> movements, CancellationToken cancellationToken)
    {
        var ids = movements.Select(item => item.Id).ToList();
        var reversed = (await db.TreasuryMovements.AsNoTracking().Where(item => item.ReversalOfId != null && ids.Contains(item.ReversalOfId.Value))
            .Select(item => item.ReversalOfId!.Value).ToListAsync(cancellationToken)).ToHashSet();
        var matches = await db.TreasuryBankMatches.AsNoTracking().Where(item => ids.Contains(item.TreasuryMovementId))
            .ToDictionaryAsync(item => item.TreasuryMovementId, item => item.BankStatementLineId, cancellationToken);

        // Póliza: los manuales y traspasos por el Id del movimiento (la pata de salida); pagos y gastos por su documento.
        var groups = movements.Where(item => item.TransferGroup != null).Select(item => item.TransferGroup!.Value).Distinct().ToList();
        var groupOut = await db.TreasuryMovements.AsNoTracking()
            .Where(item => item.TransferGroup != null && groups.Contains(item.TransferGroup.Value) && item.Kind == TreasuryMovementKind.TransferOut)
            .ToDictionaryAsync(item => item.TransferGroup!.Value, item => item.Id, cancellationToken);
        string? Key(TreasuryMovement item) => item.SourceType switch
        {
            TreasurySources.Manual => $"{AccountingSources.Treasury}|{item.Id}",
            TreasurySources.Transfer when item.TransferGroup is { } group && groupOut.TryGetValue(group, out var outId) => $"{AccountingSources.Treasury}|{outId}",
            TreasurySources.SupplierPayment => $"{AccountingSources.SupplierPayment}|{item.SourceId}",
            TreasurySources.Expense => $"{AccountingSources.Expense}|{item.SourceId}",
            _ => null,
        };
        var wanted = movements.Where(item => item.Kind != TreasuryMovementKind.Reversal).Select(Key).Where(key => key is not null).Distinct().ToList();
        var sourceTypes = wanted.Select(key => key!.Split('|')[0]).Distinct().ToList();
        var sourceIds = wanted.Select(key => key!.Split('|')[1]).Distinct().ToList();
        var entries = (await db.AccountingEntries.AsNoTracking()
                .Where(item => sourceTypes.Contains(item.SourceType) && sourceIds.Contains(item.SourceId))
                .Select(item => new { item.Id, item.Type, item.SourceType, item.SourceId }).ToListAsync(cancellationToken))
            .GroupBy(item => $"{item.SourceType}|{item.SourceId}")
            .ToDictionary(group => group.Key, group => new AccountingEntry { Id = group.First().Id, Type = group.First().Type }.Folio);

        return movements.Select(item => new TreasuryMovementResponse(item.Id, item.Folio, item.TreasuryAccountId, item.TreasuryAccount?.Name ?? string.Empty,
            item.MovementDate, item.Kind.ToString(), item.Amount, item.BalanceAfter, item.Currency, item.Reference, item.Description, item.CounterpartAccountCode,
            item.SourceType, item.SourceId, item.TransferGroup, item.ReversalOfId, reversed.Contains(item.Id),
            matches.TryGetValue(item.Id, out var lineId) ? lineId : null,
            item.Kind == TreasuryMovementKind.Reversal || Key(item) is not { } key ? null : entries.GetValueOrDefault(key),
            item.CreatedByUserId, item.CreatedAtUtc)).ToList();
    }

    private static string? ValidBankAccount(string? value, TreasuryAccountKind kind, string currency)
    {
        var account = Clean(value)?.Replace(" ", string.Empty);
        if (account is null) return null;
        if (kind != TreasuryAccountKind.Bank) throw new BadRequestException("Solo las cuentas bancarias llevan CLABE o número de cuenta.", "treasury.bank_account_not_applicable");
        if (currency == Currencies.Mxn && account.Length == 18 && account.All(char.IsAsciiDigit) && !SupplierService.IsValidClabe(account))
        {
            throw new BadRequestException("La CLABE no es válida (dígito verificador).", "treasury.invalid_clabe");
        }

        return account;
    }

    private async Task EnsureOpenPeriodAsync(DateTime date, CancellationToken cancellationToken)
    {
        if (await db.AccountingPeriodCloses.AnyAsync(item => item.Year == date.Year && item.Month == date.Month, cancellationToken))
        {
            throw new ConflictException($"El periodo {date:MM/yyyy} está cerrado: no admite movimientos de tesorería.", "period.closed");
        }
    }

    private async Task<Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction?> BeginAsync(CancellationToken cancellationToken) =>
        db.Database.IsRelational() && db.Database.CurrentTransaction is null ? await db.Database.BeginTransactionAsync(cancellationToken) : null;

    private static decimal Money(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
