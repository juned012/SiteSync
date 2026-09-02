using Microsoft.IdentityModel.Tokens;
using SiteSync.API.Common;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace SiteSync.API.Auth;

/// <summary>
/// Generates and validates JWT tokens with user identity claims.
/// </summary>
public interface IJwtTokenService
{
    string GenerateToken(int userId, int? orgId, string username, string role, string fullName);
}

public class JwtTokenService : IJwtTokenService
{
    private readonly IConfiguration _config;

    public JwtTokenService(IConfiguration config)
    {
        _config = config;
    }

    public string GenerateToken(int userId, int? orgId, string username, string role, string fullName)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["Jwt:Key"]!));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var expires = DateTime.UtcNow.AddHours(12);

        var claims = new List<Claim>
        {
            new(AppConstants.Claims.UserId, userId.ToString()),
            new(ClaimTypes.Name, username),
            new(ClaimTypes.Role, role),
            new(AppConstants.Claims.Role, role),
            new(AppConstants.Claims.FullName, fullName),
        };

        if (orgId.HasValue)
            claims.Add(new Claim(AppConstants.Claims.OrgId, orgId.Value.ToString()));

        var token = new JwtSecurityToken(
            issuer: _config["Jwt:Issuer"],
            audience: _config["Jwt:Audience"],
            claims: claims,
            expires: expires,
            signingCredentials: creds
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
