using Digipac.DTOs;
using Digipac.Security;
using Digipac.Workflow;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Digipac.Controllers;

[ApiController]
[Route("api/workflow")]
[Authorize]
public sealed class WorkflowController(WorkflowService workflow) : ControllerBase
{
    [HttpGet("inbox")]
    public async Task<ActionResult<WorkflowInboxResponse>> GetInbox(
        [FromQuery] string? department,
        [FromQuery] string? search,
        [FromQuery] bool mine = false,
        [FromQuery] int page = 1,
        CancellationToken cancellationToken = default)
        => Ok(await workflow.GetInboxAsync(department, search, mine, page, cancellationToken));

    [HttpGet("stages")]
    public ActionResult<IEnumerable<object>> GetStages()
        => Ok(WorkflowDefinitions.All.Select(stage => new
        {
            stage.Status,
            StatusLabel = WorkflowDefinitions.StatusLabel(stage.Status),
            stage.Department,
            DepartmentLabel = WorkflowDefinitions.DepartmentLabel(stage.Department),
            stage.TaskTitle
        }));

    [HttpGet("orders/{id:int}")]
    public async Task<ActionResult<OrderWorkDetail>> GetDetail(int id, CancellationToken cancellationToken)
        => Ok(await workflow.GetDetailAsync(id, cancellationToken));

    [HttpPost("orders/{id:int}/claim")]
    public async Task<ActionResult<OrderWorkDetail>> Claim(int id, CancellationToken cancellationToken)
    {
        await workflow.ClaimAsync(id, release: false, cancellationToken);
        return Ok(await workflow.GetDetailAsync(id, cancellationToken));
    }

    [HttpPost("orders/{id:int}/release")]
    public async Task<ActionResult<OrderWorkDetail>> Release(int id, CancellationToken cancellationToken)
    {
        await workflow.ClaimAsync(id, release: true, cancellationToken);
        return Ok(await workflow.GetDetailAsync(id, cancellationToken));
    }

    [HttpPost("orders/bulk/options")]
    [Authorize(Policy = AppPolicies.WorkflowBulkActions)]
    public async Task<ActionResult<BulkTransitionOptionsResponse>> GetBulkOptions(
        [FromBody] BulkSelectionRequest request,
        CancellationToken cancellationToken)
        => Ok(await workflow.GetBulkOptionsAsync(request.OrderIds, cancellationToken));

    [HttpPost("orders/bulk/transition")]
    [Authorize(Policy = AppPolicies.WorkflowBulkActions)]
    public async Task<ActionResult<BulkTransitionResponse>> BulkTransition(
        [FromBody] BulkTransitionRequest request,
        CancellationToken cancellationToken)
        => Ok(await workflow.BulkTransitionAsync(request, cancellationToken));

    [HttpPost("orders/{id:int}/actions/{actionCode}")]
    public async Task<ActionResult<OrderWorkDetail>> Execute(
        int id,
        [FromRoute] string actionCode,
        [FromBody] WorkflowActionRequest request,
        CancellationToken cancellationToken)
        => Ok(await workflow.ExecuteAsync(id, actionCode, request, cancellationToken));
}
