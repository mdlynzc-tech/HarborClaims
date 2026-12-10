using System.Security.Claims;
using ClaimsManagement.Application;
using ClaimsManagement.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClaimsManagement.Api.Controllers;

[ApiController, Route("api/manager"), Authorize(Roles = "Manager")]
public class ManagerController(IReportingService reporting, IClaimsService claims) : ControllerBase
{
    [HttpGet("overview")]
    public Task<OverviewDto> Overview(CancellationToken ct) => reporting.Overview(ct);
    [HttpGet("workload")]
    public Task<IReadOnlyList<WorkloadDto>> Workload(CancellationToken ct) => reporting.Workload(ct);
    [HttpGet("liability")]
    public Task<IReadOnlyList<LiabilityDto>> Liability(CancellationToken ct) => reporting.Liability(ct);
    [HttpGet("performance")]
    public Task<PerformanceDto> Performance(CancellationToken ct) => reporting.Performance(ct);
    [HttpGet("claims")]
    public Task<Page<ClaimSummary>> Claims(int page = 1, int pageSize = 20, ClaimStatus? status = null, string? search = null, CancellationToken ct = default) =>
        claims.List(new Actor(Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!), UserRole.Manager), "all", page, pageSize, status, search, ct);
}
[ApiController, Route("api/audit"), Authorize(Roles = "Manager")]
public class AuditController(IReportingService reporting) : ControllerBase
{
    [HttpGet]
    public Task<Page<AuditDto>> Get(int page = 1, int pageSize = 20, CancellationToken ct = default) => reporting.Audit(page, pageSize, ct);
}
