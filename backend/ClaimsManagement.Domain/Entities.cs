namespace ClaimsManagement.Domain;

public enum UserRole { Claimant, ClaimsOfficer, Manager }
public enum ClaimType { Motor, Property }
public enum ClaimStatus { Submitted, UnderReview, InformationRequested, UnderAssessment, Approved, Rejected, Settled }
public enum DecisionType { Approved, Rejected }

public class User
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public UserRole Role { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class InsuranceClaim
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string ClaimReference { get; set; } = "";
    public Guid ClaimantId { get; set; }
    public User Claimant { get; set; } = null!;
    public string MarketCode { get; set; } = "";
    public ClaimType ClaimType { get; set; }
    public string PolicyReference { get; set; } = "";
    public DateOnly IncidentDate { get; set; }
    public string IncidentDescription { get; set; } = "";
    public string IncidentLocation { get; set; } = "";
    public decimal EstimatedClaimAmount { get; set; }
    public string CurrencyCode { get; set; } = "";
    public ClaimStatus Status { get; set; } = ClaimStatus.Submitted;
    public Guid? AssignedOfficerId { get; set; }
    public User? AssignedOfficer { get; set; }
    public int Version { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

public class ClaimAssignment
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ClaimId { get; set; }
    public Guid OfficerId { get; set; }
    public Guid AssignedBy { get; set; }
    public DateTime AssignedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ReleasedAt { get; set; }
}
public class ClaimStatusHistory
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ClaimId { get; set; }
    public ClaimStatus? PreviousStatus { get; set; }
    public ClaimStatus NewStatus { get; set; }
    public Guid ChangedBy { get; set; }
    public string Reason { get; set; } = "";
    public DateTime ChangedAt { get; set; } = DateTime.UtcNow;
}
public class InformationRequest
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ClaimId { get; set; }
    public Guid RequestedBy { get; set; }
    public string RequestDescription { get; set; } = "";
    public string? Response { get; set; }
    public ClaimStatus ReturnStatus { get; set; }
    public DateTime RequestedAt { get; set; } = DateTime.UtcNow;
    public DateTime? RespondedAt { get; set; }
}
public class ClaimAssessment
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ClaimId { get; set; }
    public Guid AssessedBy { get; set; }
    public decimal EstimatedLiability { get; set; }
    public decimal RecommendedSettlement { get; set; }
    public string AssessmentNotes { get; set; } = "";
    public DateTime AssessedAt { get; set; } = DateTime.UtcNow;
}
public class ClaimDecision
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ClaimId { get; set; }
    public Guid AssessmentId { get; set; }
    public DecisionType Decision { get; set; }
    public string DecisionReason { get; set; } = "";
    public Guid DecidedBy { get; set; }
    public decimal ApprovedAmount { get; set; }
    public DateTime DecidedAt { get; set; } = DateTime.UtcNow;
}
public class ClaimSettlement
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ClaimId { get; set; }
    public Guid SettledBy { get; set; }
    public decimal Amount { get; set; }
    public string SettlementReference { get; set; } = "";
    public DateTime SettledAt { get; set; } = DateTime.UtcNow;
}
public class AuditLog
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid? ActorId { get; set; }
    public string Action { get; set; } = "";
    public string EntityType { get; set; } = "";
    public string EntityId { get; set; } = "";
    public string Details { get; set; } = "";
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}
public class ProcessedEvent
{
    public Guid Id { get; set; }
    public Guid ClaimId { get; set; }
    public string EventType { get; set; } = "";
    public string Message { get; set; } = "";
    public DateTime ProcessedAt { get; set; } = DateTime.UtcNow;
}
