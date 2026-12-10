using ClaimsManagement.Application;
using ClaimsManagement.Domain;
using Microsoft.EntityFrameworkCore;

namespace ClaimsManagement.Infrastructure;

public class ReportingService(ClaimsDbContext db) : IReportingService
{
    public async Task<OverviewDto> Overview(CancellationToken ct)
    {
        var claims = await db.Claims.AsNoTracking().Select(x => new { x.Status, x.AssignedOfficerId }).ToListAsync(ct);
        return new(claims.Count, Enum.GetValues<ClaimStatus>().ToDictionary(s => s.ToString(), s => claims.Count(x => x.Status == s)), claims.Count(x => x.AssignedOfficerId == null));
    }
    public async Task<IReadOnlyList<WorkloadDto>> Workload(CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var officers = await db.Users.AsNoTracking().Where(x => x.Role == UserRole.ClaimsOfficer).OrderBy(x => x.Name).ToListAsync(ct);
        var claims = await db.Claims.AsNoTracking().ToListAsync(ct);
        return officers.Select(o =>
        {
            var own = claims.Where(c => c.AssignedOfficerId == o.Id).ToList();
            return new WorkloadDto(o.Id, o.Name, own.Count, own.Count(c => ClaimRules.Unresolved(c.Status)),
                own.Count(c => c.Status is ClaimStatus.Approved or ClaimStatus.Rejected or ClaimStatus.Settled),
                own.Count(c => c.Status is ClaimStatus.UnderReview or ClaimStatus.UnderAssessment or ClaimStatus.Approved),
                own.Count(c => c.Status == ClaimStatus.InformationRequested), own.Count(c => c.Status == ClaimStatus.Approved));
        }).ToList();
    }
    public async Task<IReadOnlyList<LiabilityDto>> Liability(CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var claims = await db.Claims.AsNoTracking().ToListAsync(ct);
        var assessments = (await db.Assessments.AsNoTracking().OrderByDescending(x => x.AssessedAt).ToListAsync(ct))
            .GroupBy(x => x.ClaimId).ToDictionary(g => g.Key, g => g.First());
        var approvals = await db.Decisions.AsNoTracking().Where(x => x.Decision == DecisionType.Approved).ToDictionaryAsync(x => x.ClaimId, ct);
        return ClaimRules.SupportedCurrencies.Select(currency =>
        {
            var inCurrency = claims.Where(c => c.CurrencyCode == currency).ToList();
            decimal exposure = inCurrency.Where(c => ClaimRules.Unresolved(c.Status))
                .Sum(c => assessments.TryGetValue(c.Id, out var assessment) ? assessment.EstimatedLiability : c.EstimatedClaimAmount);
            decimal unpaid = inCurrency.Where(c => c.Status == ClaimStatus.Approved).Sum(c => approvals[c.Id].ApprovedAmount);
            return new LiabilityDto(currency, exposure, unpaid);
        }).ToList();
    }
    public async Task<PerformanceDto> Performance(CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var claims = await db.Claims.AsNoTracking().ToDictionaryAsync(x => x.Id, ct);
        var decisions = await db.Decisions.AsNoTracking().ToListAsync(ct);
        var officers = await db.Users.AsNoTracking().Where(x => x.Role == UserRole.ClaimsOfficer).OrderBy(x => x.Name).ToListAsync(ct);
        double Hours(ClaimDecision d) => (d.DecidedAt - claims[d.ClaimId].CreatedAt).TotalHours;
        return new(decisions.Count, decisions.Count == 0 ? null : decisions.Average(Hours),
            officers.Select(o =>
            {
                var own = decisions.Where(d => d.DecidedBy == o.Id).ToList();
                return new OfficerPerformanceDto(o.Name, own.Count, own.Count == 0 ? null : own.Average(Hours));
            }).ToList(),
            Enum.GetValues<ClaimStatus>().Where(ClaimRules.Unresolved).ToDictionary(s => s.ToString(), s => claims.Values.Count(c => c.Status == s)),
            "Elapsed UTC hours from submission to final approval/rejection, including claimant waiting time; attributed to deciding officer. Synthetic demo timings are not real operational performance.");
    }
    public async Task<Page<AuditDto>> Audit(int page, int pageSize, CancellationToken ct)
    {
        if (page < 1 || pageSize is < 1 or > 100) throw new AppException(400, "Page must be >=1; page size must be 1-100.");
        var q = db.AuditLogs.AsNoTracking();
        int total = await q.CountAsync(ct);
        var rows = await (from log in q
                          join user in db.Users on log.ActorId equals (Guid?)user.Id into actor
                          from user in actor.DefaultIfEmpty()
                          orderby log.Timestamp descending, log.Id
                          select new AuditDto(log.Id, user == null ? null : user.Name, log.Action, log.EntityType, log.EntityId, log.Details, log.Timestamp))
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return new(rows, total, page, pageSize);
    }
}
