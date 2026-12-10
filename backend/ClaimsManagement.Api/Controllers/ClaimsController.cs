using System.Security.Claims;
using ClaimsManagement.Application;
using ClaimsManagement.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClaimsManagement.Api.Controllers;

[ApiController, Route("api/claims"), Authorize]
public class ClaimsController(IClaimsService claims) : ControllerBase
{
    private Actor Actor => new(Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!), Enum.Parse<UserRole>(User.FindFirstValue(ClaimTypes.Role)!));
    [HttpPost, Authorize(Roles = "Claimant")]
    public async Task<ActionResult<ClaimDetail>> Submit(SubmitClaimRequest request, CancellationToken ct)
    {
        var claim = await claims.Submit(Actor, request, ct);
        return CreatedAtAction(nameof(Detail), new { id = claim.Id }, claim);
    }
    [HttpGet("my"), Authorize(Roles = "Claimant")]
    public Task<Page<ClaimSummary>> My(int page = 1, int pageSize = 20, ClaimStatus? status = null, string? search = null, CancellationToken ct = default) => claims.List(Actor, "my", page, pageSize, status, search, ct);
    [HttpGet("unassigned"), Authorize(Roles = "ClaimsOfficer")]
    public Task<Page<ClaimSummary>> Unassigned(int page = 1, int pageSize = 20, CancellationToken ct = default) => claims.List(Actor, "unassigned", page, pageSize, null, null, ct);
    [HttpGet("assigned"), Authorize(Roles = "ClaimsOfficer")]
    public Task<Page<ClaimSummary>> Assigned(int page = 1, int pageSize = 20, ClaimStatus? status = null, string? search = null, CancellationToken ct = default) => claims.List(Actor, "assigned", page, pageSize, status, search, ct);
    [HttpGet("{id:guid}")]
    public Task<ClaimDetail> Detail(Guid id, CancellationToken ct) => claims.Detail(Actor, id, ct);
    [HttpPost("{id:guid}/assign"), Authorize(Roles = "ClaimsOfficer")]
    public Task<ClaimDetail> Assign(Guid id, CancellationToken ct) => claims.Assign(Actor, id, ct);
    [HttpPost("{id:guid}/information-requests"), Authorize(Roles = "ClaimsOfficer")]
    public Task<ClaimDetail> RequestInformation(Guid id, InformationRequestDto request, CancellationToken ct) => claims.RequestInformation(Actor, id, request, ct);
    [HttpPost("{id:guid}/information-responses"), Authorize(Roles = "Claimant")]
    public Task<ClaimDetail> Respond(Guid id, InformationResponseDto request, CancellationToken ct) => claims.Respond(Actor, id, request, ct);
    [HttpPost("{id:guid}/assess"), Authorize(Roles = "ClaimsOfficer")]
    public Task<ClaimDetail> Assess(Guid id, AssessmentRequest request, CancellationToken ct) => claims.Assess(Actor, id, request, ct);
    [HttpPost("{id:guid}/decisions"), Authorize(Roles = "ClaimsOfficer")]
    public Task<ClaimDetail> Decide(Guid id, DecisionRequest request, CancellationToken ct) => claims.Decide(Actor, id, request, ct);
    [HttpPost("{id:guid}/settle"), Authorize(Roles = "ClaimsOfficer")]
    public Task<ClaimDetail> Settle(Guid id, SettlementRequest request, CancellationToken ct) => claims.Settle(Actor, id, request, ct);
}
