namespace ClaimsManagement.Domain;

public static class ClaimRules
{
    public static readonly string[] SupportedCurrencies = ["SGD", "AUD", "USD"];
    public static readonly string[] SupportedMarkets = ["SG", "AU"];
    public const decimal MaximumAmount = 100_000_000m;
    public static bool ValidMoney(decimal value, bool allowZero = true) =>
        value >= (allowZero ? 0m : 0.01m) && value <= MaximumAmount && decimal.Round(value, 2) == value;
    public static bool Unresolved(ClaimStatus status) => status is ClaimStatus.Submitted or ClaimStatus.UnderReview or ClaimStatus.InformationRequested or ClaimStatus.UnderAssessment;
    public static bool CanRequestInformation(ClaimStatus status) => status is ClaimStatus.UnderReview or ClaimStatus.UnderAssessment;
    public static bool CanAssess(ClaimStatus status) => status is ClaimStatus.UnderReview or ClaimStatus.UnderAssessment;
}
