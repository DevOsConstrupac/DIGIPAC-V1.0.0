using System.Security.Cryptography;
using System.Text;
using Digipac.DTOs;
using Digipac.Errors;
using Digipac.Models;
using Digipac.Security;
using Digipac.Services.Accounting;
using Digipac.Tests.TestSupport;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace Digipac.Tests;

/// <summary>
/// Crédito sin consulta automática al buró: el cliente entrega su historial (reporte, referencias, estados de cuenta),
/// Contabilidad o Ventas lo revisan y la evaluación decide con el score (si lo hay), el dictamen y la capacidad de pago.
/// </summary>
public sealed class CreditHistoryTests : IDisposable
{
    private static readonly byte[] Pdf = Encoding.ASCII.GetBytes("%PDF-1.4\n% historial entregado por el cliente\n%%EOF");

    private readonly TestHarness _harness = new(AppRoles.Sales, "seller-1");
    private readonly SalesAccountingStack _stack;

    public CreditHistoryTests() => _stack = new SalesAccountingStack(_harness);

    public void Dispose() => _harness.Dispose();

    private static RecordCreditHistoryRequest Request(int? score = null, CreditHistoryVerdict verdict = CreditHistoryVerdict.Favorable,
        string? notes = null, int daysOld = 2, CreditHistoryDocumentType type = CreditHistoryDocumentType.CommercialReferences) => new()
    {
        DocumentType = type, DocumentReference = "REF-2026-114", ReportDate = TestHarness.NowUtc.Date.AddDays(-daysOld),
        Score = score, ExternalMonthlyDebt = 5_000m, Verdict = verdict, Notes = notes,
    };

    [Fact]
    public async Task Without_a_current_delivered_history_credit_is_not_evaluated_and_no_line_is_suggested()
    {
        var customer = await _stack.CreditCustomerAsync(monthlyIncome: 90_000m, history: false);

        var error = await Assert.ThrowsAsync<BusinessRuleException>(() => _stack.EvaluateAsync(customer, 10_000m));
        Assert.Equal("credit.history_required", error.ErrorCode);

        var report = await _stack.CustomerCredit.CreditReportAsync(customer.Id, TestHarness.Ct);
        Assert.Equal(((int?)null, (CreditHistoryResponse?)null, "Red", false), (report.Score, report.CreditHistory, report.Risk, report.Suggestion.Eligible));
        Assert.Contains(report.Suggestion.Reasons, reason => reason.Contains("historial crediticio vigente"));
    }

    [Fact]
    public async Task A_history_without_score_is_decided_by_the_reviewer_verdict_and_the_payment_capacity()
    {
        var customer = await _stack.CreditCustomerAsync(monthlyIncome: 90_000m, history: false);
        var recorded = await _stack.Histories.RecordAsync(customer.Id, Request(), new MemoryStream(Pdf), "referencias.pdf", TestHarness.Ct);

        Assert.Equal((null, "Favorable", true, true), (recorded.Score, recorded.Verdict, recorded.HasAttachment, recorded.IsCurrent));
        Assert.Equal(("seller-1", "seller-1", TestHarness.NowUtc.AddDays(90)), (recorded.ReviewedByUserId, recorded.ReviewedByUsername, recorded.ExpiresAtUtc));

        // Capacidad = 90,000 − 5,000 de deuda externa = 85,000: se aprueba lo solicitado sin score.
        var approved = await _stack.EvaluateAsync(customer, 50_000m);
        Assert.Equal((nameof(CreditDecision.Approved), 50_000m, false, recorded.Id), (approved.Decision, approved.MaxApprovedAmount, approved.ScoreProvided, approved.CreditHistoryReviewId));
        Assert.Equal((85_000m, 5_000m), (approved.PaymentCapacity, approved.ExternalDebt));
        Assert.Contains(approved.Reasons, reason => reason.Contains("Dictamen favorable sin score"));
        Assert.Contains(approved.Reasons, reason => reason.Contains("REF-2026-114"));
        Assert.Equal("Sin score (dictamen del revisor)", approved.ScoreBand);

        var limited = await _stack.EvaluateAsync(customer, 100_000m);
        Assert.Equal((nameof(CreditDecision.Limited), 85_000m), (limited.Decision, limited.MaxApprovedAmount));

        // Sin score y pagos a tiempo (sin historial interno = 100 %): 50 % de la capacidad, 30 días.
        var report = await _stack.CustomerCredit.CreditReportAsync(customer.Id, TestHarness.Ct);
        Assert.Equal(("Yellow", true, 30), (report.Risk, report.Suggestion.Eligible, report.Suggestion.SuggestedDays));
    }

