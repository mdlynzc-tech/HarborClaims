using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using ClaimsManagement.Application;
using ClaimsManagement.Domain;
using ClaimsManagement.Infrastructure;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace ClaimsManagement.Tests;

public class ClaimsIntegrationTests : IDisposable
{
    private readonly ClaimsApiFactory factory = new();
    private static readonly string ClaimantEmail = "claimant@harbor.example";
    private static readonly string OfficerEmail = "officer@harbor.example";
    private static readonly string ManagerEmail = "manager@harbor.example";
    private static SubmitClaimRequest Valid(decimal amount = 1234.56m, string currency = "SGD") =>
        new("SG", ClaimType.Motor, "FICTIONAL-POL-001", DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-1)),
            "Fictional vehicle damage during a demonstration incident.", "Fictional Harbor Road", amount, currency);
    private static async Task<ClaimDetail> Post(HttpClient c, string path, object body) =>
        await ClaimsApiFactory.Read<ClaimDetail>(await c.PostAsJsonAsync(path, body, ClaimsApiFactory.Json));
    private async Task<(HttpClient claimant, HttpClient officer, ClaimDetail claim)> Assigned(decimal amount = 1234.56m, string currency = "SGD")
    {
        var claimant = await factory.Login(ClaimantEmail); var officer = await factory.Login(OfficerEmail);
        var claim = await Post(claimant, "/api/claims", Valid(amount, currency));
        claim = await Post(officer, $"/api/claims/{claim.Id}/assign", new { });
        return (claimant, officer, claim);
    }
    private static Task<ClaimDetail> Assess(HttpClient o, Guid id, decimal liability = 1000m, decimal settlement = 900m) =>
        Post(o, $"/api/claims/{id}/assess", new AssessmentRequest(liability, settlement, "Fictional assessment with sufficient explanation."));
    private static Task<ClaimDetail> Decide(HttpClient o, Guid id, DecisionType decision = DecisionType.Approved) =>
        Post(o, $"/api/claims/{id}/decisions", new DecisionRequest(decision, "Fictional decision with a clear explanation."));

    [Theory]
    [InlineData("claimant@harbor.example", UserRole.Claimant)]
    [InlineData("officer@harbor.example", UserRole.ClaimsOfficer)]
    [InlineData("manager@harbor.example", UserRole.Manager)]
    public async Task All_demo_roles_authenticate_and_me_is_safe(string email, UserRole role)
    {
        using var c = await factory.Login(email);
        var response = await c.GetAsync("/api/auth/me");
        var user = await ClaimsApiFactory.Read<UserDto>(response);
        Assert.Equal(role, user.Role); Assert.Equal(email, user.Email);
        Assert.DoesNotContain("passwordHash", await response.Content.ReadAsStringAsync(), StringComparison.OrdinalIgnoreCase);
    }
    [Theory]
    [InlineData("claimant@harbor.example", "wrong-password")]
    [InlineData("missing@harbor.example", "Demo!Claims2026")]
    public async Task Invalid_login_is_401_and_audited_without_credentials(string email, string password)
    {
        using var c = factory.CreateClient();
        var r = await c.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, password));
        Assert.Equal(HttpStatusCode.Unauthorized, r.StatusCode);
        Assert.Contains("Invalid email or password", await r.Content.ReadAsStringAsync());
        using var scope = factory.Services.CreateScope();
        var log = await scope.ServiceProvider.GetRequiredService<ClaimsDbContext>().AuditLogs.SingleAsync(x => x.Action == "LoginFailed");
        Assert.DoesNotContain(password, log.Details); Assert.Null(log.ActorId);
    }
    [Fact]
    public async Task Anonymous_claim_access_is_401()
    {
        using var c = factory.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await c.GetAsync("/api/claims/my")).StatusCode);
    }
    [Theory]
    [InlineData("malformed")]
    [InlineData("expired")]
    [InlineData("signature")]
    [InlineData("issuer")]
    [InlineData("audience")]
    [InlineData("forged-role")]
    public async Task Invalid_tokens_are_rejected(string kind)
    {
        using var c = factory.CreateClient();
        using var scope = factory.Services.CreateScope();
        var user = await scope.ServiceProvider.GetRequiredService<ClaimsDbContext>().Users.SingleAsync(x => x.Email == ClaimantEmail);
        var token = new JwtSecurityToken(kind == "issuer" ? "Wrong" : "HarborClaims.Local", kind == "audience" ? "Wrong" : "HarborClaims.Angular",
            [new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()), new Claim(ClaimTypes.Role, kind == "forged-role" ? "Manager" : "Claimant")],
            notBefore: DateTime.UtcNow.AddHours(-2), expires: kind == "expired" ? DateTime.UtcNow.AddHours(-1) : DateTime.UtcNow.AddMinutes(10),
            signingCredentials: new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(kind == "signature" ? Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(48)) : factory.JwtKey)), SecurityAlgorithms.HmacSha256));
        c.DefaultRequestHeaders.Authorization = new("Bearer", kind == "malformed" ? "not-a-jwt" : new JwtSecurityTokenHandler().WriteToken(token));
        Assert.Equal(HttpStatusCode.Unauthorized, (await c.GetAsync("/api/auth/me")).StatusCode);
    }
    [Theory]
    [InlineData("claimant@harbor.example")]
    [InlineData("officer@harbor.example")]
    public async Task Manager_reports_and_audit_are_role_protected(string email)
    {
        using var c = await factory.Login(email);
        foreach (string path in new[] { "overview", "workload", "liability", "performance", "claims" })
            Assert.Equal(HttpStatusCode.Forbidden, (await c.GetAsync($"/api/manager/{path}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await c.GetAsync("/api/audit")).StatusCode);
    }
    [Theory]
    [InlineData("assign")]
    [InlineData("information-requests")]
    [InlineData("assess")]
    [InlineData("decisions")]
    [InlineData("settle")]
    public async Task Manager_cannot_bypass_officer_commands(string action)
    {
        using var c = await factory.Login(ManagerEmail);
        Assert.Equal(HttpStatusCode.Forbidden, (await c.PostAsJsonAsync($"/api/claims/{Guid.NewGuid()}/{action}", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await c.PostAsJsonAsync("/api/claims", Valid())).StatusCode);
    }
    [Fact]
    public async Task Claimant_isolation_covers_details_lists_and_information_response()
    {
        var (ca, o, claim) = await Assigned();
        claim = await Post(o, $"/api/claims/{claim.Id}/information-requests", new InformationRequestDto("Provide fictional repair estimates."));
        using var other = await factory.AddUser(UserRole.Claimant);
        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync($"/api/claims/{claim.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await other.PostAsJsonAsync($"/api/claims/{claim.Id}/information-responses", new InformationResponseDto(claim.InformationRequests[0].Id, "Not my fictional claim."))).StatusCode);
        var list = await ClaimsApiFactory.Read<Page<ClaimSummary>>(await other.GetAsync("/api/claims/my"));
        Assert.Empty(list.Items);
        Assert.Equal(HttpStatusCode.Forbidden, (await ca.GetAsync("/api/claims/unassigned")).StatusCode);
        ca.Dispose(); o.Dispose();
    }
    [Fact]
    public async Task Officer_cannot_read_or_assess_another_officers_claim()
    {
        var (ca, o, claim) = await Assigned();
        using var other = await factory.AddUser(UserRole.ClaimsOfficer);
        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync($"/api/claims/{claim.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await other.PostAsJsonAsync($"/api/claims/{claim.Id}/assess", new AssessmentRequest(100m, 90m, "Fictional valid assessment notes."))).StatusCode);
        var list = await ClaimsApiFactory.Read<Page<ClaimSummary>>(await other.GetAsync("/api/claims/assigned"));
        Assert.Empty(list.Items); ca.Dispose(); o.Dispose();
    }
    [Fact]
    public async Task Submission_is_created_with_exact_decimal_storage_and_UTC_history()
    {
        using var c = await factory.Login(ClaimantEmail);
        var response = await c.PostAsJsonAsync("/api/claims", Valid(), ClaimsApiFactory.Json);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode); Assert.NotNull(response.Headers.Location);
        var claim = await ClaimsApiFactory.Read<ClaimDetail>(response);
        Assert.Equal(1234.56m, claim.EstimatedClaimAmount); Assert.Equal(ClaimStatus.Submitted, claim.Status);
        Assert.Single(claim.StatusHistory); Assert.Equal(DateTimeKind.Utc, claim.CreatedAt.Kind);
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ClaimsDbContext>();
        await db.Database.OpenConnectionAsync();
        using var command = db.Database.GetDbConnection().CreateCommand();
        command.CommandText = "SELECT EstimatedClaimAmount, typeof(EstimatedClaimAmount) FROM Claims LIMIT 1";
        using var reader = await command.ExecuteReaderAsync(); Assert.True(await reader.ReadAsync());
        Assert.Equal(123456L, reader.GetInt64(0)); Assert.Equal("integer", reader.GetString(1));
    }
    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(0.001)]
    [InlineData(100000000.01)]
    public async Task Invalid_submission_amounts_are_rejected(double amount)
    {
        using var c = await factory.Login(ClaimantEmail);
        Assert.Equal(HttpStatusCode.BadRequest, (await c.PostAsJsonAsync("/api/claims", Valid((decimal)amount), ClaimsApiFactory.Json)).StatusCode);
        using var scope = factory.Services.CreateScope();
        Assert.Equal(0, await scope.ServiceProvider.GetRequiredService<ClaimsDbContext>().Claims.CountAsync());
    }
    [Fact]
    public async Task Future_date_and_malformed_required_fields_are_rejected()
    {
        using var c = await factory.Login(ClaimantEmail);
        foreach (var r in new[] { Valid() with { IncidentDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(1)) }, Valid() with { IncidentDescription = "" },
            Valid() with { PolicyReference = "<invalid>" }, Valid() with { CurrencyCode = "XYZ" }, Valid() with { ClaimType = (ClaimType)99 }, Valid() with { IncidentDate = default } })
            Assert.Equal(HttpStatusCode.BadRequest, (await c.PostAsJsonAsync("/api/claims", r, ClaimsApiFactory.Json)).StatusCode);
    }
    [Fact]
    public async Task Assignment_is_unique_and_second_attempt_is_conflict()
    {
        var (ca, o, claim) = await Assigned();
        Assert.Equal(ClaimStatus.UnderReview, claim.Status);
        Assert.Equal(HttpStatusCode.Conflict, (await o.PostAsJsonAsync($"/api/claims/{claim.Id}/assign", new { })).StatusCode);
        using var scope = factory.Services.CreateScope();
        Assert.Equal(1, await scope.ServiceProvider.GetRequiredService<ClaimsDbContext>().Assignments.CountAsync());
        ca.Dispose(); o.Dispose();
    }
    [Fact]
    public async Task Concurrent_officers_get_one_winner_and_one_conflict()
    {
        using var ca = await factory.Login(ClaimantEmail); using var o1 = await factory.Login(OfficerEmail);
        using var o2 = await factory.AddUser(UserRole.ClaimsOfficer);
        var claim = await Post(ca, "/api/claims", Valid());
        var results = await Task.WhenAll(o1.PostAsJsonAsync($"/api/claims/{claim.Id}/assign", new { }), o2.PostAsJsonAsync($"/api/claims/{claim.Id}/assign", new { }));
        Assert.Equal(1, results.Count(x => x.StatusCode == HttpStatusCode.OK));
        Assert.Equal(1, results.Count(x => x.StatusCode == HttpStatusCode.Conflict));
        using var scope = factory.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<ClaimsDbContext>();
        Assert.Equal(1, await db.Assignments.CountAsync()); Assert.Equal(1, await db.AuditLogs.CountAsync(x => x.Action == "ClaimAssigned"));
        Assert.Equal(2, await db.StatusHistory.CountAsync());
    }
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Information_response_restores_correct_stage_and_cannot_be_repeated(bool afterAssessment)
    {
        var (ca, o, claim) = await Assigned(); if (afterAssessment) claim = await Assess(o, claim.Id);
        claim = await Post(o, $"/api/claims/{claim.Id}/information-requests", new InformationRequestDto("Please provide fictional inspection details."));
        Assert.Equal(ClaimStatus.InformationRequested, claim.Status);
        Assert.Equal(HttpStatusCode.Conflict, (await o.PostAsJsonAsync($"/api/claims/{claim.Id}/information-requests", new InformationRequestDto("Please supply another report."))).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await o.PostAsJsonAsync($"/api/claims/{claim.Id}/decisions", new DecisionRequest(DecisionType.Approved, "Fictional approval reason."), ClaimsApiFactory.Json)).StatusCode);
        var response = new InformationResponseDto(claim.InformationRequests[0].Id, "Fictional inspection confirms the reported damage.");
        claim = await Post(ca, $"/api/claims/{claim.Id}/information-responses", response);
        Assert.Equal(afterAssessment ? ClaimStatus.UnderAssessment : ClaimStatus.UnderReview, claim.Status);
        Assert.NotNull(claim.InformationRequests[0].RespondedAt);
        Assert.Equal(HttpStatusCode.Conflict, (await ca.PostAsJsonAsync($"/api/claims/{claim.Id}/information-responses", response)).StatusCode);
        ca.Dispose(); o.Dispose();
    }
    [Fact]
    public async Task Invalid_transitions_rollback_without_audit_or_history_changes()
    {
        var (ca, o, claim) = await Assigned();
        Assert.Equal(HttpStatusCode.Conflict, (await o.PostAsJsonAsync($"/api/claims/{claim.Id}/decisions", new DecisionRequest(DecisionType.Approved, "Cannot decide before assessment."), ClaimsApiFactory.Json)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await o.PostAsJsonAsync($"/api/claims/{claim.Id}/settle", new SettlementRequest("TEST-001"))).StatusCode);
        using var scope = factory.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<ClaimsDbContext>();
        Assert.Equal(2, await db.StatusHistory.CountAsync()); Assert.Empty(await db.Decisions.ToListAsync()); Assert.Empty(await db.Settlements.ToListAsync());
        Assert.False(await db.AuditLogs.AnyAsync(x => x.Action == "ClaimApproved" || x.Action == "ClaimSettled"));
        ca.Dispose(); o.Dispose();
    }
    [Theory]
    [InlineData(-1, 0)]
    [InlineData(100, -1)]
    [InlineData(100, 101)]
    [InlineData(1.001, 1)]
    public async Task Invalid_assessment_money_is_rejected(double liability, double settlement)
    {
        var (ca, o, claim) = await Assigned();
        var r = await o.PostAsJsonAsync($"/api/claims/{claim.Id}/assess", new AssessmentRequest((decimal)liability, (decimal)settlement, "Fictional assessment with valid notes."));
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode); ca.Dispose(); o.Dispose();
    }
    [Fact]
    public async Task Approval_is_immutable_and_settlement_uses_snapshot_amount()
    {
        var (ca, o, claim) = await Assigned();
        await Assess(o, claim.Id, 1000.25m, 900.25m); claim = await Decide(o, claim.Id);
        Assert.Equal(ClaimStatus.Approved, claim.Status); Assert.Equal(900.25m, claim.Decision!.ApprovedAmount);
        Assert.Equal(HttpStatusCode.Conflict, (await o.PostAsJsonAsync($"/api/claims/{claim.Id}/assess", new AssessmentRequest(1m, 1m, "Cannot change a final decision."))).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await o.PostAsJsonAsync($"/api/claims/{claim.Id}/decisions", new DecisionRequest(DecisionType.Rejected, "Cannot change a final decision."), ClaimsApiFactory.Json)).StatusCode);
        claim = await Post(o, $"/api/claims/{claim.Id}/settle", new SettlementRequest("TEST-SETTLEMENT-001"));
        Assert.Equal(ClaimStatus.Settled, claim.Status); Assert.Equal(900.25m, claim.Settlement!.Amount);
        Assert.Equal(DateTimeKind.Utc, claim.Settlement.SettledAt.Kind);
        Assert.Equal(HttpStatusCode.Conflict, (await o.PostAsJsonAsync($"/api/claims/{claim.Id}/settle", new SettlementRequest("DUPLICATE"))).StatusCode);
        ca.Dispose(); o.Dispose();
    }
    [Fact]
    public async Task Rejected_claim_cannot_be_settled()
    {
        var (ca, o, claim) = await Assigned(); await Assess(o, claim.Id, 0m, 0m);
        claim = await Decide(o, claim.Id, DecisionType.Rejected); Assert.Equal(ClaimStatus.Rejected, claim.Status);
        Assert.Equal(0m, claim.Decision!.ApprovedAmount);
        Assert.Equal(HttpStatusCode.Conflict, (await o.PostAsJsonAsync($"/api/claims/{claim.Id}/settle", new SettlementRequest("TEST-001"))).StatusCode);
        ca.Dispose(); o.Dispose();
    }
    [Fact]
    public async Task Zero_recommendation_cannot_be_approved()
    {
        var (ca, o, claim) = await Assigned(); await Assess(o, claim.Id, 100m, 0m);
        Assert.Equal(HttpStatusCode.Conflict, (await o.PostAsJsonAsync($"/api/claims/{claim.Id}/decisions", new DecisionRequest(DecisionType.Approved, "Approval requires a positive amount."), ClaimsApiFactory.Json)).StatusCode);
        ca.Dispose(); o.Dispose();
    }
    [Fact]
    public async Task Liability_separates_currencies_latest_assessment_and_disjoint_states()
    {
        using var ca = await factory.Login(ClaimantEmail); using var o = await factory.Login(OfficerEmail); using var manager = await factory.Login(ManagerEmail);
        await Post(ca, "/api/claims", Valid(10.25m, "SGD"));
        var assessed = await Post(ca, "/api/claims", Valid(100m, "SGD")); await Post(o, $"/api/claims/{assessed.Id}/assign", new { });
        await Assess(o, assessed.Id, 80m, 70m); await Assess(o, assessed.Id, 60.75m, 50m);
        await Post(o, $"/api/claims/{assessed.Id}/information-requests", new InformationRequestDto("Fictional follow-up inspection details."));
        var approved = await Post(ca, "/api/claims", Valid(200m, "USD")); await Post(o, $"/api/claims/{approved.Id}/assign", new { });
        await Assess(o, approved.Id, 150m, 120.50m); await Decide(o, approved.Id);
        var rejected = await Post(ca, "/api/claims", Valid(999m, "SGD")); await Post(o, $"/api/claims/{rejected.Id}/assign", new { });
        await Assess(o, rejected.Id, 900m, 800m); await Decide(o, rejected.Id, DecisionType.Rejected);
        var settled = await Post(ca, "/api/claims", Valid(777m, "AUD")); await Post(o, $"/api/claims/{settled.Id}/assign", new { });
        await Assess(o, settled.Id, 600m, 500m); await Decide(o, settled.Id); await Post(o, $"/api/claims/{settled.Id}/settle", new SettlementRequest("TEST-001"));
        var rows = await ClaimsApiFactory.Read<List<LiabilityDto>>(await manager.GetAsync("/api/manager/liability"));
        Assert.Equal(71m, rows.Single(x => x.CurrencyCode == "SGD").EstimatedOutstandingExposure);
        Assert.Equal(0m, rows.Single(x => x.CurrencyCode == "SGD").ApprovedUnpaidLiability);
        Assert.Equal(0m, rows.Single(x => x.CurrencyCode == "USD").EstimatedOutstandingExposure);
        Assert.Equal(120.50m, rows.Single(x => x.CurrencyCode == "USD").ApprovedUnpaidLiability);
        Assert.Equal(new LiabilityDto("AUD", 0m, 0m), rows.Single(x => x.CurrencyCode == "AUD"));
        var perf = await ClaimsApiFactory.Read<PerformanceDto>(await manager.GetAsync("/api/manager/performance"));
        Assert.Equal(3, perf.DecidedClaims); Assert.NotNull(perf.AverageProcessingHours); Assert.True(perf.AverageProcessingHours >= 0);
        var workload = await ClaimsApiFactory.Read<List<WorkloadDto>>(await manager.GetAsync("/api/manager/workload"));
        Assert.Equal(4, workload[0].AssignedClaims); Assert.Equal(1, workload[0].OutstandingClaims); Assert.Equal(3, workload[0].CompletedClaims);
    }
    [Fact]
    public async Task No_decisions_returns_null_performance_not_fabricated_metric()
    {
        using var m = await factory.Login(ManagerEmail);
        var perf = await ClaimsApiFactory.Read<PerformanceDto>(await m.GetAsync("/api/manager/performance"));
        Assert.Equal(0, perf.DecidedClaims); Assert.Null(perf.AverageProcessingHours);
    }
    [Fact]
    public async Task Background_worker_actually_persists_event_receipt()
    {
        using var c = await factory.Login(ClaimantEmail); var claim = await Post(c, "/api/claims", Valid());
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        while (true)
        {
            using var scope = factory.Services.CreateScope();
            var record = await scope.ServiceProvider.GetRequiredService<ClaimsDbContext>().ProcessedEvents.FirstOrDefaultAsync(x => x.ClaimId == claim.Id, timeout.Token);
            if (record != null) { Assert.Equal("ClaimSubmitted", record.EventType); Assert.Contains("No email, SMS or payment", record.Message); break; }
            await Task.Delay(25, timeout.Token);
        }
    }
    [Fact]
    public async Task Pagination_filters_and_invalid_pages_are_enforced()
    {
        using var c = await factory.Login(ClaimantEmail);
        var claim = await Post(c, "/api/claims", Valid()); await Post(c, "/api/claims", Valid());
        var page = await ClaimsApiFactory.Read<Page<ClaimSummary>>(await c.GetAsync("/api/claims/my?pageSize=1"));
        Assert.Equal(2, page.Total); Assert.Single(page.Items);
        var found = await ClaimsApiFactory.Read<Page<ClaimSummary>>(await c.GetAsync($"/api/claims/my?search={claim.ClaimReference}&status=Submitted"));
        Assert.Single(found.Items);
        Assert.Equal(HttpStatusCode.BadRequest, (await c.GetAsync("/api/claims/my?page=0")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await c.GetAsync("/api/claims/my?pageSize=101")).StatusCode);
    }
    [Fact]
    public async Task Audit_captures_full_workflow_and_is_not_editable()
    {
        var (ca, o, claim) = await Assigned();
        claim = await Post(o, $"/api/claims/{claim.Id}/information-requests", new InformationRequestDto("Fictional information request details."));
        await Post(ca, $"/api/claims/{claim.Id}/information-responses", new InformationResponseDto(claim.InformationRequests[0].Id, "Fictional information response details."));
        await Assess(o, claim.Id); await Decide(o, claim.Id); await Post(o, $"/api/claims/{claim.Id}/settle", new SettlementRequest("TEST-001"));
        using var manager = await factory.Login(ManagerEmail);
        var audit = await ClaimsApiFactory.Read<Page<AuditDto>>(await manager.GetAsync("/api/audit?pageSize=100"));
        foreach (var action in new[] { "LoginSucceeded", "ClaimSubmitted", "ClaimAssigned", "InformationRequested", "InformationReceived", "ClaimAssessed", "ClaimApproved", "ClaimSettled" })
            Assert.Contains(audit.Items, x => x.Action == action);
        Assert.DoesNotContain(audit.Items, x => x.Details.Contains(DemoSeeder.DemoPassword));
        Assert.Equal(HttpStatusCode.MethodNotAllowed, (await manager.DeleteAsync("/api/audit")).StatusCode);
        ca.Dispose(); o.Dispose();
    }
    [Fact]
    public async Task OpenAPI_is_generated_with_security_and_core_endpoints()
    {
        using var c = factory.CreateClient(); var r = await c.GetAsync("/swagger/v1/swagger.json");
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        string json = await r.Content.ReadAsStringAsync(); Assert.Contains("/api/claims/{id}/settle", json); Assert.Contains("Bearer", json);
    }
    [Fact]
    public async Task Seeded_startup_regression_produces_all_demo_states()
    {
        using var seeded = new ClaimsApiFactory(true); using var manager = await seeded.Login(ManagerEmail);
        var overview = await ClaimsApiFactory.Read<OverviewDto>(await manager.GetAsync("/api/manager/overview"));
        Assert.Equal(8, overview.TotalClaims);
        foreach (var s in Enum.GetValues<ClaimStatus>()) Assert.True(overview.ClaimsByStatus[s.ToString()] > 0);
    }
    public void Dispose() => factory.Dispose();
}
