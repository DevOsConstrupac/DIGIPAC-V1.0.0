using Digipac.Models;

namespace Digipac.DTOs;

public sealed record PagedOrdersResponse(
    IReadOnlyList<DeliveryOrder> Items,
    int Page,
    int PageSize,
    int TotalItems,
    int TotalPages);
