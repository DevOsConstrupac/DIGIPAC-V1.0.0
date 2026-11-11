using LOGAPI_CON.DTOs;
using LOGAPI_CON.Models;
using LOGAPI_CON.Workflow;

namespace LOGAPI_CON.Services;

/// <summary>
/// Adaptador del endpoint heredado PATCH /api/Orders/{id}/estatus.
/// Ya no contiene reglas de transición propias (las tablas del flujo anterior permitían saltar la
/// validación de Supervisión, entregar sin evidencia y reactivar pedidos cancelados). Traduce el
/// estatus destino a una acción del flujo por departamento y la ejecuta en <see cref="WorkflowService"/>,
/// con las mismas validaciones que la interfaz de trabajo: departamento responsable, propiedad de la
/// carga del chofer, evidencia de entrega, liberación de reservas, concurrencia y notificaciones.
/// </summary>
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
