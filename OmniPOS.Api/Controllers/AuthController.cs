using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using OmniPOS.Api.Data;
using OmniPOS.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace OmniPOS.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly OmniDbContext _context;
    private readonly IConfiguration _config;

    public AuthController(OmniDbContext context, IConfiguration config)
    {
        _context = context;
        _config = config;
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        var staff = await _context.StaffMembers
            .IgnoreQueryFilters() 
            .FirstOrDefaultAsync(s => s.Username == request.Username);

        if (staff == null)
        {
            return Unauthorized(new { message = "Invalid username or password" });
        }

        bool isValid = PasswordHasher.VerifyPassword(request.Password, staff.PasswordHash);

        if (!isValid)
        {
            return Unauthorized(new { message = "Invalid username or password" });
        }

        try
        {
            var token = GenerateJwtToken(staff);

            return Ok(new
            {
                token,
                user = new
                {
                    id = staff.StaffId,
                    fullName = staff.FullName,
                    role = staff.Role,
                    tenantId = staff.TenantId
                }
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Server Error: " + ex.Message });
        }
    }

    private string GenerateJwtToken(Staff staff)
    {
        var jwtKey = _config["Jwt:Key"] ?? "a_very_secure_and_long_secret_key_for_omnipos_2026";
        var jwtIssuer = _config["Jwt:Issuer"] ?? "OmniPOS";

        var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey));
        var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, staff.StaffId.ToString()),
            new Claim(ClaimTypes.Role, staff.Role),
            new Claim("TenantId", staff.TenantId.ToString()),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        var token = new JwtSecurityToken(
            issuer: jwtIssuer,
            audience: jwtIssuer,
            claims: claims,
            expires: DateTime.Now.AddDays(7),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}

public class LoginRequest
{
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}
