using ClaimsManagement.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace ClaimsManagement.Infrastructure;

public class ClaimsDbContext(DbContextOptions<ClaimsDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<InsuranceClaim> Claims => Set<InsuranceClaim>();
    public DbSet<ClaimAssignment> Assignments => Set<ClaimAssignment>();
    public DbSet<ClaimStatusHistory> StatusHistory => Set<ClaimStatusHistory>();
    public DbSet<InformationRequest> InformationRequests => Set<InformationRequest>();
    public DbSet<ClaimAssessment> Assessments => Set<ClaimAssessment>();
    public DbSet<ClaimDecision> Decisions => Set<ClaimDecision>();
    public DbSet<ClaimSettlement> Settlements => Set<ClaimSettlement>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<ProcessedEvent> ProcessedEvents => Set<ProcessedEvent>();

    protected override void OnModelCreating(ModelBuilder m)
    {
        m.Entity<User>().HasIndex(x => x.Email).IsUnique();
        m.Entity<User>().Property(x => x.Email).HasMaxLength(254);
        m.Entity<User>().Property(x => x.Name).HasMaxLength(100);
        m.Entity<User>().Property(x => x.Role).HasConversion<string>();
        m.Entity<InsuranceClaim>().HasIndex(x => x.ClaimReference).IsUnique();
        m.Entity<InsuranceClaim>().HasIndex(x => new { x.ClaimantId, x.CreatedAt });
        m.Entity<InsuranceClaim>().HasIndex(x => new { x.AssignedOfficerId, x.Status });
        m.Entity<InsuranceClaim>().Property(x => x.Version).IsConcurrencyToken();
        m.Entity<InsuranceClaim>().Property(x => x.Status).HasConversion<string>();
        m.Entity<InsuranceClaim>().Property(x => x.ClaimType).HasConversion<string>();
        m.Entity<InsuranceClaim>().HasOne(x => x.Claimant).WithMany().HasForeignKey(x => x.ClaimantId).OnDelete(DeleteBehavior.Restrict);
        m.Entity<InsuranceClaim>().HasOne(x => x.AssignedOfficer).WithMany().HasForeignKey(x => x.AssignedOfficerId).OnDelete(DeleteBehavior.Restrict);
        m.Entity<InsuranceClaim>().ToTable(t =>
        {
            t.HasCheckConstraint("CK_Claim_Amount", "EstimatedClaimAmount > 0 AND EstimatedClaimAmount <= 10000000000");
            t.HasCheckConstraint("CK_Claim_Currency", "CurrencyCode IN ('SGD','AUD','USD')");
            t.HasCheckConstraint("CK_Claim_Market", "MarketCode IN ('SG','AU')");
        });
        ClaimForeignKey<ClaimAssignment>(m);
        m.Entity<ClaimAssignment>().HasIndex(x => x.ClaimId).IsUnique().HasFilter("ReleasedAt IS NULL");
        m.Entity<ClaimAssignment>().HasOne<User>().WithMany().HasForeignKey(x => x.OfficerId).OnDelete(DeleteBehavior.Restrict);
        m.Entity<ClaimAssignment>().HasOne<User>().WithMany().HasForeignKey(x => x.AssignedBy).OnDelete(DeleteBehavior.Restrict);
        ClaimForeignKey<ClaimStatusHistory>(m);
        m.Entity<ClaimStatusHistory>().HasOne<User>().WithMany().HasForeignKey(x => x.ChangedBy).OnDelete(DeleteBehavior.Restrict);
        m.Entity<ClaimStatusHistory>().Property(x => x.PreviousStatus).HasConversion<string>();
        m.Entity<ClaimStatusHistory>().Property(x => x.NewStatus).HasConversion<string>();
        ClaimForeignKey<InformationRequest>(m);
        m.Entity<InformationRequest>().HasIndex(x => x.ClaimId).IsUnique().HasFilter("RespondedAt IS NULL");
        m.Entity<InformationRequest>().HasOne<User>().WithMany().HasForeignKey(x => x.RequestedBy).OnDelete(DeleteBehavior.Restrict);
        m.Entity<InformationRequest>().Property(x => x.ReturnStatus).HasConversion<string>();
        ClaimForeignKey<ClaimAssessment>(m);
        m.Entity<ClaimAssessment>().HasOne<User>().WithMany().HasForeignKey(x => x.AssessedBy).OnDelete(DeleteBehavior.Restrict);
        m.Entity<ClaimAssessment>().HasIndex(x => new { x.ClaimId, x.AssessedAt });
        m.Entity<ClaimAssessment>().ToTable(t => t.HasCheckConstraint("CK_Assessment_Amounts", "EstimatedLiability >= 0 AND EstimatedLiability <= 10000000000 AND RecommendedSettlement >= 0 AND RecommendedSettlement <= EstimatedLiability"));
        ClaimForeignKey<ClaimDecision>(m);
        m.Entity<ClaimDecision>().HasIndex(x => x.ClaimId).IsUnique();
        m.Entity<ClaimDecision>().HasOne<ClaimAssessment>().WithMany().HasForeignKey(x => x.AssessmentId).OnDelete(DeleteBehavior.Restrict);
        m.Entity<ClaimDecision>().HasOne<User>().WithMany().HasForeignKey(x => x.DecidedBy).OnDelete(DeleteBehavior.Restrict);
        m.Entity<ClaimDecision>().Property(x => x.Decision).HasConversion<string>();
        m.Entity<ClaimDecision>().ToTable(t => t.HasCheckConstraint("CK_Decision_Amount", "(Decision = 'Approved' AND ApprovedAmount > 0 AND ApprovedAmount <= 10000000000) OR (Decision = 'Rejected' AND ApprovedAmount = 0)"));
        ClaimForeignKey<ClaimSettlement>(m);
        m.Entity<ClaimSettlement>().HasIndex(x => x.ClaimId).IsUnique();
        m.Entity<ClaimSettlement>().HasOne<User>().WithMany().HasForeignKey(x => x.SettledBy).OnDelete(DeleteBehavior.Restrict);
        m.Entity<ClaimSettlement>().ToTable(t => t.HasCheckConstraint("CK_Settlement_Amount", "Amount > 0 AND Amount <= 10000000000"));
        m.Entity<AuditLog>().HasOne<User>().WithMany().HasForeignKey(x => x.ActorId).OnDelete(DeleteBehavior.Restrict);
        m.Entity<AuditLog>().HasIndex(x => x.Timestamp);
        ClaimForeignKey<ProcessedEvent>(m);
        var money = new ValueConverter<decimal, long>(v => (long)(v * 100m), v => v / 100m);
        var utc = new ValueConverter<DateTime, DateTime>(v => v.ToUniversalTime(), v => DateTime.SpecifyKind(v, DateTimeKind.Utc));
        foreach (var entity in m.Model.GetEntityTypes())
        foreach (var property in entity.GetProperties())
        {
            if (property.ClrType == typeof(decimal)) property.SetValueConverter(money);
            if (property.ClrType == typeof(DateTime) || property.ClrType == typeof(DateTime?)) property.SetValueConverter(utc);
        }
    }
    private static void ClaimForeignKey<T>(ModelBuilder m) where T : class =>
        m.Entity<T>().HasOne<InsuranceClaim>().WithMany().HasForeignKey("ClaimId").OnDelete(DeleteBehavior.Restrict);
}
