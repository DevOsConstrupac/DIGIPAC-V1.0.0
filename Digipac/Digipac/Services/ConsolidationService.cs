using System.Globalization;
using System.Text;
using Digipac.Data;
using Digipac.DTOs;
using Digipac.Errors;
using Digipac.Models;
using Digipac.Security;
using Digipac.Workflow;
using Microsoft.EntityFrameworkCore;

namespace Digipac.Services;

/// <summary>
/// Consolidación tipo Mercado Libre: une en una sola parada los pedidos que van al mismo punto y propone cargas por zona
/// que respetan la capacidad de las unidades. Cada pedido conserva su folio y su estatus; el consolidado solo agrupa.
/// </summary>
public sealed class ConsolidationService(
    AppDbContext db,
    ICurrentUser currentUser,
    IBusinessClock clock,
    IConfiguration configuration,
    IUserScope? scope = null)
{
    public const int DefaultRadiusMeters = 150;

    public int RadiusMeters => Math.Clamp(configuration.GetValue("Logistics:Consolidation:RadiusMeters", DefaultRadiusMeters), 10, 2000);

    // ------------------------------------------------------------------ Reglas puras (probadas sin base de datos)

    /// <summary>Dirección comparable: sin acentos, minúsculas, sin signos y con abreviaturas comunes unificadas.</summary>
    public static string NormalizeAddress(string? address)
    {
        if (string.IsNullOrWhiteSpace(address)) return string.Empty;
        var decomposed = address.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);
        foreach (var ch in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) == UnicodeCategory.NonSpacingMark) continue;
            builder.Append(char.IsLetterOrDigit(ch) ? ch : ' ');
        }

        var words = builder.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Select(word => Abbreviations.TryGetValue(word, out var shortWord) ? shortWord : word)
            .Where(word => word.Length > 0 && !Fillers.Contains(word));
        return string.Join(' ', words);
    }

    private static readonly Dictionary<string, string> Abbreviations = new(StringComparer.Ordinal)
    {
        ["calle"] = "c", ["cll"] = "c", ["avenida"] = "av", ["avda"] = "av", ["colonia"] = "col", ["fraccionamiento"] = "fracc",
        ["fraccto"] = "fracc", ["carretera"] = "carr", ["yucatan"] = "yuc",
        ["por"] = "x", ["y"] = "x", ["entre"] = "x", ["numero"] = "", ["num"] = "", ["no"] = "", ["n"] = "",
    };

    private static readonly HashSet<string> Fillers = ["de", "la", "el", "los", "las", "del", "cp", "mexico", "mx"];

    public static double DistanceMeters(DeliveryOrder a, DeliveryOrder b) =>
        GeoSanity.IsUsable(a.DeliveryLatitude, a.DeliveryLongitude) && GeoSanity.IsUsable(b.DeliveryLatitude, b.DeliveryLongitude)
            ? MeridaZoning.DistanceKm(
                new GeoPoint((double)a.DeliveryLatitude!.Value, (double)a.DeliveryLongitude!.Value),
                new GeoPoint((double)b.DeliveryLatitude!.Value, (double)b.DeliveryLongitude!.Value)) * 1000
            : double.PositiveInfinity;

    /// <summary>
    /// Por qué dos pedidos van en la misma parada, o null si no: misma dirección normalizada, mismo cliente a menos del
    /// radio, o cualquier par a menos del radio. Siempre deben salir del mismo almacén.
    /// </summary>
    public static string? LinkReason(DeliveryOrder a, DeliveryOrder b, double radiusMeters)
    {
        if (a.SalesWarehouseId != b.SalesWarehouseId) return null;
        var addressA = NormalizeAddress(a.DeliveryAddress);
        if (addressA.Length > 0 && addressA == NormalizeAddress(b.DeliveryAddress)) return ConsolidationReasons.SameAddress;
        if (DistanceMeters(a, b) > radiusMeters) return null;
        return a.CustomerId is not null && a.CustomerId == b.CustomerId ? ConsolidationReasons.SameCustomer : ConsolidationReasons.Nearby;
    }

    /// <summary>Agrupa (componentes conexos) los pedidos que comparten parada. Devuelve todos los grupos, incluidos los de 1.</summary>
    public static List<List<DeliveryOrder>> Group(IReadOnlyList<DeliveryOrder> orders, double radiusMeters)
    {
        var parent = Enumerable.Range(0, orders.Count).ToArray();
        int Find(int i) => parent[i] == i ? i : parent[i] = Find(parent[i]);
        for (var i = 0; i < orders.Count; i++)
        for (var j = i + 1; j < orders.Count; j++)
        {
            if (LinkReason(orders[i], orders[j], radiusMeters) is not null) parent[Find(i)] = Find(j);
        }

        return Enumerable.Range(0, orders.Count).GroupBy(Find)
            .Select(group => group.Select(index => orders[index]).ToList())
            .OrderBy(group => group.Min(order => RoutePlanningService.Tier(order)))
            .ThenBy(group => group.Min(order => order.CreatedAt))
            .ToList();
    }

    /// <summary>El motivo más fuerte que comparten todos los pedidos del grupo.</summary>
    public static string ReasonOf(IReadOnlyList<DeliveryOrder> group)
    {
        var addresses = group.Select(order => NormalizeAddress(order.DeliveryAddress)).Distinct().ToList();
        if (addresses.Count == 1 && addresses[0].Length > 0) return ConsolidationReasons.SameAddress;
        return group.All(order => order.CustomerId is not null && order.CustomerId == group[0].CustomerId)
            ? ConsolidationReasons.SameCustomer
            : ConsolidationReasons.Nearby;
    }

    public static double MaxDistance(IReadOnlyList<DeliveryOrder> group)
    {
        double max = 0;
        for (var i = 0; i < group.Count; i++)
        for (var j = i + 1; j < group.Count; j++)
        {
            var distance = DistanceMeters(group[i], group[j]);
            if (!double.IsInfinity(distance)) max = Math.Max(max, distance);
        }

        return Math.Round(max, 1);
    }

    /// <summary>
    /// Reordena la secuencia para que los pedidos de un mismo consolidado queden juntos (una sola parada), en la
    /// posición del primero que aparece. El resto conserva su orden.
    /// </summary>
    public static List<T> KeepTogether<T>(IReadOnlyList<T> items, Func<T, int> orderIdOf, IReadOnlyDictionary<int, int> consolidationOf)
    {
        var result = new List<T>(items.Count);
        var placed = new HashSet<int>();
        foreach (var item in items)
        {
            if (!consolidationOf.TryGetValue(orderIdOf(item), out var group))
            {
                result.Add(item);
                continue;
            }

            if (!placed.Add(group)) continue;
            result.AddRange(items.Where(other => consolidationOf.TryGetValue(orderIdOf(other), out var g) && g == group));
        }

        return result;
    }

    /// <summary>Número de paradas reales: un consolidado cuenta como una.</summary>
    public static int StopCount(IEnumerable<int> orderIds, IReadOnlyDictionary<int, int> consolidationOf) =>
        orderIds.Select(id => consolidationOf.TryGetValue(id, out var group) ? -group : id).Distinct().Count();

    /// <summary>Pedido → consolidado abierto para los pedidos indicados.</summary>
    public static async Task<Dictionary<int, int>> OpenMembershipAsync(AppDbContext db, IReadOnlyCollection<int> orderIds, CancellationToken cancellationToken)
    {
        if (orderIds.Count == 0) return [];
        return await db.ConsolidationOrders.AsNoTracking()
            .Where(member => member.RemovedAtUtc == null && orderIds.Contains(member.OrderId))
            .Join(db.Consolidations.Where(item => item.Status == ConsolidationStatus.Open),
                member => member.ConsolidationId, item => item.Id, (member, item) => new { member.OrderId, item.Id })
            .ToDictionaryAsync(item => item.OrderId, item => item.Id, cancellationToken);
    }

    /// <summary>Pedido → folio del consolidado vigente (para listas y la hoja de ruta).</summary>
    public static async Task<Dictionary<int, (int Id, string Folio)>> FoliosForOrdersAsync(AppDbContext db, IReadOnlyCollection<int> orderIds, CancellationToken cancellationToken)
    {
        if (orderIds.Count == 0) return [];
        var rows = await db.ConsolidationOrders.AsNoTracking()
            .Where(member => member.RemovedAtUtc == null && orderIds.Contains(member.OrderId))
            .Join(db.Consolidations.Where(item => item.Status == ConsolidationStatus.Open),
                member => member.ConsolidationId, item => item.Id, (member, item) => new { member.OrderId, item.Id, item.FolioPrefix })
            .ToListAsync(cancellationToken);
        return rows.ToDictionary(row => row.OrderId, row => (row.Id, Folios.Build(row.FolioPrefix, FolioTypes.Consolidation, row.Id)));
    }

    // ------------------------------------------------------------------ Sugerencia

    public async Task<ConsolidationSuggestionResponse> SuggestAsync(DateTime? date, int? warehouseId, string? zone, CancellationToken cancellationToken)
    {
        var routeDate = clock.ToBusinessDate(date ?? DateTime.UtcNow);
        var radius = RadiusMeters;
        var notes = new List<string>();
        var pending = await PendingAsync(routeDate, warehouseId, cancellationToken);
        if (zone is { Length: > 0 }) pending.RemoveAll(order => RoutePlanningService.ZoneOf(order) != zone);

        var membership = await OpenMembershipAsync(db, pending.Select(order => order.Id).ToList(), cancellationToken);
        var existingIds = membership.Values.Distinct().ToList();
        var existing = existingIds.Count == 0 ? [] : await db.Consolidations.AsNoTracking().Where(item => existingIds.Contains(item.Id)).ToListAsync(cancellationToken);

        var units = new List<(SuggestedGroup Group, List<DeliveryOrder> Orders)>();
        foreach (var consolidation in existing)
        {
            var members = pending.Where(order => membership.GetValueOrDefault(order.Id) == consolidation.Id).ToList();
            if (members.Count > 0) units.Add((ToSuggested(members, $"C{consolidation.Id}", consolidation), members));
        }

        var loose = pending.Where(order => !membership.ContainsKey(order.Id)).ToList();
        foreach (var group in Group(loose, radius))
        {
            units.Add((ToSuggested(group, "P" + string.Join('-', group.Select(order => order.Id).Order()), null), group));
        }

        var groups = units.Where(unit => unit.Orders.Count > 1).Select(unit => unit.Group).ToList();
        var (loads, unassigned) = await ProposeLoadsAsync(units, notes, cancellationToken);
        var invalid = pending.Count(order => !GeoSanity.IsUsable(order.DeliveryLatitude, order.DeliveryLongitude));
        if (invalid > 0) notes.Add($"{invalid} pedido(s) sin coordenadas válidas: solo se consolidan si la dirección coincide.");

        return new ConsolidationSuggestionResponse(routeDate, radius, pending.Count, pending.Count, units.Count, groups, loads, unassigned, notes);
    }

    private static SuggestedGroup ToSuggested(List<DeliveryOrder> orders, string key, Consolidation? existing)
    {
        var lead = orders.OrderByDescending(order => order.Weight).ThenBy(order => order.Id).First();
        var reason = existing?.Reason ?? ReasonOf(orders);
        var zone = existing?.Zone ?? RoutePlanningService.ZoneOf(lead);
        return new SuggestedGroup(key, existing?.Id, existing?.Folio, reason, ConsolidationReasons.Label(reason), zone,
            MeridaZoning.RoutingZoneName(zone), lead.SalesWarehouseId, existing?.Customer ?? lead.Customer,
            existing?.DeliveryAddress ?? lead.DeliveryAddress, orders.Sum(order => order.Weight), MaxDistance(orders),
            orders.Select(order => new SuggestedOrder(order.Id, order.ExternalFolio, order.Customer, order.DeliveryAddress, order.Weight,
                order.IsPriority, order.PriorityLevel)).ToList());
    }

    /// <summary>Primer ajuste por zona: cada parada (consolidada o suelta) va completa a la unidad más grande donde quepa.</summary>
    private async Task<(List<ProposedLoad> Loads, List<int> Unassigned)> ProposeLoadsAsync(
        List<(SuggestedGroup Group, List<DeliveryOrder> Orders)> units, List<string> notes, CancellationToken cancellationToken)
    {
        var vehicles = await db.Vehicles.AsNoTracking()
            .Where(vehicle => vehicle.IsActive && vehicle.IsAvailable && vehicle.CurrentLoadId == null)
            .OrderByDescending(vehicle => vehicle.Capacity).ThenBy(vehicle => vehicle.Id)
            .Select(vehicle => new { vehicle.Id, vehicle.Name, vehicle.Capacity })
            .ToListAsync(cancellationToken);
        if (vehicles.Count == 0)
        {
            notes.Add("No hay unidades disponibles: solo se proponen las paradas consolidadas.");
            return ([], units.SelectMany(unit => unit.Orders.Select(order => order.Id)).ToList());
        }

        var loads = new List<ProposedLoad>();
        var free = vehicles.ToList();
        var unassigned = new List<int>();
        foreach (var zoneUnits in units.GroupBy(unit => unit.Group.Zone).OrderByDescending(group => group.Sum(unit => unit.Group.Weight)))
        {
            var remaining = zoneUnits.OrderBy(unit => unit.Orders.Min(order => RoutePlanningService.Tier(order)))
                .ThenByDescending(unit => unit.Group.Weight).ToList();
            while (remaining.Count > 0 && free.Count > 0)
            {
                var vehicle = free.First();
                var picked = new List<(SuggestedGroup Group, List<DeliveryOrder> Orders)>();
                decimal weight = 0;
                foreach (var unit in remaining)
                {
                    if (picked.Count >= RoutePlanningService.MaxStopsPerRoute) break;
                    if (weight + unit.Group.Weight > vehicle.Capacity) continue;
                    picked.Add(unit);
                    weight += unit.Group.Weight;
                }

                if (picked.Count == 0) break;
                free.Remove(vehicle);
                remaining.RemoveAll(unit => picked.Contains(unit));
                loads.Add(new ProposedLoad(vehicle.Id, vehicle.Name, vehicle.Capacity, zoneUnits.Key, MeridaZoning.RoutingZoneName(zoneUnits.Key), weight,
                    vehicle.Capacity > 0 ? Math.Round(weight / vehicle.Capacity * 100, 1) : 0, picked.Count, picked.Sum(unit => unit.Orders.Count),
                    picked.Select(unit => unit.Orders.Count > 1
                        ? $"{unit.Group.ConsolidationFolio ?? "Consolidado sugerido"} · {unit.Orders.Count} pedidos · {unit.Group.Customer}"
                        : $"{unit.Orders[0].ExternalFolio ?? $"#{unit.Orders[0].Id}"} · {unit.Orders[0].Customer}").ToList(),
                    picked.SelectMany(unit => unit.Orders.Select(order => order.Id)).ToList()));
            }

            unassigned.AddRange(remaining.SelectMany(unit => unit.Orders.Select(order => order.Id)));
        }

        if (unassigned.Count > 0) notes.Add($"{unassigned.Count} pedido(s) no caben en las unidades disponibles.");
        return (loads, unassigned);
    }

    // ------------------------------------------------------------------ Alta y administración

    public async Task<ConsolidationResponse> CreateAsync(CreateConsolidationRequest request, CancellationToken cancellationToken)
    {
        var routeDate = clock.ToBusinessDate(request.RouteDate ?? DateTime.UtcNow);
        var ids = request.OrderIds.Distinct().ToList();
        if (ids.Count < 2) throw new BadRequestException("Un consolidado agrupa al menos 2 pedidos distintos.", "consolidation.too_few_orders");

        var orders = await db.DeliveryOrders.AsNoTracking().Where(order => ids.Contains(order.Id)).ToListAsync(cancellationToken);
        if (orders.Count != ids.Count) throw new NotFoundException("Uno o más pedidos no existen.", "order.not_found");
        await ValidateCandidatesAsync(orders, cancellationToken);

        var groups = Group(orders, RadiusMeters);
        if (groups.Count > 1)
        {
            throw new BusinessRuleException(
                $"Los pedidos no comparten punto de entrega: deben tener la misma dirección, o estar a menos de {RadiusMeters} m, " +
                "y salir del mismo almacén. Grupos posibles: " +
                string.Join(" | ", groups.Select(group => string.Join(", ", group.Select(order => order.ExternalFolio ?? $"#{order.Id}")))),
                "consolidation.not_same_stop");
        }

        var consolidation = Build(orders, routeDate, request.Notes);
        db.Consolidations.Add(consolidation);
        await db.SaveChangesAsync(cancellationToken);
        return await GetAsync(consolidation.Id, cancellationToken);
    }

    /// <summary>Crea los consolidados sugeridos (todos, o solo las claves aceptadas).</summary>
    public async Task<IReadOnlyList<ConsolidationResponse>> ApplySuggestionAsync(ApplyConsolidationSuggestionRequest request, CancellationToken cancellationToken)
    {
        var suggestion = await SuggestAsync(request.Date, request.WarehouseId, request.Zone, cancellationToken);
        var accepted = suggestion.Groups.Where(group => group.ConsolidationId is null &&
                                                        (request.GroupKeys is not { Count: > 0 } keys || keys.Contains(group.Key))).ToList();
        if (accepted.Count == 0) return [];

        var ids = accepted.SelectMany(group => group.Orders.Select(order => order.OrderId)).ToList();
        var orders = await db.DeliveryOrders.AsNoTracking().Where(order => ids.Contains(order.Id)).ToDictionaryAsync(order => order.Id, cancellationToken);
        await ValidateCandidatesAsync(orders.Values.ToList(), cancellationToken);

        var created = accepted.Select(group => Build(group.Orders.Select(order => orders[order.OrderId]).ToList(), suggestion.Date, null)).ToList();
        db.Consolidations.AddRange(created);
        await db.SaveChangesAsync(cancellationToken);

        var result = new List<ConsolidationResponse>();
        foreach (var item in created) result.Add(await GetAsync(item.Id, cancellationToken));
        return result;
    }

    private Consolidation Build(IReadOnlyList<DeliveryOrder> orders, DateTime routeDate, string? notes)
    {
        var userId = currentUser.RequireId();
        var lead = orders.OrderByDescending(order => order.Weight).ThenBy(order => order.Id).First();
        var located = orders.Where(order => GeoSanity.IsUsable(order.DeliveryLatitude, order.DeliveryLongitude)).ToList();
        var now = DateTime.UtcNow;
        return new Consolidation
        {
            WarehouseId = lead.SalesWarehouseId,
            RouteDate = routeDate.Date,
            Zone = RoutePlanningService.ZoneOf(lead),
            Reason = ReasonOf(orders),
            StopKey = Truncate(NormalizeAddress(lead.DeliveryAddress), 300),
            Customer = Truncate(orders.Select(order => order.Customer).Distinct().Count() == 1 ? lead.Customer : $"{lead.Customer} y otros", 200),
            DeliveryAddress = Truncate(lead.DeliveryAddress, 500),
            Latitude = located.Count > 0 ? Math.Round(located.Average(order => order.DeliveryLatitude!.Value), 6) : null,
            Longitude = located.Count > 0 ? Math.Round(located.Average(order => order.DeliveryLongitude!.Value), 6) : null,
            TotalWeight = orders.Sum(order => order.Weight),
            Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim(),
            CreatedAtUtc = now,
            CreatedByUserId = userId,
            Orders = orders.Select(order => new ConsolidationOrder { OrderId = order.Id, AddedAtUtc = now, AddedByUserId = userId }).ToList(),
        };
    }

    private async Task ValidateCandidatesAsync(IReadOnlyList<DeliveryOrder> orders, CancellationToken cancellationToken)
    {
        var notPending = orders.Where(order => order.Status != OrderStatus.PendingRouting).ToList();
        if (notPending.Count > 0)
        {
            throw new ConflictException(
                $"Solo se consolidan pedidos pendientes de ruteo: {string.Join(", ", notPending.Select(order => order.ExternalFolio ?? $"#{order.Id}"))}.",
                "consolidation.order_not_pending");
        }

        var ids = orders.Select(order => order.Id).ToList();
        var current = await OpenMembershipAsync(db, ids, cancellationToken);
        if (current.Count > 0)
        {
            throw new ConflictException(
                $"Los pedidos {string.Join(", ", current.Keys.Order().Select(id => $"#{id}"))} ya están en otro consolidado abierto.",
                "consolidation.order_already_consolidated");
        }

        var onLoads = await BlockedAsync(ids, cancellationToken);
        if (onLoads.Count > 0)
        {
            throw new ConflictException(
                $"Los pedidos {string.Join(", ", onLoads.Order().Select(id => $"#{id}"))} ya están en una carga activa; sácalos antes de consolidar.",
                "consolidation.order_on_load");
        }

        var allowed = await AllowedWarehousesAsync(cancellationToken);
        if (allowed is not null && orders.Any(order => order.SalesWarehouseId is { } id && !allowed.Contains(id)))
        {
            throw new ForbiddenException("Solo puedes consolidar pedidos de tu sucursal.", "scope.foreign_warehouse");
        }
    }

    public async Task<ConsolidationResponse> RemoveOrderAsync(int id, int orderId, ConsolidationDecisionRequest request, CancellationToken cancellationToken)
    {
        var consolidation = await TrackedOpenAsync(id, cancellationToken);
        var member = consolidation.Orders.FirstOrDefault(item => item.OrderId == orderId && item.RemovedAtUtc == null)
            ?? throw new NotFoundException("El pedido no está en este consolidado.", "consolidation.order_not_member");

        var userId = currentUser.RequireId();
        member.RemovedAtUtc = DateTime.UtcNow;
        member.RemovedByUserId = userId;
        member.RemovalReason = Truncate(request.Reason.Trim(), 500);

        var activeIds = consolidation.Orders.Where(item => item.RemovedAtUtc == null).Select(item => item.OrderId).ToList();
        if (activeIds.Count < 2)
        {
            Cancel(consolidation, userId, $"Quedó con menos de 2 pedidos al retirar #{orderId}: {request.Reason.Trim()}");
        }
        else
        {
            consolidation.TotalWeight = await db.DeliveryOrders.AsNoTracking().Where(order => activeIds.Contains(order.Id))
                .SumAsync(order => order.Weight, cancellationToken);
        }

        await db.SaveChangesAsync(cancellationToken);
        return await GetAsync(id, cancellationToken);
    }

    public async Task<ConsolidationResponse> CancelAsync(int id, ConsolidationDecisionRequest request, CancellationToken cancellationToken)
    {
        var consolidation = await TrackedOpenAsync(id, cancellationToken);
        Cancel(consolidation, currentUser.RequireId(), request.Reason.Trim());
        await db.SaveChangesAsync(cancellationToken);
        return await GetAsync(id, cancellationToken);
    }

    private static void Cancel(Consolidation consolidation, string userId, string reason)
    {
        var now = DateTime.UtcNow;
        consolidation.Status = ConsolidationStatus.Cancelled;
        consolidation.CancelledAtUtc = now;
        consolidation.CancelledByUserId = userId;
        consolidation.CancellationReason = Truncate(reason, 500);
        foreach (var member in consolidation.Orders.Where(item => item.RemovedAtUtc == null))
        {
            member.RemovedAtUtc = now;
            member.RemovedByUserId = userId;
            member.RemovalReason = "Consolidado cancelado.";
        }
    }

    /// <summary>Solo se edita un consolidado abierto que todavía no está en una carga activa.</summary>
    private async Task<Consolidation> TrackedOpenAsync(int id, CancellationToken cancellationToken)
    {
        var consolidation = await db.Consolidations.Include(item => item.Orders).Include(item => item.Load)
                                .FirstOrDefaultAsync(item => item.Id == id, cancellationToken)
                            ?? throw new NotFoundException("El consolidado no existe.", "consolidation.not_found");
        await EnsureInScopeAsync(consolidation.WarehouseId, cancellationToken);
        var stage = ConsolidationStages.Of(consolidation.Status, consolidation.Load?.Status);
        if (stage != ConsolidationStages.Open)
        {
            throw new ConflictException(
                $"El consolidado {consolidation.Folio} está «{ConsolidationStages.Label(stage)}»; solo se modifica mientras está abierto.",
                "consolidation.not_open");
        }

        return consolidation;
    }

    // ------------------------------------------------------------------ Consulta

    public async Task<IReadOnlyList<ConsolidationResponse>> ListAsync(DateTime? date, string? stage, int? warehouseId, CancellationToken cancellationToken)
    {
        var query = db.Consolidations.AsNoTracking().Include(item => item.Load).Include(item => item.Orders).AsQueryable();
        if (date is { } day)
        {
            var routeDate = clock.ToBusinessDate(day).Date;
            query = query.Where(item => item.RouteDate == routeDate);
        }

        var allowed = await AllowedWarehousesAsync(cancellationToken);
        if (allowed is not null) query = query.Where(item => item.WarehouseId == null || allowed.Contains(item.WarehouseId.Value));
        if (warehouseId is { } wid) query = query.Where(item => item.WarehouseId == wid);

        var items = await query.OrderByDescending(item => item.RouteDate).ThenByDescending(item => item.Id).Take(300).ToListAsync(cancellationToken);
        var responses = await ToResponsesAsync(items, cancellationToken);
        return stage is { Length: > 0 } ? responses.Where(item => item.Stage == stage).ToList() : responses;
    }

    public async Task<ConsolidationResponse> GetAsync(int id, CancellationToken cancellationToken)
    {
        var item = await db.Consolidations.AsNoTracking().Include(x => x.Load).Include(x => x.Orders)
                       .FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
                   ?? throw new NotFoundException("El consolidado no existe.", "consolidation.not_found");
        await EnsureInScopeAsync(item.WarehouseId, cancellationToken);
        return (await ToResponsesAsync([item], cancellationToken))[0];
    }

    /// <summary>Historial de consolidados de un pedido (trazabilidad individual).</summary>
    public async Task<IReadOnlyList<ConsolidationResponse>> ForOrderAsync(int orderId, CancellationToken cancellationToken)
    {
        var items = await db.Consolidations.AsNoTracking().Include(x => x.Load).Include(x => x.Orders)
            .Where(x => x.Orders.Any(member => member.OrderId == orderId))
            .OrderByDescending(x => x.Id).ToListAsync(cancellationToken);
        return await ToResponsesAsync(items, cancellationToken);
    }

    private async Task<List<ConsolidationResponse>> ToResponsesAsync(IReadOnlyList<Consolidation> items, CancellationToken cancellationToken)
    {
        var orderIds = items.SelectMany(item => item.Orders.Select(member => member.OrderId)).Distinct().ToList();
        var orders = await db.DeliveryOrders.AsNoTracking().Where(order => orderIds.Contains(order.Id))
            .Select(order => new { order.Id, order.ExternalFolio, order.Customer, order.DeliveryAddress, order.Weight, order.Status })
            .ToDictionaryAsync(order => order.Id, cancellationToken);

        return items.Select(item =>
        {
            var stage = ConsolidationStages.Of(item.Status, item.Load?.Status);
            var members = item.Orders.OrderBy(member => member.RemovedAtUtc is null ? 0 : 1).ThenBy(member => member.Id).Select(member =>
            {
                var order = orders.GetValueOrDefault(member.OrderId);
                return new ConsolidationOrderResponse(member.OrderId, order?.ExternalFolio, order?.Customer ?? string.Empty,
                    order?.DeliveryAddress ?? string.Empty, order?.Weight ?? 0, order?.Status.ToString() ?? string.Empty,
                    order is null ? string.Empty : WorkflowDefinitions.StatusLabel(order.Status),
                    member.AddedAtUtc, member.AddedByUserId, member.RemovedAtUtc, member.RemovalReason);
            }).ToList();
            string[] actions = stage == ConsolidationStages.Open ? ["remove-order", "cancel"] : [];
            return new ConsolidationResponse(item.Id, item.Folio, item.WarehouseId, item.RouteDate, item.Zone, MeridaZoning.RoutingZoneName(item.Zone),
                item.Reason, ConsolidationReasons.Label(item.Reason), item.Customer, item.DeliveryAddress, item.Latitude, item.Longitude,
                item.TotalWeight, item.Status, stage, ConsolidationStages.Label(stage), item.Load is null ? null : item.LoadId, item.Load?.Folio,
                item.Notes, item.CreatedAtUtc, item.CreatedByUserId, item.CancelledAtUtc, item.CancellationReason, members, actions);
        }).ToList();
    }

    // ------------------------------------------------------------------ Apoyo

    private async Task<List<DeliveryOrder>> PendingAsync(DateTime routeDate, int? warehouseId, CancellationToken cancellationToken)
    {
        var allowed = await AllowedWarehousesAsync(cancellationToken);
        var query = db.DeliveryOrders.AsNoTracking()
            .Where(order => order.Status == OrderStatus.PendingRouting &&
                            (order.ScheduledDate == null || order.ScheduledDate.Value.Date <= routeDate));
        if (allowed is not null) query = query.Where(order => order.SalesWarehouseId == null || allowed.Contains(order.SalesWarehouseId.Value));
        if (warehouseId is { } wid) query = query.Where(order => order.SalesWarehouseId == wid);
        var orders = await query.ToListAsync(cancellationToken);

        var blocked = await BlockedAsync(orders.Select(order => order.Id).ToList(), cancellationToken);
        return orders.Where(order => !blocked.Contains(order.Id)).ToList();
    }

    /// <summary>Pedidos que ya viajan en una carga vigente (no cancelada ni retornada).</summary>
    private async Task<HashSet<int>> BlockedAsync(IReadOnlyCollection<int> ids, CancellationToken cancellationToken) =>
        ids.Count == 0
            ? []
            : (await db.LoadOrders.AsNoTracking()
                .Where(item => ids.Contains(item.OrderId) && item.Load.Status != LoadStatus.Cancelled && item.Load.Status != LoadStatus.Returned)
                .Select(item => item.OrderId).ToListAsync(cancellationToken)).ToHashSet();

    /// <summary>null = alcance global; si no, la sucursal del usuario y su almacén principal.</summary>
    private async Task<HashSet<int>?> AllowedWarehousesAsync(CancellationToken cancellationToken)
    {
        var current = scope is null ? WarehouseScope.Global : await scope.RequireAsync(cancellationToken);
        if (current.IsGlobal || current.WarehouseId is not { } own) return null;
        var main = await db.Warehouses.AsNoTracking().Where(item => item.Id == own)
            .Select(item => item.MainWarehouseId).FirstOrDefaultAsync(cancellationToken);
        return main is { } mainId ? [own, mainId] : [own];
    }

    private async Task EnsureInScopeAsync(int? warehouseId, CancellationToken cancellationToken)
    {
        var allowed = await AllowedWarehousesAsync(cancellationToken);
        if (allowed is not null && warehouseId is { } id && !allowed.Contains(id))
        {
            throw new ForbiddenException("El consolidado es de otra sucursal.", "scope.foreign_warehouse");
        }
    }

    private static string Truncate(string value, int max) => value.Length <= max ? value : value[..max];
}
