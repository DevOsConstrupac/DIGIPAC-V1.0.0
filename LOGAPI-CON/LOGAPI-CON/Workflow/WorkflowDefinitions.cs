using LOGAPI_CON.Models;
using LOGAPI_CON.Security;

namespace LOGAPI_CON.Workflow;

public enum WorkflowActionKind
{
    /// <summary>Completa la tarea y pasa el pedido al siguiente departamento.</summary>
    Advance,
    /// <summary>Regresa el pedido a un departamento anterior (requiere motivo).</summary>
    Return,
    /// <summary>Cancela el pedido (requiere motivo).</summary>
    Cancel,
    /// <summary>La tarea se resuelve en otro módulo (ruteo, cargas).</summary>
    Navigate,
    /// <summary>Entrega al cliente: exige al menos una evidencia fotográfica.</summary>
    Deliver,
    /// <summary>Entrega parcial: exige peso entregado y nueva fecha.</summary>
    Partial
}

public sealed record WorkflowAction(
    string Code,
    string Label,
    WorkflowActionKind Kind,
    IReadOnlyList<OrderStatus> Path,
    bool RequiresReason = false,
    string Style = "primary",
    string? NavigateTo = null,
    string? Help = null);

public sealed record WorkflowStage(
    OrderStatus Status,
    string Department,
    string TaskTitle,
    string Instructions,
    IReadOnlyList<WorkflowAction> Actions);

