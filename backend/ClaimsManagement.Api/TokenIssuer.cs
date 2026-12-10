using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using ClaimsManagement.Application;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace ClaimsManagement.Api;

public class JwtSettings
{
    public string Key { get; set; } = "";
    public string Issuer { get; set; } = "HarborClaims.Local";
    public string Audience { get; set; } = "HarborClaims.Angular";
}
public class TokenIssuer(IOptions<JwtSettings> settings) : ITokenIssuer
{
    public LoginResponse Issue(UserDto user)
    {
        var cfg = settings.Value;
        var expiry = DateTime.UtcNow.AddMinutes(30);
        var token = new JwtSecurityToken(cfg.Issuer, cfg.Audience,
            [new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()), new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
             new Claim(ClaimTypes.Name, user.Name), new Claim(ClaimTypes.Role, user.Role.ToString()), new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())],
            notBefore: DateTime.UtcNow, expires: expiry,
            signingCredentials: new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(cfg.Key)), SecurityAlgorithms.HmacSha256));
        return new(new JwtSecurityTokenHandler().WriteToken(token), expiry, user);
    }
}
