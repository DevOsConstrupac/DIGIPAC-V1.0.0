using Digipac.Data;
using Digipac.DTOs;
using Digipac.Models;
using Digipac.Security;
using Digipac.Services.Accounting;
using Digipac.Services.Commercial;
using Digipac.Workflow;
using Microsoft.EntityFrameworkCore;

namespace Digipac.Services;

public sealed record DemoSeedResult(
    IReadOnlyList<string> Created,
    IReadOnlyList<string> AlreadyPresent,
    IReadOnlyList<string> Warnings,
    IReadOnlyList<DemoSeedItem> Items);

/// <summary>Lo que el escenario dejó listo y dónde probarlo.</summary>
public sealed record DemoSeedItem(string Key, string Description, string Where, int? CustomerId, int? OrderId, string? Folio);

/// <summary>
/// Datos muestra de Mérida para probar Contabilidad y Logística en el navegador. Usa los servicios reales (ventas, CFDI
/// Sandbox, CxC, corte de caja, historial crediticio entregado y líneas de crédito) para que todo quede cuadrado como en operación. Es idempotente:
/// cada escenario se marca con <c>[demo:clave]</c> en la nota del primer pago (o por la clave del cliente/unidad) y una
/// segunda ejecución solo informa lo que ya existe.
/// </summary>
public sealed class DemoScenarioSeeder(
    AppDbContext db,
    SalesOrderService sales,
    CustomerCreditService customerCredit,
    CreditEvaluationService creditEvaluation,
    CreditHistoryService histories,
    OrderTransitionService transitions,
    ICurrentUser currentUser,
    ILogger<DemoScenarioSeeder> logger)
{
    public const string FrequentCode = "DEMO-FREC";
    public const string PendingCode = "DEMO-PEND";
    public const string RedCode = "DEMO-RED";

    /// <summary>Historial entregado con score 834 (reporte de buró que trajo el cliente).</summary>
    public const string FrequentRfc = "DMN150319AB9";
    /// <summary>Historial entregado con score 708.</summary>
    public const string PendingRfc = "IPN150312BB2";
    /// <summary>Historial entregado con score 506 y dictamen desfavorable (rojo).</summary>
    public const string RedRfc = "FRA150317AB7";

    public const string RouteVehiclePlate = "YUC-DEMO-01";
    public const string SecondVehiclePlate = "YUC-DEMO-02";

    public static string Marker(string key) => $"[demo:{key}]";

    /// <summary>Pedidos de reparto en la Zona Norte (direcciones reales) y uno del sur que no debe mezclarse.</summary>
    public static readonly IReadOnlyList<(string Key, string Customer, string Address, decimal Lat, decimal Lng, string Sector, bool Frequent)> RouteStops =
    [
        ("ruta-n1", "Grupo Constructor Montebello · Torre Montebello", "Calle 37 #301, Montebello, 97113 Mérida, Yuc.", 21.025400m, -89.607300m, "Norte", true),
        ("ruta-n2", "Grupo Constructor Montebello · Obra Montes de Amé", "Calle 21 #105, Montes de Amé, 97115 Mérida, Yuc.", 21.028500m, -89.626300m, "Norte", true),
        ("ruta-n3", "Arq. Daniela Peniche · Altabrisa", "Calle 7 #401, Altabrisa, 97130 Mérida, Yuc.", 21.021700m, -89.584300m, "Norte", false),
        ("ruta-n4", "Residencial Temozón · Casa 14", "Calle 11 #250, Temozón Norte, 97302 Mérida, Yuc.", 21.064000m, -89.597000m, "Norte", false),
        ("ruta-s1", "Bodega Dzununcán (Zona Sur)", "Calle 50 #120, Dzununcán, 97315 Mérida, Yuc.", 20.905500m, -89.625000m, "Sur", false),
    ];

    public async Task<DemoSeedResult> ApplyAsync(CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();
        var created = new List<string>();
        var present = new List<string>();
        var warnings = new List<string>();
        var items = new List<DemoSeedItem>();

        // Catálogos base (almacenes MTZ/SUC-NTE, materiales con existencia, clientes y lista de precios): idempotente.
        await SalesSampleDataSeed.ApplyAsync(db, DateTime.UtcNow, cancellationToken);
        var warehouse = await db.Warehouses.AsNoTracking().FirstAsync(item => item.Code == SalesSampleDataSeed.MainWarehouseCode, cancellationToken);
        var materials = await db.Materials.AsNoTracking()
            .Where(item => SalesSampleDataSeed.MaterialKeys.Contains(item.SourceKey))
            .ToDictionaryAsync(item => item.SourceKey, cancellationToken);
        var publicCustomer = await db.Customers.AsNoTracking().FirstAsync(item => item.CustomerCode == "CLI-0003", cancellationToken);

        void Note(bool isNew, string text) => (isNew ? created : present).Add(text);

        // ---- Clientes
        var (frequent, frequentNew) = await CustomerAsync(FrequentCode, "GRUPO CONSTRUCTOR MONTEBELLO", FrequentRfc, "Ing. Ricardo Cámara",
            "9991102030", "compras@gcmontebello.mx", "Calle 37 #301, Montebello, Mérida", 21.025400m, -89.607300m, "Norte", 400_000m, cancellationToken);
        Note(frequentNew, $"Cliente frecuente {FrequentCode} (historial entregado, score 834)");
        if (await EnsureHistoryAsync(frequent, 834, CreditHistoryVerdict.Favorable, null, cancellationToken)) created.Add($"Historial crediticio de {FrequentCode} (score 834, favorable)");
        var (pending, pendingNew) = await CustomerAsync(PendingCode, "INMOBILIARIA PASEO NORTE", PendingRfc, "Lic. Mariana Vázquez",
            "9992203040", "credito@paseonorte.mx", "Calle 20 #98, San Ramón Norte, Mérida", 21.040100m, -89.606500m, "Norte", 150_000m, cancellationToken);
        Note(pendingNew, $"Cliente {PendingCode} con solicitud de crédito editada");
        if (await EnsureHistoryAsync(pending, 708, CreditHistoryVerdict.Favorable, null, cancellationToken)) created.Add($"Historial crediticio de {PendingCode} (score 708, favorable)");
        var (red, redNew) = await CustomerAsync(RedCode, "FERRETERIA RAMIREZ ALCOCER", RedRfc, "Sr. Jorge Ramírez",
            "9993304050", "ferre.ramirez@example.mx", "Calle 65 #540, Centro, Mérida", 20.962000m, -89.620400m, "Centro", 30_000m, cancellationToken);
        Note(redNew, $"Cliente no frecuente {RedCode} (historial con score 506, rojo)");
        if (await EnsureHistoryAsync(red, 506, CreditHistoryVerdict.Unfavorable,
                "Score 506 y atrasos de más de 90 días en el reporte que entregó el cliente.", cancellationToken))
            created.Add($"Historial crediticio de {RedCode} (score 506, desfavorable)");
        items.Add(new(FrequentCode, "Cliente frecuente: historial entregado con score 834 y línea de crédito activa.", "Clientes · Contabilidad → Clientes y crédito", frequent.Id, null, null));
        items.Add(new(PendingCode, "Solicitud de línea editada (monto y plazo) pendiente de Dirección.", "Contabilidad → Líneas de crédito (Dirección autoriza)", pending.Id, null, null));
        items.Add(new(RedCode, "Cliente no frecuente (indicador rojo, score bajo).", "Clientes", red.Id, null, null));
        items.Add(new("CLI-0003", "Público en general (RFC genérico XAXX010101000).", "Ventas", publicCustomer.Id, null, null));

        // Línea de crédito activa: se acepta la sugerencia calculada con su historial (queda AutoApplied).
        var frequentTracked = await db.Customers.FirstAsync(item => item.Id == frequent.Id, cancellationToken);
        if (frequentTracked.IsCreditCandidate && frequentTracked.CreditLimit > 0)
        {
            present.Add($"Línea de crédito activa de {FrequentCode}");
        }
        else
        {
            var line = await customerCredit.RequestLineAsync(frequent.Id, new RequestCreditLineRequest(), cancellationToken);
            created.Add($"Línea de crédito de {FrequentCode}: {line.RequestedLimit:C0} a {line.RequestedDays} días ({line.Status})");
        }

        // Solicitud editada → pendiente. La firma el usuario semilla para que cualquier Dirección pueda autorizarla.
        if (await db.CreditLineRequests.AnyAsync(item => item.CustomerId == pending.Id, cancellationToken))
        {
            present.Add($"Solicitud de crédito de {PendingCode}");
        }
        else
        {
            var request = await customerCredit.RequestLineAsync(pending.Id, new RequestCreditLineRequest
            {
                Limit = 250_000m, Days = 60, Reason = "Obra de 18 meses en San Ramón Norte: solicita ampliar a 60 días y $250,000.",
            }, cancellationToken);
            var entity = await db.CreditLineRequests.FirstAsync(item => item.Id == request.Id, cancellationToken);
            entity.RequestedByUserId = SalesSampleDataSeed.SeedUserId;
            await db.SaveChangesAsync(cancellationToken);
            created.Add($"Solicitud de crédito #{request.Id} de {PendingCode} ({request.Status})");
        }

        // ---- Ventas para Contabilidad
        var cement = materials["SEED-CEM-GRIS-50"];
        var rebar = materials["SEED-VAR-38"];
        var block = materials["SEED-BLOCK-15"];
        var lime = materials["SEED-CAL-25"];

        // 1. Contado PUE con tarjeta (solo últimos 4 dígitos) y CFDI timbrado.
        await SaleAsync("pue-tarjeta", "Venta de contado con tarjeta (****1234) y CFDI PUE timbrado.", "Ventas → Historial · Contabilidad → CFDI",
            frequent, new SalesPaymentRequest
            {
                Method = SalesPaymentMethod.Card, Instrument = PaymentInstrument.CreditCard, CardEntryMode = CardEntryModes.Terminal,
                Reference = "AUT-482913", CardNumber = "1234",
            }, [(cement, 10m), (rebar, 20m)], null, cancellationToken);

        // 2. Crédito PPD con anticipo por SPEI, CxC activa y un abono parcial con su Complemento de Pago (REP).
        var marker = Marker("ppd-credito");
        if (await PaymentMarkedAsync(marker, cancellationToken) is { } ppdOrder)
        {
            present.Add("Venta a crédito PPD con anticipo y REP");
            items.Add(new("ppd-credito", "Venta a crédito PPD con anticipo, CxC activa y REP del primer abono.", "Contabilidad → Cuentas por cobrar", frequent.Id, ppdOrder.Id, ppdOrder.ExternalFolio));
        }
        else
        {
            var evaluation = await creditEvaluation.EvaluateAsync(new CreditEvaluationRequest { CustomerId = frequent.Id, RequestedAmount = 60_000m }, cancellationToken);
            var sale = await sales.CreateAsync(SaleRequest(frequent, warehouse.Id, [Line(cement, 60m), Line(block, 400m)], Weight((cement, 60m), (block, 400m)), new SalesPaymentRequest
            {
                Method = SalesPaymentMethod.Credit, CreditEvaluationId = evaluation.Id, DownPayment = 5_000m,
                DownPaymentInstrument = PaymentInstrument.BankTransfer, Reference = "SPEI-ANT-77810",
            }, "Calle 37 #301, Montebello, Mérida", 21.025400m, -89.607300m, "Norte"), cancellationToken);
            await MarkAsync(sale.Id, marker, cancellationToken);
            var abono = Math.Round(sale.BalanceDue * 0.25m, 2);
            await sales.RegisterPaymentAsync(sale.Id, new RegisterSalesPaymentRequest
            {
                Instrument = PaymentInstrument.BankTransfer, Amount = abono, Reference = "SPEI-ABN-77811",
                Notes = "Primer abono parcial (demo)", GenerateComplement = true,
            }, cancellationToken);
            created.Add($"Venta a crédito PPD {sale.Folio} con anticipo $5,000 y abono {abono:C2} (REP)");
            items.Add(new("ppd-credito", "Venta a crédito PPD con anticipo, CxC activa y REP del primer abono.", "Contabilidad → Cuentas por cobrar", frequent.Id, sale.Id, sale.Folio));
        }

        // 3. Venta cobrada lista para devolución / Nota de crédito (efectivo, público en general).
        await SaleAsync("devolucion", "Venta de contado en efectivo lista para devolución y nota de crédito (tipo E).", "Contabilidad → Devoluciones",
            publicCustomer, new SalesPaymentRequest { Method = SalesPaymentMethod.Cash, Instrument = PaymentInstrument.Cash, AmountTendered = 5_000m },
            [(block, 100m), (lime, 5m)], null, cancellationToken);

        // ---- Pedidos para rutear (pagados por SPEI) → pendientes de ruteo.
        foreach (var stop in RouteStops)
        {
            var customer = stop.Frequent ? frequent : null;
            var order = await SaleAsync(stop.Key, $"Pedido de reparto · {stop.Address}", "Logística → Planificación de rutas", customer,
                new SalesPaymentRequest { Method = SalesPaymentMethod.Cash, Instrument = PaymentInstrument.BankTransfer, Reference = $"SPEI-{stop.Key.ToUpperInvariant()}" },
                [(cement, 12m), (rebar, 10m)], stop, cancellationToken);
            if (order is { } fresh && fresh.Status != OrderStatus.PendingRouting)
            {
                var tracked = await db.DeliveryOrders.FirstAsync(item => item.Id == fresh.Id, cancellationToken);
                await transitions.ApplyAsync(tracked,
                    [OrderStatus.PendingValidation, OrderStatus.Validated, OrderStatus.PendingInventoryValidation, OrderStatus.InventoryValidated,
                     OrderStatus.PendingLogisticsValidation, OrderStatus.LogisticsValidated, OrderStatus.PendingRouting],
                    userId, "Escenario demo: pedido validado y listo para ruteo", Marker(stop.Key), cancellationToken);
                await db.SaveChangesAsync(cancellationToken);
            }
        }

        // ---- Unidades disponibles para el ruteo.
        foreach (var (plate, name, capacity) in new[] { (RouteVehiclePlate, "Torton Demo Norte", 8_000m), (SecondVehiclePlate, "Camioneta Demo 3.5 t", 3_500m) })
        {
            if (await db.Vehicles.AnyAsync(item => item.LicensePlate == plate, cancellationToken))
            {
                present.Add($"Unidad {plate}");
                continue;
            }

            db.Vehicles.Add(new Vehicle
            {
                Name = name, LicensePlate = plate, Capacity = capacity, Brand = "Demo", Model = "2026", IsActive = true, IsAvailable = true,
                WarehouseId = warehouse.Id, RowVersion = Guid.NewGuid().ToByteArray()[..8],
            });
            await db.SaveChangesAsync(cancellationToken);
            created.Add($"Unidad {plate} ({capacity:0} kg)");
        }

        if (!await db.CashRegisterCuts.AnyAsync(item => item.WarehouseId == warehouse.Id && item.ClosedAtUtc == null, cancellationToken))
        {
            warnings.Add("No quedó un corte de caja abierto en la Matriz: revisa si alguien lo cerró.");
        }
        else
        {
            items.Add(new("corte-caja", "Corte de caja del día abierto con efectivo, tarjeta y SPEI.", "Contabilidad → Corte de caja (arqueo y cierre)", null, null, null));
        }

        logger.LogInformation("Escenarios demo: {Created} creados, {Present} ya existían (por {UserId}).", created.Count, present.Count, userId);
        return new DemoSeedResult(created, present, warnings, items);

        async Task<DeliveryOrder?> SaleAsync(string key, string description, string where, Customer? customer, SalesPaymentRequest payment,
            (Material Material, decimal Quantity)[] lines,
            (string Key, string Customer, string Address, decimal Lat, decimal Lng, string Sector, bool Frequent)? stop, CancellationToken token)
        {
            var mark = Marker(key);
            if (await PaymentMarkedAsync(mark, token) is { } existing)
            {
                present.Add(description);
                items.Add(new(key, description, where, customer?.Id, existing.Id, existing.ExternalFolio));
                return null;
            }

            var request = SaleRequest(customer, warehouse.Id, [.. lines.Select(item => Line(item.Material, item.Quantity))], Weight(lines), payment,
                stop?.Address ?? customer?.DefaultDeliveryAddress ?? "Mostrador Matriz, Periférico Norte km 10, Mérida",
                stop?.Lat ?? customer?.DefaultLatitude, stop?.Lng ?? customer?.DefaultLongitude, stop?.Sector ?? customer?.DefaultSector ?? "Norte");
            if (stop is { } routed) request.Customer = routed.Customer;
            var sale = await sales.CreateAsync(request, token);
            await MarkAsync(sale.Id, mark, token);
            created.Add($"{description} ({sale.Folio})");
            items.Add(new(key, description, where, customer?.Id, sale.Id, sale.Folio));
            return await db.DeliveryOrders.AsNoTracking().FirstAsync(item => item.Id == sale.Id, token);
        }
    }

    private async Task<DeliveryOrder?> PaymentMarkedAsync(string marker, CancellationToken cancellationToken)
    {
        var orderId = await db.SalesPayments.AsNoTracking()
            .Where(item => item.Notes != null && item.Notes.Contains(marker))
            .Select(item => (int?)item.DeliveryOrderId)
            .FirstOrDefaultAsync(cancellationToken);
        return orderId is { } id ? await db.DeliveryOrders.AsNoTracking().FirstOrDefaultAsync(item => item.Id == id, cancellationToken) : null;
    }

    /// <summary>La nota del primer pago lleva la marca del escenario (así una segunda ejecución no duplica).</summary>
    private async Task MarkAsync(int orderId, string marker, CancellationToken cancellationToken)
    {
        var payment = await db.SalesPayments.Where(item => item.DeliveryOrderId == orderId).OrderBy(item => item.Id).FirstAsync(cancellationToken);
        payment.Notes = $"{payment.Notes} · Escenario demo {marker}".Trim(' ', '·');
        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task<(Customer Customer, bool Created)> CustomerAsync(string code, string legalName, string rfc, string contact, string phone,
        string email, string address, decimal lat, decimal lng, string sector, decimal income, CancellationToken cancellationToken)
    {
        var existing = await db.Customers.AsNoTracking().FirstOrDefaultAsync(item => item.CustomerCode == code, cancellationToken);
        if (existing is not null) return (existing, false);

        var customer = new Customer
        {
            CustomerCode = code, LegalName = legalName, TaxId = rfc, ContactName = contact, Phone = phone, Email = email,
            DefaultDeliveryAddress = address, DefaultSector = sector, DefaultLatitude = lat, DefaultLongitude = lng,
            FiscalRegime = "601", CfdiUse = "G03", FiscalPostalCode = "97000", DeclaredMonthlyIncome = income,
            IsCreditCandidate = false, CreditDays = 0,
        };
        db.Customers.Add(customer);
        await db.SaveChangesAsync(cancellationToken);
        return (await db.Customers.AsNoTracking().FirstAsync(item => item.Id == customer.Id, cancellationToken), true);
    }

    /// <summary>
    /// Historial crediticio entregado por el cliente (ya no se consulta el buró). Solo se registra si no hay uno vigente, así
    /// que también completa bases sembradas antes de este cambio. Devuelve true si lo creó.
    /// </summary>
    private async Task<bool> EnsureHistoryAsync(Customer customer, int score, CreditHistoryVerdict verdict, string? notes, CancellationToken cancellationToken)
    {
        if (await histories.CurrentAsync(customer.Id, cancellationToken) is not null) return false;
        await histories.RecordAsync(customer.Id, new RecordCreditHistoryRequest
        {
            DocumentType = CreditHistoryDocumentType.CustomerReport, DocumentReference = $"BC-DEMO-{customer.CustomerCode}",
            ReportDate = histories.Today.AddDays(-3), Score = score, ExternalMonthlyDebt = 0m, Verdict = verdict,
            Notes = notes ?? "Reporte de Buró de Crédito entregado por el cliente (datos muestra).",
        }, null, null, cancellationToken);
        return true;
    }

    private static SalesOrderLineRequest Line(Material material, decimal quantity) =>
        new() { MaterialId = material.Id, Quantity = quantity, FulfillmentAction = SalesOrderService.Reserve };

    /// <summary>Peso del pedido con el peso unitario del catálogo (sin peso, 1 kg por unidad): la capacidad de las unidades se mide en kg.</summary>
    private static decimal Weight(params (Material Material, decimal Quantity)[] lines) =>
        Math.Max(1m, lines.Sum(item => item.Quantity * (item.Material.WeightKg ?? 1m)));

    private static CreateSalesOrderRequest SaleRequest(Customer? customer, int warehouseId, List<SalesOrderLineRequest> lines, decimal weight, SalesPaymentRequest payment,
        string address, decimal? lat, decimal? lng, string sector) => new()
    {
        Customer = customer?.LegalName ?? "Público en general",
        CustomerId = customer?.Id,
        CustomerPhone = customer?.Phone is { Length: >= 10 } phone ? phone : "9990000000",
        Weight = Math.Round(weight, 2),
        DeliveryAddress = address,
        Sector = sector,
        DeliveryLatitude = lat,
        DeliveryLongitude = lng,
        WarehouseId = warehouseId,
        Lines = lines,
        Payment = payment,
    };
}