    [Fact]
    public async Task An_unfavorable_verdict_rejects_even_with_a_good_score_and_requires_an_explanation()
    {
        var customer = await _stack.CreditCustomerAsync(monthlyIncome: 500_000m, history: false);
        var missingNotes = await Assert.ThrowsAsync<BadRequestException>(() =>
            _stack.Histories.RecordAsync(customer.Id, Request(score: 790, verdict: CreditHistoryVerdict.Unfavorable), null, null, TestHarness.Ct));
        Assert.Equal("credit_history.notes_required", missingNotes.ErrorCode);

        await _stack.Histories.RecordAsync(customer.Id, Request(score: 790, verdict: CreditHistoryVerdict.Unfavorable,
            notes: "Tres créditos con atraso mayor a 90 días en el reporte entregado."), null, null, TestHarness.Ct);

        var evaluation = await _stack.EvaluateAsync(customer, 10_000m);
        Assert.Equal((nameof(CreditDecision.Rejected), 0m), (evaluation.Decision, evaluation.MaxApprovedAmount));
        Assert.Contains(evaluation.Reasons, reason => reason.Contains("desfavorable"));
        Assert.False((await _stack.CustomerCredit.CreditReportAsync(customer.Id, TestHarness.Ct)).Suggestion.Eligible);
    }

    [Fact]
    public async Task The_most_recent_current_history_wins_and_its_score_updates_the_catalog()
    {
        var customer = await _stack.CreditCustomerAsync(monthlyIncome: 90_000m, history: false);
        await _stack.Histories.RecordAsync(customer.Id, Request(score: 560, type: CreditHistoryDocumentType.CustomerReport), null, null, TestHarness.Ct);
        Assert.Equal(nameof(CreditDecision.Rejected), (await _stack.EvaluateAsync(customer, 10_000m)).Decision);

        _harness.Time.Advance(TimeSpan.FromMinutes(5));
        await _stack.Histories.RecordAsync(customer.Id, Request(score: 745, type: CreditHistoryDocumentType.CirculoReport), null, null, TestHarness.Ct);
        var evaluation = await _stack.EvaluateAsync(customer, 10_000m);
        Assert.Equal((nameof(CreditDecision.Approved), 745, true), (evaluation.Decision, evaluation.Score, evaluation.ScoreProvided));

        var list = await _stack.Histories.ListAsync(customer.Id, TestHarness.Ct);
        Assert.Equal([true, false], list.Select(item => item.IsCurrent));
        Assert.Equal(745, (await _harness.Db.Customers.AsNoTracking().SingleAsync(item => item.Id == customer.Id, TestHarness.Ct)).LastBureauScore);
    }

    [Fact]
    public async Task Invalid_documents_are_rejected_before_anything_is_stored()
    {
        var customer = await _stack.CreditCustomerAsync(monthlyIncome: 90_000m, history: false);
        async Task<string> Fails(RecordCreditHistoryRequest request, byte[]? file = null) =>
            (await Assert.ThrowsAnyAsync<AppException>(() => _stack.Histories.RecordAsync(customer.Id, request, file is null ? null : new MemoryStream(file), "x.pdf", TestHarness.Ct))).ErrorCode;

        Assert.Equal("credit_history.score_out_of_range", await Fails(Request(score: 900)));
        Assert.Equal("credit_history.report_date_future", await Fails(Request(daysOld: -1)));
        Assert.Equal("credit_history.report_too_old", await Fails(Request(daysOld: 120)));
        Assert.Equal("credit_history.reference_required", await Fails(new RecordCreditHistoryRequest
        {
            DocumentType = CreditHistoryDocumentType.Other, DocumentReference = "x", ReportDate = TestHarness.NowUtc.Date, Verdict = CreditHistoryVerdict.Favorable,
        }));
        Assert.Equal("credit_history.file_not_pdf", await Fails(Request(), Encoding.ASCII.GetBytes("MZ no soy un PDF")));
        Assert.Equal("credit_history.file_too_large", await Fails(Request(), [.. Pdf, .. new byte[CreditHistoryService.MaxAttachmentBytes]]));

        Assert.False(await _harness.Db.CreditHistoryReviews.AnyAsync(TestHarness.Ct));
        Assert.Empty(_stack.Files.Files);
    }

