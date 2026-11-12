using Digipac.DTOs;
using Digipac.Models;
using Digipac.Workflow;

namespace Digipac.Services;

/// <summary>Adaptador del endpoint heredado PATCH /api/Orders/{id}/estatus; las reglas viven en WorkflowDefinitions.</summary>
public sealed class OrderStatusService(WorkflowService workflow)
{
    public async Task<DeliveryOrder> ChangeStatusAsync(
        int orderId,
        OrderStatus newStatus,
        string reason,
        string? ticketReference,
        bool isRollback,
        CancellationToken cancellationToken = default)
    {
        var detail = await workflow.ExecuteTransitionAsync(
            orderId,
            newStatus,
            isRollback,
            new WorkflowActionRequest { Reason = reason },
            ticketReference,
            cancellationToken);

        return detail.Order;
    }
}