/// <summary>
/// Catálogo único del flujo por departamento. Cada estatus no terminal pertenece a exactamente
/// un departamento (rol), que es quien tiene la tarea pendiente. Es la fuente de verdad para la
/// bandeja de tareas, la interfaz de trabajo y las notificaciones.
/// </summary>
public static class WorkflowDefinitions
{
    public static readonly IReadOnlyDictionary<string, string> DepartmentLabels =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            [AppRoles.Sales] = "Ventas",
            [AppRoles.Inventory] = "Inventario",
            [AppRoles.Logistics] = "Logística",
            [AppRoles.Supervisor] = "Supervisión",
            [AppRoles.Driver] = "Chofer"
        };

    /// <summary>Roles con visibilidad y capacidad de actuar sobre todas las etapas.</summary>
    public static readonly IReadOnlyCollection<string> SupervisoryRoles =
        [AppRoles.Administrator, AppRoles.Owner, AppRoles.IT];

    public static readonly IReadOnlyCollection<OrderStatus> TerminalStatuses =
        [OrderStatus.Finished, OrderStatus.Cancelled, OrderStatus.Special];

    private static WorkflowAction Cancel(string label = "Cancelar pedido") =>
        new("cancel", label, WorkflowActionKind.Cancel, [OrderStatus.Cancelled], RequiresReason: true, Style: "danger");

    private static readonly WorkflowStage[] Stages =
    [
        new(OrderStatus.Created, AppRoles.Sales, "Validar pedido de venta",
            "Confirma cliente, dirección, sector, peso y fecha solicitada antes de enviarlo a Inventario.",
            [
                new("approve", "Validar y enviar a Inventario", WorkflowActionKind.Advance,
                    [OrderStatus.Validated, OrderStatus.PendingInventoryValidation]),
                Cancel()
            ]),

        new(OrderStatus.Validated, AppRoles.Sales, "Enviar a Inventario",
            "El pedido está validado; envíalo a Inventario para confirmar existencias.",
            [
                new("approve", "Enviar a Inventario", WorkflowActionKind.Advance, [OrderStatus.PendingInventoryValidation]),
                Cancel()
            ]),

        new(OrderStatus.PendingInventoryValidation, AppRoles.Inventory, "Validar existencia de material",
            "Verifica que el material esté disponible o reservado en el almacén de surtido.",
            [
                new("approve", "Existencia confirmada · enviar a Logística", WorkflowActionKind.Advance,
                    [OrderStatus.InventoryValidated, OrderStatus.PendingLogisticsValidation]),
                new("return", "Devolver a Ventas", WorkflowActionKind.Return, [OrderStatus.Created],
                    RequiresReason: true, Style: "secondary")
            ]),

        new(OrderStatus.InventoryValidated, AppRoles.Inventory, "Enviar a Logística",
            "La existencia fue validada; turna el pedido a Logística.",
            [
                new("approve", "Enviar a Logística", WorkflowActionKind.Advance, [OrderStatus.PendingLogisticsValidation])
            ]),

        new(OrderStatus.PendingLogisticsValidation, AppRoles.Logistics, "Validar datos logísticos",
            "Revisa dirección, coordenadas, peso y ventana de entrega antes de liberarlo a ruteo.",
            [
                new("approve", "Liberar a ruteo", WorkflowActionKind.Advance,
                    [OrderStatus.LogisticsValidated, OrderStatus.PendingRouting]),
                new("return", "Devolver a Inventario", WorkflowActionKind.Return,
                    [OrderStatus.PendingInventoryValidation], RequiresReason: true, Style: "secondary")
            ]),

        new(OrderStatus.LogisticsValidated, AppRoles.Logistics, "Liberar a ruteo",
            "El pedido fue validado por Logística; libéralo a la bolsa de ruteo.",
            [
                new("approve", "Liberar a ruteo", WorkflowActionKind.Advance, [OrderStatus.PendingRouting])
            ]),

        new(OrderStatus.PendingRouting, AppRoles.Logistics, "Asignar a una ruta",
            "Asigna el pedido a una carga (automática o manual). Debes indicar la sucursal o almacén de retorno de la unidad.",
            [
                new("route-auto", "Ir a rutas automáticas", WorkflowActionKind.Navigate, [], NavigateTo: "/routes"),
                new("route-manual", "Asignar carga manual", WorkflowActionKind.Navigate, [], Style: "secondary", NavigateTo: "/loads"),
                new("return", "Devolver a validación logística", WorkflowActionKind.Return,
                    [OrderStatus.PendingLogisticsValidation], RequiresReason: true, Style: "secondary")
            ]),

        new(OrderStatus.Routed, AppRoles.Logistics, "Preparar carga",
            "Surte el material del pedido y déjalo listo en andén para subirlo a la unidad.",
            [
                new("approve", "Listo para cargar", WorkflowActionKind.Advance, [OrderStatus.ReadyToLoad]),
                new("unroute", "Sacar de la ruta", WorkflowActionKind.Return, [OrderStatus.PendingRouting],
                    RequiresReason: true, Style: "secondary",
                    Help: "El pedido se retira de la carga y regresa a la bolsa de ruteo.")
            ]),

        new(OrderStatus.ReadyToLoad, AppRoles.Logistics, "Confirmar carga en unidad",
            "Confirma que el material ya está arriba de la unidad asignada.",
            [
                new("approve", "Material cargado · enviar a Supervisión", WorkflowActionKind.Advance, [OrderStatus.Loaded]),
                new("unroute", "Sacar de la ruta", WorkflowActionKind.Return, [OrderStatus.PendingRouting],
                    RequiresReason: true, Style: "secondary")
            ]),

        new(OrderStatus.Loaded, AppRoles.Supervisor, "Validar carga",
            "Verifica físicamente la carga (cantidades, estiba, documentos) y autoriza la salida.",
            [
                new("approve", "Autorizar salida", WorkflowActionKind.Advance, [OrderStatus.SupervisorValidated]),
                new("return", "Rechazar carga", WorkflowActionKind.Return, [OrderStatus.ReadyToLoad],
                    RequiresReason: true, Style: "secondary")
            ]),

        new(OrderStatus.SupervisorValidated, AppRoles.Driver, "Iniciar ruta",
            "Sal a ruta siguiendo el orden de paradas indicado en el mapa.",
            [
                new("approve", "Iniciar ruta", WorkflowActionKind.Advance, [OrderStatus.InTransit])
            ]),

        new(OrderStatus.InTransit, AppRoles.Driver, "Entregar al cliente",
            "Entrega el material, toma la evidencia fotográfica y registra la entrega completa o parcial.",
            [
                new("deliver", "Entrega completa", WorkflowActionKind.Deliver,
                    [OrderStatus.ClientValidated, OrderStatus.Delivered],
                    Help: "Requiere al menos una fotografía de evidencia."),
                new("partial", "Entrega parcial", WorkflowActionKind.Partial, [OrderStatus.PartiallyDelivered],
                    RequiresReason: true, Style: "secondary"),
                new("not-delivered", "No se pudo entregar", WorkflowActionKind.Return, [OrderStatus.Returned],
                    RequiresReason: true, Style: "danger",
                    Help: "El pedido regresa con la unidad y Logística lo reprograma.")
            ]),

        new(OrderStatus.ClientValidated, AppRoles.Driver, "Confirmar entrega",
            "El cliente validó la recepción; confirma la entrega.",
            [
                new("approve", "Confirmar entrega", WorkflowActionKind.Advance, [OrderStatus.Delivered])
            ]),

        new(OrderStatus.Delivered, AppRoles.Supervisor, "Cerrar pedido",
            "Revisa evidencias y documentos de entrega y cierra el pedido.",
            [
                new("approve", "Cerrar pedido", WorkflowActionKind.Advance, [OrderStatus.Finished])
            ]),

        new(OrderStatus.PartiallyDelivered, AppRoles.Logistics, "Reprogramar remanente",
            "Quedó material pendiente de entregar. Reprograma el remanente para una nueva ruta.",
            [
                new("approve", "Enviar remanente a ruteo", WorkflowActionKind.Advance,
                    [OrderStatus.Rescheduled, OrderStatus.PendingRouting])
            ]),

        new(OrderStatus.Rescheduled, AppRoles.Logistics, "Reprogramar pedido",
            "El pedido fue reagendado; envíalo a la bolsa de ruteo.",
            [
                new("approve", "Enviar a ruteo", WorkflowActionKind.Advance, [OrderStatus.PendingRouting]),
                Cancel()
            ]),

        new(OrderStatus.Returned, AppRoles.Logistics, "Atender pedido devuelto",
            "El pedido regresó sin entregarse. Reprograma la entrega o cancélalo con motivo.",
            [
                new("approve", "Reprogramar entrega", WorkflowActionKind.Advance, [OrderStatus.PendingRouting]),
                Cancel()
            ]),

        // Estatus heredados del flujo anterior: se integran al flujo nuevo vía ruteo.
        new(OrderStatus.PendingValidation, AppRoles.Logistics, "Migrar pedido al flujo actual",
            "Pedido en un estatus del flujo anterior. Envíalo a validación logística.",
            [new("approve", "Enviar a validación logística", WorkflowActionKind.Advance, [OrderStatus.PendingLogisticsValidation])]),
        new(OrderStatus.Planned, AppRoles.Logistics, "Migrar pedido al flujo actual",
            "Pedido en un estatus del flujo anterior. Envíalo a la bolsa de ruteo.",
            [new("approve", "Enviar a ruteo", WorkflowActionKind.Advance, [OrderStatus.PendingRouting])]),
        new(OrderStatus.InPreparation, AppRoles.Logistics, "Migrar pedido al flujo actual",
            "Pedido en un estatus del flujo anterior. Envíalo a la bolsa de ruteo.",
            [new("approve", "Enviar a ruteo", WorkflowActionKind.Advance, [OrderStatus.PendingRouting])]),
        new(OrderStatus.Assigned, AppRoles.Logistics, "Migrar pedido al flujo actual",
            "Pedido en un estatus del flujo anterior. Envíalo a la bolsa de ruteo.",
            [new("approve", "Enviar a ruteo", WorkflowActionKind.Advance, [OrderStatus.PendingRouting])])
    ];

    private static readonly Dictionary<OrderStatus, WorkflowStage> ByStatus =
        Stages.ToDictionary(stage => stage.Status);

    public static IReadOnlyCollection<WorkflowStage> All => Stages;

    public static WorkflowStage? GetStage(OrderStatus status) =>
        ByStatus.GetValueOrDefault(status);

    public static IReadOnlyList<OrderStatus> StatusesOwnedBy(string department) =>
        Stages.Where(stage => string.Equals(stage.Department, department, StringComparison.OrdinalIgnoreCase))
            .Select(stage => stage.Status)
            .ToList();

    public static string DepartmentLabel(string? department) =>
        department is not null && DepartmentLabels.TryGetValue(department, out var label) ? label : department ?? "—";

    public static bool IsSupervisory(string? role) =>
        role is not null && SupervisoryRoles.Contains(role, StringComparer.OrdinalIgnoreCase);

    public static bool CanAct(string? role, WorkflowStage stage) =>
        IsSupervisory(role) || string.Equals(role, stage.Department, StringComparison.OrdinalIgnoreCase);

    public static readonly IReadOnlyDictionary<OrderStatus, string> StatusLabels = new Dictionary<OrderStatus, string>
    {
        [OrderStatus.Created] = "Creado",
        [OrderStatus.PendingValidation] = "Pendiente de validación",
        [OrderStatus.Planned] = "Planeado",
        [OrderStatus.InPreparation] = "En preparación",
        [OrderStatus.Assigned] = "Asignado",
        [OrderStatus.ReadyToLoad] = "Listo para cargar",
        [OrderStatus.Loaded] = "Cargado",
        [OrderStatus.InTransit] = "En ruta",
        [OrderStatus.Delivered] = "Entregado",
        [OrderStatus.Rescheduled] = "Reagendado",
        [OrderStatus.Cancelled] = "Cancelado",
        [OrderStatus.Returned] = "Devuelto",
        [OrderStatus.Special] = "Especial",
        [OrderStatus.Validated] = "Validado",
        [OrderStatus.PendingInventoryValidation] = "Pendiente de validación por inventario",
        [OrderStatus.InventoryValidated] = "Validado por inventario",
        [OrderStatus.PendingLogisticsValidation] = "Pendiente de validación por logística",
        [OrderStatus.LogisticsValidated] = "Validado por logística",
        [OrderStatus.PendingRouting] = "Pendiente de ruteo",
        [OrderStatus.Routed] = "Ruteado",
        [OrderStatus.SupervisorValidated] = "Validado por supervisión",
        [OrderStatus.PartiallyDelivered] = "Entrega parcial",
        [OrderStatus.ClientValidated] = "Validado por el cliente",
        [OrderStatus.Finished] = "Finalizado"
    };

    public static string StatusLabel(OrderStatus status) =>
        StatusLabels.TryGetValue(status, out var label) ? label : status.ToString();
}