    [Fact]
    public async Task The_pdf_is_kept_with_its_hash_and_can_be_downloaded()
    {
        var customer = await _stack.CreditCustomerAsync(monthlyIncome: 90_000m, history: false);
        var recorded = await _stack.Histories.RecordAsync(customer.Id, Request(score: 700), new MemoryStream(Pdf), @"C:\Docs\buro cliente.pdf", TestHarness.Ct);

        var stored = await _harness.Db.CreditHistoryReviews.AsNoTracking().SingleAsync(TestHarness.Ct);
        Assert.Equal(("buro cliente.pdf", (long)Pdf.Length), (stored.AttachmentFileName, stored.AttachmentSizeBytes));
        Assert.Equal(Convert.ToHexString(SHA256.HashData(Pdf)).ToLowerInvariant(), stored.AttachmentSha256);
        Assert.StartsWith($"credit-history/{customer.Id}/", stored.AttachmentPath);

        var (content, fileName) = await _stack.Histories.OpenAttachmentAsync(customer.Id, recorded.Id, TestHarness.Ct);
        using var copy = new MemoryStream();
        await content.CopyToAsync(copy, TestHarness.Ct);
        Assert.Equal(Pdf, copy.ToArray());
        Assert.Equal("buro cliente.pdf", fileName);
        await Assert.ThrowsAsync<NotFoundException>(() => _stack.Histories.OpenAttachmentAsync(customer.Id + 1, recorded.Id, TestHarness.Ct));
    }

    [Fact]
    public async Task Validity_is_configurable_and_an_expired_history_no_longer_backs_an_evaluation()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["Credit:HistoryValidityDays"] = "30" }).Build();
        var stack = new SalesAccountingStack(_harness, configuration: configuration);
        var customer = await stack.CreditCustomerAsync(monthlyIncome: 90_000m, history: false);

        var recorded = await stack.Histories.RecordAsync(customer.Id, Request(score: 720), null, null, TestHarness.Ct);
        Assert.Equal(TestHarness.NowUtc.AddDays(30), recorded.ExpiresAtUtc);
        Assert.Equal(nameof(CreditDecision.Approved), (await stack.EvaluateAsync(customer, 10_000m)).Decision);

        _harness.Time.Advance(TimeSpan.FromDays(31));
        var error = await Assert.ThrowsAsync<BusinessRuleException>(() => stack.EvaluateAsync(customer, 10_000m));
        Assert.Equal("credit.history_required", error.ErrorCode);
        Assert.Equal([false], (await stack.Histories.ListAsync(customer.Id, TestHarness.Ct)).Select(item => item.IsCurrent));
    }

    [Fact]
    public async Task The_line_from_a_delivered_history_still_needs_direction_when_edited()
    {
        var customer = await _stack.CreditCustomerAsync(monthlyIncome: 90_000m, candidate: false, history: false);
        await _stack.Histories.RecordAsync(customer.Id, Request(score: 760, type: CreditHistoryDocumentType.CustomerReport), null, null, TestHarness.Ct);

        var edited = await _stack.CustomerCredit.RequestLineAsync(customer.Id,
            new RequestCreditLineRequest { Limit = 200_000m, Days = 60, Reason = "Cliente con obra grande" }, TestHarness.Ct);
        Assert.Equal((nameof(CreditLineRequestStatus.Pending), 760), (edited.Status, edited.Score));
        Assert.False((await _harness.Db.Customers.AsNoTracking().SingleAsync(item => item.Id == customer.Id, TestHarness.Ct)).IsCreditCandidate);
    }
}
