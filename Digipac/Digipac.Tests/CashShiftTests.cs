using Digipac.DTOs;
using Digipac.Errors;
using Digipac.Models;
using Digipac.Security;
using Digipac.Services.Accounting;
using Digipac.Tests.TestSupport;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace Digipac.Tests;

/// <summary>Caja por turno · Etapa 4 (019): turno por cajero, compatibilidad sucursal/día, conteo ciego, sangrías y aprobación de diferencias.</summary>
public sealed class CashShiftTests : IDisposable
{
    private readonly TestHarness _harness = new(AppRoles.Sales, "cajero-1");
    private readonly CashShiftService _shifts;
    private readonly TreasuryService _treasury;

    public CashShiftTests()
    {
        var posting = new AccountingPostingService(_harness.Db, _harness.Clock);
        _treasury = new TreasuryService(_harness.Db, _harness.User, _harness.Clock, posting);
        _shifts = new CashShiftService(_harness.Db, _harness.User, _harness.Clock, new ConfigurationBuilder().Build(), _treasury, posting, _harness.Notifications);
    }

    public void Dispose() => _harness.Dispose();

    [Fact]
    public async Task Collections_go_to_the_cashier_shift_and_others_keep_the_branch_day_cut()
    {
        var shift = await OpenAsync(500m);
        var duplicate = await Assert.ThrowsAsync<ConflictException>(() => _shifts.OpenAsync(new OpenCashShiftRequest { WarehouseId = 1 }, TestHarness.Ct));
        Assert.Equal("cash.shift_already_open", duplicate.ErrorCode);

        var register = Register();
        var mine = await CollectAsync(register, "cajero-1", PaymentInstrument.Cash, 1_000m);
        var other = await CollectAsync(register, "cajero-2", PaymentInstrument.Cash, 300m);
        Assert.Equal(shift.Id, mine.CashRegisterCutId);
        Assert.NotEqual(shift.Id, other.CashRegisterCutId);
        var branch = await _harness.Db.CashRegisterCuts.SingleAsync(item => item.Id == other.CashRegisterCutId, TestHarness.Ct);
        Assert.Null(branch.CashierUserId);
        Assert.Equal(shift.Sequence + 1, branch.Sequence);

        // El cierre «sucursal/día» no sirve para un turno.
        _harness.ActAs(AppRoles.Accounting, "conta-1");
        var legacy = await Assert.ThrowsAsync<BusinessRuleException>(() => register.CloseAsync(shift.Id, new CloseCashCutRequest { CountedCash = 0 }, TestHarness.Ct));
        Assert.Equal("cashcut.is_shift", legacy.ErrorCode);
    }

    [Fact]
    public async Task Requiring_an_open_shift_blocks_collecting_without_one()
    {
        await _harness.EnsureWarehouseAsync();
        var strict = Register(requireShift: true);
        var blocked = await Assert.ThrowsAsync<BusinessRuleException>(() => CollectAsync(strict, "cajero-1", PaymentInstrument.Cash, 100m));
        Assert.Equal("cash.shift_required", blocked.ErrorCode);
        await OpenAsync(0m);
        var paid = await CollectAsync(strict, "cajero-1", PaymentInstrument.Cash, 100m);
        Assert.NotNull(paid.CashRegisterCutId);
    }

    [Fact]
    public async Task Cashier_counts_blind_and_a_small_difference_closes_the_shift()
    {
        var shift = await OpenAsync(500m);
        var register = Register();
        await CollectAsync(register, "cajero-1", PaymentInstrument.Cash, 1_200m);
        await CollectAsync(register, "cajero-1", PaymentInstrument.CreditCard, 800m);
        await CollectAsync(register, "cajero-1", PaymentInstrument.Cash, -200m, refund: true);
        shift = await _shifts.AddMovementAsync(shift.Id, new CashMovementRequest { Kind = CashMovementKind.Deposit, Amount = 100m, Reason = "Cambio adicional" }, TestHarness.Ct);

        Assert.True(shift.Blind);
        Assert.Null(shift.ExpectedCash);
        Assert.Null(shift.SystemCard);
        _harness.ActAs(AppRoles.Supervisor, "super-1");
        var seen = await _shifts.GetAsync(shift.Id, TestHarness.Ct);
        Assert.False(seen.Blind);
        Assert.Equal(1_600m, seen.ExpectedCash); // 500 fondo + 1,200 − 200 reembolso + 100 ingreso

        _harness.ActAs(AppRoles.Sales, "cajero-1");
        var bad = await Assert.ThrowsAsync<BadRequestException>(() => _shifts.CloseAsync(shift.Id,
            new CloseCashShiftRequest { Denominations = new() { ["B300"] = 1 } }, TestHarness.Ct));
        Assert.Equal("cash.invalid_denomination", bad.ErrorCode);
        var closed = await _shifts.CloseAsync(shift.Id, new CloseCashShiftRequest
        {
            Denominations = new() { ["B500"] = 3, ["B50"] = 1, ["M20"] = 1, ["M10"] = 2 }, // 1,590
            DeclaredCard = 800m,
        }, TestHarness.Ct);
        Assert.Equal("Closed", closed.Status);
        Assert.False(closed.Blind);
        Assert.Equal(1_590m, closed.CountedCash);
        Assert.Equal(-10m, closed.CashDifference);
        Assert.Equal(0m, closed.CardDifference);
        Assert.Equal(3, closed.Denominations!["B500"]);
        Assert.Empty(_harness.Notifications.WarehouseNotifications);
    }

