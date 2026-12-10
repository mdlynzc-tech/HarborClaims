using ClaimsManagement.Application;
using ClaimsManagement.Domain;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ClaimsManagement.Infrastructure;

public static class DemoSeeder
{
    // Public fictional local demo credential, also documented in README. Never use in production.
    public const string DemoPassword = "Demo!Claims2026";
    public static async Task Seed(ClaimsDbContext db, IPasswordHasher<User> hasher, IClaimsService claims, bool seedClaims)
    {
        if (!await db.Users.AnyAsync())
        {
            foreach (var (name, email, role) in new[]
            {
                ("Avery Chen", "claimant@harbor.example", UserRole.Claimant),
                ("Jordan Lee", "officer@harbor.example", UserRole.ClaimsOfficer),
                ("Morgan Ellis", "manager@harbor.example", UserRole.Manager)
            })
            {
                var u = new User { Name = name, Email = email, Role = role };
                u.PasswordHash = hasher.HashPassword(u, DemoPassword);
                db.Users.Add(u);
            }
            await db.SaveChangesAsync();
        }
        if (!seedClaims || await db.Claims.AnyAsync()) return;
        var claimant = await db.Users.SingleAsync(x => x.Email == "claimant@harbor.example");
        var officer = await db.Users.SingleAsync(x => x.Email == "officer@harbor.example");
        var ca = new Actor(claimant.Id, claimant.Role); var oa = new Actor(officer.Id, officer.Role);
        var ct = CancellationToken.None;
        async Task<ClaimDetail> Submit(string currency, decimal amount, ClaimType type = ClaimType.Motor) =>
            await claims.Submit(ca, new SubmitClaimRequest(currency == "AUD" ? "AU" : "SG", type, "DEMO-POL-2026",
                DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-2)), "Synthetic demonstration: fictional incident and supporting repair estimate.",
                "Fictional Harbor Street", amount, currency), ct);
        await Submit("SGD", 4250.75m);
        await Submit("AUD", 1800.50m, ClaimType.Property);
        var review = await Submit("AUD", 7200m, ClaimType.Property);
        await claims.Assign(oa, review.Id, ct);
        var information = await Submit("SGD", 980m);
        await claims.Assign(oa, information.Id, ct);
        await claims.RequestInformation(oa, information.Id, new("Please provide the fictional repair estimate details."), ct);
        var assessed = await Submit("USD", 6400.25m, ClaimType.Property);
        await claims.Assign(oa, assessed.Id, ct);
        await claims.Assess(oa, assessed.Id, new(5900.25m, 5500.25m, "Synthetic assessment based on a fictional inspection."), ct);
        var approved = await Submit("USD", 2300m);
        await claims.Assign(oa, approved.Id, ct);
        await claims.Assess(oa, approved.Id, new(2000m, 1750.50m, "Synthetic assessment based on a fictional repair estimate."), ct);
        await claims.Decide(oa, approved.Id, new(DecisionType.Approved, "Approved for this fictional demo scenario."), ct);
        var rejected = await Submit("SGD", 3400m, ClaimType.Property);
        await claims.Assign(oa, rejected.Id, ct);
        await claims.Assess(oa, rejected.Id, new(0m, 0m, "Synthetic assessment: insufficient fictional coverage."), ct);
        await claims.Decide(oa, rejected.Id, new(DecisionType.Rejected, "Rejected for this fictional demo scenario."), ct);
        var settled = await Submit("AUD", 1450.75m);
        await claims.Assign(oa, settled.Id, ct);
        await claims.Assess(oa, settled.Id, new(1200m, 1100.75m, "Synthetic assessment of fictional vehicle damage."), ct);
        await claims.Decide(oa, settled.Id, new(DecisionType.Approved, "Approved for this fictional demo scenario."), ct);
        await claims.Settle(oa, settled.Id, new("DEMO-SETTLEMENT-001"), ct);
        db.AuditLogs.Add(new AuditLog { Action = "DemoScenariosSeeded", EntityType = "System", Details = "All demonstration claims, accounts and timings are synthetic; seeded through real application commands." });
        await db.SaveChangesAsync();
    }
}
