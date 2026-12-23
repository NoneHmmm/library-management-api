using System.IdentityModel.Tokens.Jwt;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.Tokens;

namespace Library.Api;

[ApiController, Route("api/auth")]
public class AuthController(IConfiguration config, SymmetricSecurityKey key) : ControllerBase
{
    [HttpPost("login"), AllowAnonymous, EnableRateLimiting("login")]
    public ActionResult<TokenResponse> Login(LoginInput input)
    {
        if (input.Username != "librarian" || !CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(input.Password), Encoding.UTF8.GetBytes(config["Librarian:Password"]!)))
            return Unauthorized();

        var expires = DateTime.UtcNow.AddHours(1);
        var token = new JwtSecurityToken("Library.Api", "Library.Staff",
            [new(JwtRegisteredClaimNames.Sub, input.Username)], expires: expires,
            signingCredentials: new(key, SecurityAlgorithms.HmacSha256));
        return new TokenResponse(new JwtSecurityTokenHandler().WriteToken(token), expires);
    }
}
