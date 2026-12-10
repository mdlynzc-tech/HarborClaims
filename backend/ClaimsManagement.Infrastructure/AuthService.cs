using ClaimsManagement.Application;
using ClaimsManagement.Domain;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ClaimsManagement.Infrastructure;

public class AuthService(ClaimsDbContext db, IPasswordHasher<User> hasher, ITokenIssuer issuer) : IAuthService
{
    private static readonly User Dummy = new() { Name = "Dummy", Email = "dummy@local.invalid" };
    private static readonly string DummyHash = new PasswordHasher<User>().HashPassword(Dummy, Guid.NewGuid().ToString());
    public async Task<LoginResponse> Login(LoginRequest r, CancellationToken ct)
    {
        var email = r.Email.Trim().ToLowerInvariant();
        var user = await db.Users.SingleOrDefaultAsync(x => x.Email == email, ct);
        var result = hasher.VerifyHashedPassword(user ?? Dummy, user?.PasswordHash ?? DummyHash, r.Password);
        if (user == null || result == PasswordVerificationResult.Failed)
        {
            db.AuditLogs.Add(new AuditLog { Action = "LoginFailed", EntityType = "Authentication", Details = "Credentials rejected; no password or token recorded" });
            await db.SaveChangesAsync(ct);
            throw new AppException(401, "Invalid email or password.");
        }
        if (result == PasswordVerificationResult.SuccessRehashNeeded) user.PasswordHash = hasher.HashPassword(user, r.Password);
        db.AuditLogs.Add(new AuditLog { ActorId = user.Id, Action = "LoginSucceeded", EntityType = "User", EntityId = user.Id.ToString(), Details = "Successful authentication" });
        await db.SaveChangesAsync(ct);
        return issuer.Issue(new UserDto(user.Id, user.Name, user.Email, user.Role));
    }
    public async Task<UserDto> Me(Guid id, CancellationToken ct) =>
        await db.Users.AsNoTracking().Where(x => x.Id == id).Select(x => new UserDto(x.Id, x.Name, x.Email, x.Role)).SingleOrDefaultAsync(ct)
        ?? throw new AppException(401, "Account is no longer available.");
}