    [Fact]
    public async Task Large_difference_needs_a_reason_and_a_supervisor_who_is_not_the_cashier()
    {
        var shift = await OpenAsync(0m);
        await CollectAsync(Register(), "cajero-1", PaymentInstrument.Cash, 1_000m);
        var noReason = await Assert.ThrowsAsync<BadRequestException>(() => _shifts.CloseAsync(shift.Id,
            new CloseCashShiftRequest { Denominations = new() { ["B500"] = 1 } }, TestHarness.Ct));
        Assert.Equal("cash.difference_reason_required", noReason.ErrorCode);

        var pending = await _shifts.CloseAsync(shift.Id, new CloseCashShiftRequest
        {
            Denominations = new() { ["B500"] = 1 }, Reason = "Faltante: devolución sin registrar en sistema",
        }, TestHarness.Ct);
        Assert.Equal("PendingApproval", pending.Status);
        Assert.Equal(-500m, pending.CashDifference);
        Assert.Single(_harness.Notifications.WarehouseNotifications);

        var self = await Assert.ThrowsAsync<ForbiddenException>(() => _shifts.ApproveAsync(shift.Id, new ApproveCashShiftRequest { Notes = "Lo apruebo yo mismo" }, TestHarness.Ct));
        Assert.Equal("cash.not_approver", self.ErrorCode);
        _harness.ActAs(AppRoles.Supervisor, "super-1");
        var approved = await _shifts.ApproveAsync(shift.Id, new ApproveCashShiftRequest { Notes = "Se revisó el ticket de devolución" }, TestHarness.Ct);
        Assert.Equal("Closed", approved.Status);
        Assert.Equal("super-1", approved.ApprovedByUserId);
    }

    [Fact]
    public async Task Withdrawal_to_a_bank_records_treasury_and_entry_and_cannot_exceed_the_drawer()
    {
        _harness.ActAs(AppRoles.Accounting, "conta-1");
        await _harness.EnsureWarehouseAsync();
        var bank = await _treasury.CreateAccountAsync(new UpsertTreasuryAccountRequest { Code = "BAN-1", Name = "BBVA" }, TestHarness.Ct);
        _harness.ActAs(AppRoles.Sales, "cajero-1");
        var shift = await OpenAsync(200m);
        await CollectAsync(Register(), "cajero-1", PaymentInstrument.Cash, 5_000m);

        var tooMuch = await Assert.ThrowsAsync<BusinessRuleException>(() => _shifts.AddMovementAsync(shift.Id,
            new CashMovementRequest { Kind = CashMovementKind.Withdrawal, Amount = 6_000m, Reason = "Sangría excesiva" }, TestHarness.Ct));
        Assert.Equal("cash.insufficient", tooMuch.ErrorCode);

        shift = await _shifts.AddMovementAsync(shift.Id, new CashMovementRequest
        {
            Kind = CashMovementKind.Withdrawal, Amount = 4_000m, Reason = "Sangría al banco", Reference = "DEP-1", TreasuryAccountId = bank.Id,
        }, TestHarness.Ct);
        var withdrawal = Assert.Single(shift.Movements);
        Assert.NotNull(withdrawal.TreasuryMovementFolio);
        Assert.Equal(4_000m, (await _treasury.GetAccountAsync(bank.Id, TestHarness.Ct)).Balance);
        var lines = await _harness.Db.AccountingEntries.AsNoTracking().Where(entry => entry.SourceType == AccountingSources.Treasury)
            .SelectMany(entry => entry.Lines).ToListAsync(TestHarness.Ct);
        Assert.Equal(4_000m, lines.Where(line => line.AccountCode == "102.01").Sum(line => line.Debit));
        Assert.Equal(4_000m, lines.Where(line => line.AccountCode == "101.01").Sum(line => line.Credit));

        _harness.ActAs(AppRoles.Supervisor, "super-1");
        Assert.Equal(1_200m, (await _shifts.GetAsync(shift.Id, TestHarness.Ct)).ExpectedCash); // 200 + 5,000 − 4,000
    }

    // ------------------------------------------------------------------ Apoyo

    private async Task<CashShiftResponse> OpenAsync(decimal openingFloat)
    {
        await _harness.EnsureWarehouseAsync();
        return await _shifts.OpenAsync(new OpenCashShiftRequest { WarehouseId = 1, OpeningFloat = openingFloat }, TestHarness.Ct);
    }

    private CashRegisterService Register(bool requireShift = false) =>
        new(_harness.Db, _harness.Clock, _harness.User,
            new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["CashRegister:RequireOpenShift"] = requireShift.ToString() }).Build());

    /// <summary>Cobro como lo registra la venta: el cobro se liga al corte con AssignAsync y se guarda.</summary>
    private async Task<SalesPayment> CollectAsync(CashRegisterService register, string cashier, PaymentInstrument instrument, decimal amount, bool refund = false)
    {
        var payment = new SalesPayment
        {
            DeliveryOrderId = 999, Instrument = instrument, Amount = amount, ReceivedByUserId = cashier, ReceivedAtUtc = TestHarness.NowUtc, IsRefund = refund,
        };
        await register.AssignAsync(payment, 1, TestHarness.Ct);
        _harness.Db.SalesPayments.Add(payment);
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);
        return payment;
    }
}
