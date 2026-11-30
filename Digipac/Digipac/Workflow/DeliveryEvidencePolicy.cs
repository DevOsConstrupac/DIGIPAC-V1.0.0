using Digipac.Data;
using Digipac.Errors;
using Digipac.Models;
using Microsoft.EntityFrameworkCore;

namespace Digipac.Workflow;

/// <summary>Estado de la evidencia de la entrega en curso, para la pantalla del pedido y el candado de cierre.</summary>
public sealed record EvidencePolicyStatus(
    bool Required,
    string DeliveryMethod,
    string DeliveryMethodLabel,
    bool HasDeliveryPhoto,
    int PhotosSinceStage,
    int? WaiverIncidentId,
    string? WaiverFolio,
    bool Satisfied);

/// <summary>
/// Evidencia fotográfica obligatoria (Logística avanzada · Etapa 3): no se registra una entrega completa ni parcial
/// a domicilio u obra sin al menos una foto de tipo «Entrega» tomada durante la etapa en curso, salvo autorización del
/// supervisor (que levanta una incidencia). La recogida en sucursal (Pickup) queda exenta.
/// </summary>
public static class DeliveryEvidencePolicy
{
    public static DateTime StageStart(DeliveryOrder order) => order.StageEnteredAtUtc ?? order.CreatedAt;

    public static bool RequiresPhoto(DeliveryOrder order) => order.DeliveryMethod != DeliveryMethods.Pickup;

    public static async Task<EvidencePolicyStatus> EvaluateAsync(AppDbContext db, DeliveryOrder order, CancellationToken cancellationToken)
    {
        var since = StageStart(order);
        var photos = await db.DeliveryEvidences.AsNoTracking()
            .Where(item => item.OrderId == order.Id && item.UploadedAtUtc >= since)
            .Select(item => item.EvidenceType).ToListAsync(cancellationToken);
        var waiver = await db.LogisticsIncidents.AsNoTracking()
            .Where(item => item.OrderId == order.Id && item.Type == LogisticsIncidentTypes.EvidenceWaived && item.RaisedAtUtc >= since)
            .OrderByDescending(item => item.Id)
            .Select(item => new { item.Id, item.FolioPrefix }).FirstOrDefaultAsync(cancellationToken);

        var required = RequiresPhoto(order);
        var hasDeliveryPhoto = photos.Contains(EvidenceTypes.Delivery);
        var folio = waiver is null ? null : Digipac.Services.Folios.Build(waiver.FolioPrefix, Digipac.Services.FolioTypes.Incident, waiver.Id);
        return new EvidencePolicyStatus(required, order.DeliveryMethod, DeliveryMethods.Label(order.DeliveryMethod), hasDeliveryPhoto,
            photos.Count, waiver?.Id, folio, !required || hasDeliveryPhoto || waiver is not null);
    }

    /// <summary>Lanza <c>workflow.evidence_required</c> si la entrega no tiene foto de entrega ni autorización.</summary>
    public static async Task EnsureMayCloseAsync(AppDbContext db, DeliveryOrder order, bool shortMessage, CancellationToken cancellationToken)
    {
        var status = await EvaluateAsync(db, order, cancellationToken);
        if (status.Satisfied) return;

        throw new BusinessRuleException(
            shortMessage
                ? "no tiene foto de entrega."
                : status.PhotosSinceStage > 0
                    ? "Las fotos subidas no son de tipo «Entrega». Sube al menos una foto de la entrega o pide al supervisor que autorice cerrarla sin foto."
                    : "Antes de registrar la entrega sube al menos una fotografía de evidencia (tipo «Entrega») o pide al supervisor que autorice cerrarla sin foto.",
            "workflow.evidence_required");
    }
}
