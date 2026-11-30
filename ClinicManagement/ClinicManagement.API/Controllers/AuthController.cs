using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using ClinicManagement.Api.Data;
using ClinicManagement.Api.DTOs;
using ClinicManagement.Api.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace ClinicManagement.Api.Controllers
{
    [ApiController]
    [Route("api/auth")]
    public class AuthController : ControllerBase
    {
        private readonly ClinicDbContext _context;
        private readonly IPasswordHasher<User> _passwordHasher;
        private readonly IConfiguration _configuration;

        public AuthController(
            ClinicDbContext context,
            IPasswordHasher<User> passwordHasher,
            IConfiguration configuration)
        {
            _context = context;
            _passwordHasher = passwordHasher;
            _configuration = configuration;
        }

        [AllowAnonymous]
        [HttpPost("login")]
        public async Task<ActionResult<LoginResponse>> Login(
            [FromBody] LoginRequest request)
        {
            var username = request.Username.Trim();

            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.Username == username);

            if (user == null || !user.IsActive)
            {
                return Unauthorized(new
                {
                    message = "Invalid username or password."
                });
            }

            var verificationResult =
                _passwordHasher.VerifyHashedPassword(
                    user,
                    user.PasswordHash,
                    request.Password
                );

            if (verificationResult == PasswordVerificationResult.Failed)
            {
                return Unauthorized(new
                {
                    message = "Invalid username or password."
                });
            }

            var roleName = user.Role switch
            {
                1 => "Admin",
                2 => "Doctor",
                3 => "Receptionist",
                _ => null
            };

            if (roleName == null)
            {
                return Unauthorized(new
                {
                    message = "Account role is invalid."
                });
            }

            var issuer = _configuration["Jwt:Issuer"];
            var audience = _configuration["Jwt:Audience"];
            var key = _configuration["Jwt:Key"];

            if (string.IsNullOrWhiteSpace(issuer) ||
                string.IsNullOrWhiteSpace(audience) ||
                string.IsNullOrWhiteSpace(key))
            {
                throw new InvalidOperationException(
                    "JWT configuration is incomplete."
                );
            }

            var expiryMinutes = _configuration.GetValue<int>(
                "Jwt:ExpiryMinutes",
                60
            );

            if (expiryMinutes <= 0)
            {
                throw new InvalidOperationException(
                    "JWT expiry must be greater than zero."
                );
            }

            var expiresAt =
                DateTime.UtcNow.AddMinutes(expiryMinutes);

            var claims = new List<Claim>
            {
                new Claim(
                    ClaimTypes.NameIdentifier,
                    user.UserId.ToString()
                ),
                new Claim(
                    ClaimTypes.Name,
                    user.Username
                ),
                new Claim(
                    ClaimTypes.Role,
                    roleName
                ),
                new Claim(
                    "FullName",
                    user.FullName
                ),
                new Claim(
                    "SecurityVersion",
                    user.SecurityVersion.ToString()
                )
            };

            var signingKey = new SymmetricSecurityKey(
                Convert.FromBase64String(key)
            );

            var credentials = new SigningCredentials(
                signingKey,
                SecurityAlgorithms.HmacSha256
            );

            var jwt = new JwtSecurityToken(
                issuer: issuer,
                audience: audience,
                claims: claims,
                expires: expiresAt,
                signingCredentials: credentials
            );

            var token = new JwtSecurityTokenHandler()
                .WriteToken(jwt);

            return Ok(new LoginResponse
            {
                Token = token,
                ExpiresAt = expiresAt,
                UserId = user.UserId,
                FullName = user.FullName,
                Username = user.Username,
                Role = roleName
            });
        }

        [Authorize]
        [HttpGet("me")]
        public IActionResult GetCurrentUser()
        {
            return Ok(new
            {
                UserId = User.FindFirstValue(
                    ClaimTypes.NameIdentifier
                ),
                Username = User.Identity?.Name,
                Role = User.FindFirstValue(
                    ClaimTypes.Role
                )
            });
        }

        [Authorize(Roles = "Admin")]
        [HttpGet("admin-only")]
        public IActionResult AdminOnly()
        {
            return Ok(new
            {
                message = "Admin access granted."
            });
        }
    }
}