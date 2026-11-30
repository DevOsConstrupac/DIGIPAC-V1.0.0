using Digipac.Data;
using Digipac.DTOs;
using Digipac.Errors;
using Digipac.Models;
using Microsoft.EntityFrameworkCore;

namespace Digipac.Services.Accounting;

/// <summary>Alta y mantenimiento del perfil fiscal y de crédito de los clientes.</summary>
public sealed class FiscalCustomerService(AppDbContext db, CompanyFiscalProfile company, IBusinessClock clock, Commercial.CustomerCreditService credit)
{
    public async Task<IReadOnlyList<FiscalCustomerResponse>> ListAsync(string? search, bool creditOnly, CancellationToken cancellationToken)
    {
        var query = db.Customers.AsNoTracking().Where(item => item.IsActive);
        if (creditOnly) query = query.Where(item => item.IsCreditCandidate);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(item => item.LegalName.Contains(term) || item.CustomerCode.Contains(term) || (item.TaxId != null && item.TaxId.Contains(term)));
        }

        var customers = await query.OrderBy(item => item.LegalName).Take(300).ToListAsync(cancellationToken);
        return await ToResponsesAsync(customers, cancellationToken);
    }

    public async Task<FiscalCustomerResponse> GetAsync(int id, CancellationToken cancellationToken)
    {
        var customer = await db.Customers.AsNoTracking().FirstOrDefaultAsync(item => item.Id == id, cancellationToken)
                       ?? throw new NotFoundException($"No existe el cliente #{id}.", "customer.not_found");
        return (await ToResponsesAsync([customer], cancellationToken))[0];
    }

    public async Task<FiscalCustomerResponse> UpsertAsync(int? id, UpsertFiscalCustomerRequest request, CancellationToken cancellationToken)
    {
        var rfc = request.TaxId.Trim().ToUpperInvariant();
        var problems = SatCatalogs.ValidateReceiver(rfc, request.LegalName, request.FiscalRegime.Trim(), request.FiscalPostalCode.Trim(),
            request.CfdiUse.Trim().ToUpperInvariant(), CfdiType.Income, company.PostalCode);
        if (problems.Count > 0)
        {
            throw new BadRequestException(string.Join(" ", problems), "customer.fiscal_invalid");
        }

        if (await db.Customers.AnyAsync(item => item.TaxId == rfc && item.Id != id && item.IsActive && rfc != SatCatalogs.GenericRfc, cancellationToken))
        {
            throw new ConflictException($"Ya existe un cliente activo con el RFC {rfc}.", "customer.duplicated_rfc");
        }

        Customer customer;
        if (id is { } existingId)
        {
            customer = await db.Customers.FirstOrDefaultAsync(item => item.Id == existingId, cancellationToken)
                       ?? throw new NotFoundException($"No existe el cliente #{existingId}.", "customer.not_found");
        }
        else
        {
            var code = string.IsNullOrWhiteSpace(request.CustomerCode) ? $"CLI-{rfc}" : request.CustomerCode.Trim();
            if (await db.Customers.AnyAsync(item => item.CustomerCode == code, cancellationToken))
            {
                throw new ConflictException($"Ya existe un cliente con la clave {code}.", "customer.duplicated_code");
            }

            customer = new Customer { CustomerCode = code, CreatedAtUtc = clock.UtcNow };
            db.Customers.Add(customer);
        }

        customer.LegalName = request.LegalName.Trim().ToUpperInvariant();
        customer.TaxId = rfc;
        customer.FiscalRegime = request.FiscalRegime.Trim();
        customer.CfdiUse = request.CfdiUse.Trim().ToUpperInvariant();
        customer.FiscalPostalCode = request.FiscalPostalCode.Trim();
        customer.ContactName = request.ContactName?.Trim() ?? customer.ContactName;
        customer.Phone = request.Phone?.Trim() ?? customer.Phone;
        customer.Email = request.Email?.Trim() ?? customer.Email;
        customer.DefaultDeliveryAddress = request.DefaultDeliveryAddress?.Trim() ?? customer.DefaultDeliveryAddress;
        customer.DeclaredMonthlyIncome = request.DeclaredMonthlyIncome;
        customer.IsActive = true;
        customer.UpdatedAtUtc = clock.UtcNow;
        await db.SaveChangesAsync(cancellationToken);

        // Candidato, monto y plazo de crédito nunca se aplican directo: quedan pendientes de Administración / Dirección.
        if (await credit.QueueManualChangeAsync(customer, request.IsCreditCandidate, request.CreditLimit, request.CreditDays, cancellationToken) is not null)
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        return (await ToResponsesAsync([customer], cancellationToken))[0];
    }

    private async Task<List<FiscalCustomerResponse>> ToResponsesAsync(IReadOnlyList<Customer> customers, CancellationToken cancellationToken)
    {
        var ids = customers.Select(item => item.Id).ToList();
        var today = clock.Today;
        var balances = await db.AccountsReceivable.AsNoTracking()
            .Where(item => item.CustomerId != null && ids.Contains(item.CustomerId.Value) && item.Status == ReceivableStatus.Open)
            .Select(item => new { CustomerId = item.CustomerId!.Value, item.Balance, item.DueDate })
            .ToListAsync(cancellationToken);

        return customers.Select(customer =>
        {
            var own = balances.Where(item => item.CustomerId == customer.Id).ToList();
            var receiver = CfdiService.ReceiverFor(customer, company);
            IReadOnlyList<string> problems = string.IsNullOrWhiteSpace(customer.TaxId)
                ? ["Sin RFC: se factura a público en general."]
                : SatCatalogs.ValidateReceiver(receiver.Rfc, receiver.Name, receiver.FiscalRegime, receiver.PostalCode, receiver.CfdiUse, CfdiType.Income, company.PostalCode);
            return new FiscalCustomerResponse(
                customer.Id, customer.CustomerCode, customer.LegalName, customer.TaxId, customer.FiscalRegime, customer.CfdiUse, customer.FiscalPostalCode,
                customer.ContactName, customer.Phone, customer.Email, customer.DefaultDeliveryAddress, customer.IsCreditCandidate, customer.CreditLimit,
                customer.CreditDays, customer.DeclaredMonthlyIncome, own.Sum(item => item.Balance),
                own.Where(item => item.DueDate.Date < today).Sum(item => item.Balance), problems, customer.IsActive);
        }).ToList();
    }
}
