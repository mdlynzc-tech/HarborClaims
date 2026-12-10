using ClaimsManagement.Application;
using ClaimsManagement.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ClaimsManagement.Infrastructure;

public class ClaimsService(ClaimsDbContext db, IEventPublisher publisher, ILogger<ClaimsService> logger) : IClaimsService
{
    private static void RequireRole(Actor a, UserRole role)
    {
        if (a.Role != role) throw new AppException(403, "This operation is not available for your role.");
    }
    private static void Require(bool condition, string message, int status = 409)
    {
        if (!condition) throw new AppException(status, message);
    }
    private void Audit(Actor a, InsuranceClaim claim, string action, string details) => db.AuditLogs.Add(new AuditLog
    { ActorId = a.Id, Action = action, EntityType = "Claim", EntityId = claim.Id.ToString(), Details = details });
    private void Change(Actor a, InsuranceClaim claim, ClaimStatus next, string reason)
    {
        db.StatusHistory.Add(new ClaimStatusHistory { ClaimId = claim.Id, ChangedBy = a.Id, PreviousStatus = claim.Status, NewStatus = next, Reason = reason });
        claim.Status = next;
        claim.UpdatedAt = DateTime.UtcNow;
        claim.Version++;
    }
    private void Publish(Guid id, string type)
    {
        try
        {
            if (!publisher.TryPublish(new ClaimEvent(Guid.NewGuid(), id, type)))
                logger.LogWarning("Secondary event {EventType} was not queued for claim {ClaimId}", type, id);
        }
        catch (Exception ex) { logger.LogWarning(ex, "Secondary notification publication failed after commit"); }
    }
    private async Task<InsuranceClaim> OfficerClaim(Actor a, Guid id, CancellationToken ct)
    {
        RequireRole(a, UserRole.ClaimsOfficer);
        return await db.Claims.SingleOrDefaultAsync(x => x.Id == id && x.AssignedOfficerId == a.Id, ct)
            ?? throw new AppException(404, "Claim not found or not assigned to you.");
    }
    public async Task<ClaimDetail> Submit(Actor a, SubmitClaimRequest r, CancellationToken ct)
    {
        RequireRole(a, UserRole.Claimant);
        Require(ClaimRules.ValidMoney(r.EstimatedClaimAmount, false), "Estimated amount must be between 0.01 and 100,000,000 with at most two decimal places.", 400);
        Require(r.IncidentDate >= new DateOnly(1900, 1, 1) && r.IncidentDate <= DateOnly.FromDateTime(DateTime.UtcNow), "Incident date must be between 1900-01-01 and today (UTC).", 400);
        Require(ClaimRules.SupportedCurrencies.Contains(r.CurrencyCode) && ClaimRules.SupportedMarkets.Contains(r.MarketCode), "Unsupported market or currency.", 400);
        Require(!string.IsNullOrWhiteSpace(r.IncidentDescription) && r.IncidentDescription.Trim().Length >= 10, "A meaningful incident description is required.", 400);
        var claim = new InsuranceClaim
        {
            ClaimantId = a.Id, MarketCode = r.MarketCode, ClaimType = r.ClaimType,
            PolicyReference = r.PolicyReference.Trim(), IncidentDate = r.IncidentDate,
            IncidentDescription = r.IncidentDescription.Trim(), IncidentLocation = r.IncidentLocation.Trim(),
            EstimatedClaimAmount = r.EstimatedClaimAmount, CurrencyCode = r.CurrencyCode
        };
        claim.ClaimReference = $"HC-{DateTime.UtcNow:yyyy}-{claim.Id:N}";
        await using (var tx = await db.Database.BeginTransactionAsync(ct))
        {
            db.Claims.Add(claim);
            db.StatusHistory.Add(new ClaimStatusHistory { ClaimId = claim.Id, ChangedBy = a.Id, NewStatus = ClaimStatus.Submitted, Reason = "Claim submitted" });
            Audit(a, claim, "ClaimSubmitted", "Claim submitted for review");
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        db.ChangeTracker.Clear();
        Publish(claim.Id, "ClaimSubmitted");
        return await Detail(a, claim.Id, ct);
    }
    public async Task<Page<ClaimSummary>> List(Actor a, string scope, int page, int pageSize, ClaimStatus? status, string? search, CancellationToken ct)
    {
        Require(page >= 1 && pageSize is >= 1 and <= 100, "Page must be >=1; page size must be 1-100.", 400);
        var q = db.Claims.AsNoTracking().AsQueryable();
        switch (scope)
        {
            case "my": RequireRole(a, UserRole.Claimant); q = q.Where(x => x.ClaimantId == a.Id); break;
            case "assigned": RequireRole(a, UserRole.ClaimsOfficer); q = q.Where(x => x.AssignedOfficerId == a.Id); break;
            case "unassigned": RequireRole(a, UserRole.ClaimsOfficer); q = q.Where(x => x.AssignedOfficerId == null && x.Status == ClaimStatus.Submitted); break;
            case "all": RequireRole(a, UserRole.Manager); break;
            default: throw new AppException(400, "Invalid list scope.");
        }
        if (status.HasValue) q = q.Where(x => x.Status == status.Value);
        if (!string.IsNullOrWhiteSpace(search))
        {
            Require(search.Length <= 100, "Search is too long.", 400);
            var term = search.Trim();
            q = q.Where(x => x.ClaimReference.Contains(term));
        }
        int total = await q.CountAsync(ct);
        var items = await q.OrderByDescending(x => x.CreatedAt).ThenBy(x => x.Id).Skip((page - 1) * pageSize).Take(pageSize)
            .Select(x => new ClaimSummary(x.Id, x.ClaimReference, x.ClaimType, x.MarketCode, x.CurrencyCode, x.EstimatedClaimAmount, x.Status, x.CreatedAt, x.AssignedOfficer == null ? null : x.AssignedOfficer.Name)).ToListAsync(ct);
        return new(items, total, page, pageSize);
    }
    public async Task<ClaimDetail> Detail(Actor a, Guid id, CancellationToken ct)
    {
        var q = db.Claims.AsNoTracking().Where(x => x.Id == id);
        q = a.Role switch
        {
            UserRole.Claimant => q.Where(x => x.ClaimantId == a.Id),
            UserRole.ClaimsOfficer => q.Where(x => x.AssignedOfficerId == a.Id),
            UserRole.Manager => q,
            _ => throw new AppException(403, "Unsupported role.")
        };
        var c = await q.Include(x => x.Claimant).Include(x => x.AssignedOfficer).SingleOrDefaultAsync(ct)
            ?? throw new AppException(404, "Claim not found or not accessible.");
        var users = await db.Users.AsNoTracking().ToDictionaryAsync(x => x.Id, x => x.Name, ct);
        string Name(Guid uid) => users.GetValueOrDefault(uid, "Unknown");
        var histories = await db.StatusHistory.AsNoTracking().Where(x => x.ClaimId == id).OrderBy(x => x.ChangedAt).ToListAsync(ct);
        var info = await db.InformationRequests.AsNoTracking().Where(x => x.ClaimId == id).OrderBy(x => x.RequestedAt).ToListAsync(ct);
        var assessments = await db.Assessments.AsNoTracking().Where(x => x.ClaimId == id).OrderByDescending(x => x.AssessedAt).ToListAsync(ct);
        var decision = await db.Decisions.AsNoTracking().SingleOrDefaultAsync(x => x.ClaimId == id, ct);
        var settlement = await db.Settlements.AsNoTracking().SingleOrDefaultAsync(x => x.ClaimId == id, ct);
        var events = await db.ProcessedEvents.AsNoTracking().Where(x => x.ClaimId == id).OrderBy(x => x.ProcessedAt).ToListAsync(ct);
        return new(c.Id, c.ClaimReference, c.ClaimantId, c.Claimant.Name, c.ClaimType, c.MarketCode, c.PolicyReference,
            c.IncidentDate, c.IncidentLocation, c.IncidentDescription, c.EstimatedClaimAmount, c.CurrencyCode, c.Status,
            c.AssignedOfficerId, c.AssignedOfficer?.Name, c.CreatedAt, c.UpdatedAt,
            histories.Select(x => new HistoryDto(x.Id, x.PreviousStatus, x.NewStatus, x.Reason, x.ChangedAt, Name(x.ChangedBy))).ToList(),
            info.Select(x => new InfoDto(x.Id, x.RequestDescription, x.Response, x.RequestedAt, x.RespondedAt)).ToList(),
            assessments.Select(x => new AssessmentDto(x.Id, x.EstimatedLiability, x.RecommendedSettlement, x.AssessmentNotes, x.AssessedAt, Name(x.AssessedBy))).ToList(),
            decision == null ? null : new DecisionDto(decision.Decision, decision.DecisionReason, decision.ApprovedAmount, decision.DecidedAt, Name(decision.DecidedBy)),
            settlement == null ? null : new SettlementDto(settlement.Amount, settlement.SettlementReference, settlement.SettledAt),
            events.Select(x => new EventDto(x.EventType, x.Message, x.ProcessedAt)).ToList());
    }
    public async Task<ClaimDetail> Assign(Actor a, Guid id, CancellationToken ct)
    {
        RequireRole(a, UserRole.ClaimsOfficer);
        await using (var tx = await db.Database.BeginTransactionAsync(ct))
        {
            var now = DateTime.UtcNow;
            int changed = await db.Claims.Where(x => x.Id == id && x.AssignedOfficerId == null && x.Status == ClaimStatus.Submitted)
                .ExecuteUpdateAsync(set => set.SetProperty(x => x.AssignedOfficerId, a.Id)
                    .SetProperty(x => x.Status, ClaimStatus.UnderReview).SetProperty(x => x.UpdatedAt, now).SetProperty(x => x.Version, x => x.Version + 1), ct);
            if (changed == 0)
            {
                if (!await db.Claims.AnyAsync(x => x.Id == id, ct)) throw new AppException(404, "Claim not found.");
                throw new AppException(409, "This claim has already been assigned or is no longer available.");
            }
            db.Assignments.Add(new ClaimAssignment { ClaimId = id, OfficerId = a.Id, AssignedBy = a.Id });
            db.StatusHistory.Add(new ClaimStatusHistory { ClaimId = id, ChangedBy = a.Id, PreviousStatus = ClaimStatus.Submitted, NewStatus = ClaimStatus.UnderReview, Reason = "Officer picked up claim" });
            db.AuditLogs.Add(new AuditLog { ActorId = a.Id, Action = "ClaimAssigned", EntityType = "Claim", EntityId = id.ToString(), Details = "Officer self-assigned claim" });
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        db.ChangeTracker.Clear();
        Publish(id, "ClaimAssigned");
        return await Detail(a, id, ct);
    }
    private async Task<ClaimDetail> Mutate(Actor a, Guid id, string eventType, Func<InsuranceClaim, Task> change, CancellationToken ct)
    {
        await using (var tx = await db.Database.BeginTransactionAsync(ct))
        {
            var c = await OfficerClaim(a, id, ct);
            await change(c);
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        db.ChangeTracker.Clear();
        Publish(id, eventType);
        return await Detail(a, id, ct);
    }
    public Task<ClaimDetail> RequestInformation(Actor a, Guid id, InformationRequestDto r, CancellationToken ct) =>
        Mutate(a, id, "InformationRequested", async c =>
        {
            Require(ClaimRules.CanRequestInformation(c.Status), "Information can only be requested during review or assessment.");
            Require(!await db.InformationRequests.AnyAsync(x => x.ClaimId == id && x.RespondedAt == null, ct), "An information request is already outstanding.");
            Require(!string.IsNullOrWhiteSpace(r.RequestDescription) && r.RequestDescription.Trim().Length >= 5, "A meaningful request is required.", 400);
            db.InformationRequests.Add(new InformationRequest { ClaimId = id, RequestedBy = a.Id, RequestDescription = r.RequestDescription.Trim(), ReturnStatus = c.Status });
            Change(a, c, ClaimStatus.InformationRequested, "Additional information requested");
            Audit(a, c, "InformationRequested", "Additional information requested from claimant");
        }, ct);
    public async Task<ClaimDetail> Respond(Actor a, Guid id, InformationResponseDto r, CancellationToken ct)
    {
        RequireRole(a, UserRole.Claimant);
        await using (var tx = await db.Database.BeginTransactionAsync(ct))
        {
            var c = await db.Claims.SingleOrDefaultAsync(x => x.Id == id && x.ClaimantId == a.Id, ct)
                ?? throw new AppException(404, "Claim not found or not accessible.");
            Require(c.Status == ClaimStatus.InformationRequested, "This claim is not awaiting information.");
            var info = await db.InformationRequests.SingleOrDefaultAsync(x => x.Id == r.RequestId && x.ClaimId == id && x.RespondedAt == null, ct)
                ?? throw new AppException(409, "Information request not found or already answered.");
            Require(!string.IsNullOrWhiteSpace(r.Response) && r.Response.Trim().Length >= 5, "A meaningful response is required.", 400);
            info.Response = r.Response.Trim(); info.RespondedAt = DateTime.UtcNow;
            Change(a, c, info.ReturnStatus, "Claimant responded to information request");
            Audit(a, c, "InformationReceived", "Claimant answered an information request");
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        db.ChangeTracker.Clear();
        Publish(id, "InformationReceived");
        return await Detail(a, id, ct);
    }
    public Task<ClaimDetail> Assess(Actor a, Guid id, AssessmentRequest r, CancellationToken ct) =>
        Mutate(a, id, "ClaimAssessed", c =>
        {
            Require(ClaimRules.CanAssess(c.Status), "Assessment is only permitted during review or assessment.");
            Require(ClaimRules.ValidMoney(r.EstimatedLiability) && ClaimRules.ValidMoney(r.RecommendedSettlement), "Assessment amounts must be non-negative, within the limit and have at most two decimal places.", 400);
            Require(r.RecommendedSettlement <= r.EstimatedLiability, "Recommended settlement cannot exceed estimated liability.", 400);
            Require(!string.IsNullOrWhiteSpace(r.AssessmentNotes) && r.AssessmentNotes.Trim().Length >= 10, "Meaningful assessment notes are required.", 400);
            db.Assessments.Add(new ClaimAssessment { ClaimId = id, AssessedBy = a.Id, EstimatedLiability = r.EstimatedLiability, RecommendedSettlement = r.RecommendedSettlement, AssessmentNotes = r.AssessmentNotes.Trim() });
            Change(a, c, ClaimStatus.UnderAssessment, "Assessment recorded");
            Audit(a, c, "ClaimAssessed", "Assessment recorded; previous versions retained");
            return Task.CompletedTask;
        }, ct);
    public Task<ClaimDetail> Decide(Actor a, Guid id, DecisionRequest r, CancellationToken ct) =>
        Mutate(a, id, "ClaimDecisionRecorded", async c =>
        {
            Require(c.Status == ClaimStatus.UnderAssessment, "A claim must be under assessment before a decision.");
            Require(Enum.IsDefined(r.Decision), "Invalid decision.", 400);
            Require(!string.IsNullOrWhiteSpace(r.DecisionReason) && r.DecisionReason.Trim().Length >= 5, "A meaningful decision reason is required.", 400);
            var assessment = await db.Assessments.Where(x => x.ClaimId == id).OrderByDescending(x => x.AssessedAt).FirstOrDefaultAsync(ct)
                ?? throw new AppException(409, "An assessment is required before a decision.");
            Require(!await db.Decisions.AnyAsync(x => x.ClaimId == id, ct), "A final decision already exists.");
            if (r.Decision == DecisionType.Approved) Require(assessment.RecommendedSettlement > 0 && assessment.RecommendedSettlement <= assessment.EstimatedLiability, "Approval requires a positive valid settlement recommendation.");
            db.Decisions.Add(new ClaimDecision { ClaimId = id, AssessmentId = assessment.Id, Decision = r.Decision, DecisionReason = r.DecisionReason.Trim(), DecidedBy = a.Id, ApprovedAmount = r.Decision == DecisionType.Approved ? assessment.RecommendedSettlement : 0m });
            Change(a, c, r.Decision == DecisionType.Approved ? ClaimStatus.Approved : ClaimStatus.Rejected, r.DecisionReason.Trim());
            Audit(a, c, r.Decision == DecisionType.Approved ? "ClaimApproved" : "ClaimRejected", "Final decision recorded");
        }, ct);
    public Task<ClaimDetail> Settle(Actor a, Guid id, SettlementRequest r, CancellationToken ct) =>
        Mutate(a, id, "ClaimSettled", async c =>
        {
            Require(c.Status == ClaimStatus.Approved, "Only an approved, unpaid claim can be settled.");
            var decision = await db.Decisions.SingleOrDefaultAsync(x => x.ClaimId == id && x.Decision == DecisionType.Approved, ct)
                ?? throw new AppException(409, "An approval decision is required.");
            Require(!string.IsNullOrWhiteSpace(r.SettlementReference) && r.SettlementReference.Trim().Length >= 3, "A settlement reference is required.", 400);
            db.Settlements.Add(new ClaimSettlement { ClaimId = id, SettledBy = a.Id, Amount = decision.ApprovedAmount, SettlementReference = r.SettlementReference.Trim() });
            Change(a, c, ClaimStatus.Settled, "Simulated settlement recorded");
            Audit(a, c, "ClaimSettled", "Simulated settlement recorded; no real payment made");
        }, ct);
}
