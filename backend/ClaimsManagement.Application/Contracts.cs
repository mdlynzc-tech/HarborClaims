using System.ComponentModel.DataAnnotations;
using ClaimsManagement.Domain;

namespace ClaimsManagement.Application;

public record Actor(Guid Id, UserRole Role);
public sealed class AppException(int statusCode, string message) : Exception(message)
{
    public int StatusCode { get; } = statusCode;
}
public record UserDto(Guid Id, string Name, string Email, UserRole Role);
public record LoginRequest([Required, EmailAddress, MaxLength(254)] string Email, [Required, MaxLength(128)] string Password);
public record LoginResponse(string AccessToken, DateTime ExpiresAt, UserDto User);
public record SubmitClaimRequest(
    [Required, RegularExpression("^(SG|AU)$")] string MarketCode,
    [EnumDataType(typeof(ClaimType))] ClaimType ClaimType,
    [Required, StringLength(50, MinimumLength = 3), RegularExpression("^[A-Za-z0-9][A-Za-z0-9/-]*$")] string PolicyReference,
    DateOnly IncidentDate,
    [Required, StringLength(4000, MinimumLength = 10)] string IncidentDescription,
    [Required, StringLength(200, MinimumLength = 3)] string IncidentLocation,
    decimal EstimatedClaimAmount,
    [Required, RegularExpression("^(SGD|AUD|USD)$")] string CurrencyCode);
public record InformationRequestDto([Required, StringLength(2000, MinimumLength = 5)] string RequestDescription);
public record InformationResponseDto(Guid RequestId, [Required, StringLength(4000, MinimumLength = 5)] string Response);
public record AssessmentRequest(decimal EstimatedLiability, decimal RecommendedSettlement,
    [Required, StringLength(4000, MinimumLength = 10)] string AssessmentNotes);
public record DecisionRequest([EnumDataType(typeof(DecisionType))] DecisionType Decision,
    [Required, StringLength(2000, MinimumLength = 5)] string DecisionReason);
public record SettlementRequest([Required, StringLength(100, MinimumLength = 3)] string SettlementReference);
public record Page<T>(IReadOnlyList<T> Items, int Total, int PageNumber, int PageSize);
public record ClaimSummary(Guid Id, string ClaimReference, ClaimType ClaimType, string MarketCode,
    string CurrencyCode, decimal EstimatedClaimAmount, ClaimStatus Status, DateTime CreatedAt,
    string? AssignedOfficerName);
public record HistoryDto(Guid Id, ClaimStatus? PreviousStatus, ClaimStatus NewStatus, string Reason, DateTime ChangedAt, string ChangedBy);
public record InfoDto(Guid Id, string RequestDescription, string? Response, DateTime RequestedAt, DateTime? RespondedAt);
public record AssessmentDto(Guid Id, decimal EstimatedLiability, decimal RecommendedSettlement, string AssessmentNotes, DateTime AssessedAt, string AssessedBy);
public record DecisionDto(DecisionType Decision, string DecisionReason, decimal ApprovedAmount, DateTime DecidedAt, string DecidedBy);
public record SettlementDto(decimal Amount, string SettlementReference, DateTime SettledAt);
public record EventDto(string EventType, string Message, DateTime ProcessedAt);
public record ClaimDetail(Guid Id, string ClaimReference, Guid ClaimantId, string ClaimantName,
    ClaimType ClaimType, string MarketCode, string PolicyReference, DateOnly IncidentDate, string IncidentLocation,
    string IncidentDescription, decimal EstimatedClaimAmount, string CurrencyCode, ClaimStatus Status,
    Guid? AssignedOfficerId, string? AssignedOfficerName, DateTime CreatedAt, DateTime UpdatedAt,
    IReadOnlyList<HistoryDto> StatusHistory, IReadOnlyList<InfoDto> InformationRequests,
    IReadOnlyList<AssessmentDto> Assessments, DecisionDto? Decision, SettlementDto? Settlement,
    IReadOnlyList<EventDto> ProcessedEvents);
public record OverviewDto(int TotalClaims, IReadOnlyDictionary<string, int> ClaimsByStatus, int UnassignedClaims);
public record WorkloadDto(Guid OfficerId, string OfficerName, int AssignedClaims, int OutstandingClaims, int CompletedClaims, int AwaitingOfficerAction, int AwaitingClaimant, int AwaitingSettlement);
public record LiabilityDto(string CurrencyCode, decimal EstimatedOutstandingExposure, decimal ApprovedUnpaidLiability);
public record OfficerPerformanceDto(string OfficerName, int ProcessedClaims, double? AverageProcessingHours);
public record PerformanceDto(int DecidedClaims, double? AverageProcessingHours, IReadOnlyList<OfficerPerformanceDto> Officers, IReadOnlyDictionary<string, int> OutstandingByStatus, string Definition);
public record AuditDto(Guid Id, string? ActorName, string Action, string EntityType, string EntityId, string Details, DateTime Timestamp);
public record ClaimEvent(Guid EventId, Guid ClaimId, string EventType);

public interface IEventPublisher { bool TryPublish(ClaimEvent notification); }
public interface ITokenIssuer { LoginResponse Issue(UserDto user); }
public interface IAuthService
{
    Task<LoginResponse> Login(LoginRequest request, CancellationToken ct);
    Task<UserDto> Me(Guid id, CancellationToken ct);
}
public interface IClaimsService
{
    Task<ClaimDetail> Submit(Actor actor, SubmitClaimRequest request, CancellationToken ct);
    Task<Page<ClaimSummary>> List(Actor actor, string scope, int page, int pageSize, ClaimStatus? status, string? search, CancellationToken ct);
    Task<ClaimDetail> Detail(Actor actor, Guid id, CancellationToken ct);
    Task<ClaimDetail> Assign(Actor actor, Guid id, CancellationToken ct);
    Task<ClaimDetail> RequestInformation(Actor actor, Guid id, InformationRequestDto request, CancellationToken ct);
    Task<ClaimDetail> Respond(Actor actor, Guid id, InformationResponseDto request, CancellationToken ct);
    Task<ClaimDetail> Assess(Actor actor, Guid id, AssessmentRequest request, CancellationToken ct);
    Task<ClaimDetail> Decide(Actor actor, Guid id, DecisionRequest request, CancellationToken ct);
    Task<ClaimDetail> Settle(Actor actor, Guid id, SettlementRequest request, CancellationToken ct);
}
public interface IReportingService
{
    Task<OverviewDto> Overview(CancellationToken ct);
    Task<IReadOnlyList<WorkloadDto>> Workload(CancellationToken ct);
    Task<IReadOnlyList<LiabilityDto>> Liability(CancellationToken ct);
    Task<PerformanceDto> Performance(CancellationToken ct);
    Task<Page<AuditDto>> Audit(int page, int pageSize, CancellationToken ct);
}
