using Digipac.DTOs;
using Digipac.Models;
using Digipac.Services;

namespace Digipac.Security;

/// <summary>Recorta en el servidor lo que cada rol operativo no debe ver; ocultarlo solo en la interfaz no basta.</summary>
public static class RoleDataVisibility
{
    public static readonly IReadOnlySet<PurchaseOrderStatus> WarehousePurchaseStatuses = new HashSet<PurchaseOrderStatus>
    {
        PurchaseOrderStatus.Approved,
        PurchaseOrderStatus.PartiallyReceived,
        PurchaseOrderStatus.Received,
    };

    private static bool Is(string? role, string expected) =>
        string.Equals(role?.Trim(), expected, StringComparison.OrdinalIgnoreCase);

    public static bool HidesOrderFinancials(string? role) => Is(role, AppRoles.Warehouse) || Is(role, AppRoles.Driver);

    /// <summary>La orden debe venir sin seguimiento de EF (AsNoTracking): se modifica en memoria.</summary>
    public static DeliveryOrder RedactFinancials(DeliveryOrder order)
    {
        order.Subtotal = 0m;
        order.TaxAmount = 0m;
        order.Total = 0m;
        order.AmountPaid = 0m;
        order.DeliverySurcharge = 0m;
        return order;
    }

    public static DeliveryOrder ForRole(DeliveryOrder order, string? role) =>
        HidesOrderFinancials(role) ? RedactFinancials(order) : order;

    public static bool HidesInventoryCosts(string? role) => Is(role, AppRoles.Sales);

    public static bool HidesPurchaseCosts(string? role) => Is(role, AppRoles.Warehouse);

    public static bool CanSeePurchase(string? role, string status) =>
        !HidesPurchaseCosts(role)
        || (Enum.TryParse<PurchaseOrderStatus>(status, out var parsed) && WarehousePurchaseStatuses.Contains(parsed));

    public static PurchaseOrderResponse ForRole(PurchaseOrderResponse order, string? role)
    {
        if (AppRoles.IsReadOnly(role))
        {
            return order with { AvailableActions = [] };
        }

        if (!HidesPurchaseCosts(role))
        {
            return order;
        }

        return order with
        {
            TotalAmount = 0m,
            Lines = order.Lines.Select(line => line with { UnitCost = 0m, TotalCost = 0m }).ToList(),
            AvailableActions = (order.AvailableActions ?? []).Where(action => action == PurchaseActions.Receive).ToList(),
            CostsHidden = true,
        };
    }

    /// <summary>Almacén ve qué llegó y qué se rechazó, pero no costos, tipo de cambio ni póliza.</summary>
    public static PurchaseReceiptResponse ForRole(PurchaseReceiptResponse receipt, string? role)
    {
        if (!HidesPurchaseCosts(role)) return receipt;

        return receipt with
        {
            ExchangeRate = 0m,
            Subtotal = 0m,
            SubtotalMxn = 0m,
            CostVarianceReason = null,
            AccountingEntryFolio = null,
            Lines = receipt.Lines.Select(line => line with
            {
                OrderedUnitCost = 0m, UnitCost = 0m, UnitCostMxn = 0m, TotalCostMxn = 0m, CostVariancePercent = 0m,
                PreviousAverageCost = null, NewAverageCost = null,
            }).ToList(),
            CostsHidden = true,
        };
    }
}
