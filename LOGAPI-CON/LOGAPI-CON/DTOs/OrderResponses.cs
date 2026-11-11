using LOGAPI_CON.Models;

namespace LOGAPI_CON.DTOs;

public sealed record PagedOrdersResponse(
    IReadOnlyList<DeliveryOrder> Items,
    int Page,
    int PageSize,
    int TotalItems,
    int TotalPages);
