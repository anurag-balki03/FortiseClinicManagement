
using ClinicManagement.Api.Data;
using ClinicManagement.Api.DTOs;
using ClinicManagement.Api.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace ClinicManagement.Api.Controllers
{
    [ApiController]
    [Route("api/users")]
    [Authorize(Roles = "Admin")]
    public class UsersController : ControllerBase
    {
        private readonly ClinicDbContext _context;
        private readonly IPasswordHasher<User> _passwordHasher;

        public UsersController(
            ClinicDbContext context,
            IPasswordHasher<User> passwordHasher)
        {
            _context = context;
            _passwordHasher = passwordHasher;
        }

        // GET: api/users
        // Admin only
        [HttpGet]
        public async Task<ActionResult<IEnumerable<UserResponse>>> GetUsers()
        {
            var users = await _context.Users
                .AsNoTracking()
                .Select(u => new UserResponse
                {
                    UserId = u.UserId,
                    FullName = u.FullName,
                    Username = u.Username,
                    Role = u.Role,
                    IsActive = u.IsActive,
                    CreatedAt = u.CreatedAt
                })
                .ToListAsync();

            return Ok(users);
        }

        // GET: api/users/1
        // Admin only
        [HttpGet("{id:int}")]
        public async Task<ActionResult<UserResponse>> GetUserById(int id)
        {
            var user = await _context.Users
                .AsNoTracking()
                .Where(u => u.UserId == id)
                .Select(u => new UserResponse
                {
                    UserId = u.UserId,
                    FullName = u.FullName,
                    Username = u.Username,
                    Role = u.Role,
                    IsActive = u.IsActive,
                    CreatedAt = u.CreatedAt
                })
                .FirstOrDefaultAsync();

            if (user == null)
            {
                return NotFound(new
                {
                    message = "User not found."
                });
            }

            return Ok(user);
        }

        // POST: api/users
        // Admin only
        [HttpPost]
        public async Task<ActionResult<UserResponse>> CreateUser(
            [FromBody] CreateUserRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.FullName) ||
                string.IsNullOrWhiteSpace(request.Username) ||
                string.IsNullOrWhiteSpace(request.Password))
            {
                return BadRequest(new
                {
                    message = "Full name, username and password are required."
                });
            }

            var fullName = request.FullName.Trim();
            var username = request.Username.Trim();

            // Validate field lengths
            if (fullName.Length > 50 || username.Length > 50)
            {
                return BadRequest(new
                {
                    message = "Full name and username must not exceed 50 characters."
                });
            }

            if (request.Password.Length < 8)
            {
                return BadRequest(new
                {
                    message = "Password must contain at least 8 characters."
                });
            }

            // Validate role
            if (request.Role < 1 || request.Role > 3)
            {
                return BadRequest(new
                {
                    message = "Invalid role. Use 1=Admin, 2=Doctor, 3=Receptionist."
                });
            }

            // Check for duplicate username
            var usernameExists = await _context.Users
                .AnyAsync(u => u.Username == username);

            if (usernameExists)
            {
                return Conflict(new
                {
                    message = "Username already exists."
                });
            }

            // Create user
            var user = new User
            {
                FullName = fullName,
                Username = username,
                Role = request.Role,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            // Store password as a secure hash
            user.PasswordHash = _passwordHasher.HashPassword(
                user,
                request.Password
            );

            _context.Users.Add(user);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                // Avoid exposing SQL Server details to the client.
                // Check whether a concurrent request created
                // the same username.
                if (await _context.Users
                    .AsNoTracking()
                    .AnyAsync(u => u.Username == username))
                {
                    return Conflict(new
                    {
                        message = "Username already exists."
                    });
                }

                throw;
            }

            // Never return PasswordHash
            var response = new UserResponse
            {
                UserId = user.UserId,
                FullName = user.FullName,
                Username = user.Username,
                Role = user.Role,
                IsActive = user.IsActive,
                CreatedAt = user.CreatedAt
            };

            return CreatedAtAction(
                nameof(GetUserById),
                new { id = user.UserId },
                response
            );
        }

        // PUT: api/users/1
        [HttpPut("{id:int}")]
        public async Task<IActionResult> UpdateUser(
            int id,
            [FromBody] UpdateUserRequest request)
        {
            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.UserId == id);

            if (user == null)
            {
                return NotFound(new
                {
                    message = "User not found."
                });
            }

            var currentUserId = User.FindFirst(
                ClaimTypes.NameIdentifier)?.Value;

            // Prevent Admin from changing their own role
            if (currentUserId == id.ToString() &&
                user.Role != request.Role)
            {
                return BadRequest(new
                {
                    message = "You cannot change your own role."
                });
            }

            var fullName = request.FullName.Trim();
            var username = request.Username.Trim();

            if (string.IsNullOrWhiteSpace(fullName) ||
                string.IsNullOrWhiteSpace(username))
            {
                return BadRequest(new
                {
                    message = "Full name and username are required."
                });
            }

            var usernameExists = await _context.Users
                .AnyAsync(u =>
                    u.Username == username &&
                    u.UserId != id);

            if (usernameExists)
            {
                return Conflict(new
                {
                    message = "Username already exists."
                });
            }

            // Invalidate existing tokens when identity details change
            if (user.Username != username ||
                user.Role != request.Role ||
                user.FullName != fullName)
            {
                user.SecurityVersion++;
            }

            user.FullName = fullName;
            user.Username = username;
            user.Role = request.Role;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                if (await _context.Users
                    .AsNoTracking()
                    .AnyAsync(u =>
                        u.Username == username &&
                        u.UserId != id))
                {
                    return Conflict(new
                    {
                        message = "Username already exists."
                    });
                }

                throw;
            }

            return Ok(new
            {
                message = "User updated successfully."
            });
        }


        // PATCH: api/users/1/status
        [HttpPatch("{id:int}/status")]
        public async Task<IActionResult> UpdateUserStatus(
            int id,
            [FromBody] UpdateUserStatusRequest request)
        {
            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.UserId == id);

            if (user == null)
            {
                return NotFound(new
                {
                    message = "User not found."
                });
            }

            if (!request.IsActive.HasValue)
            {
                return BadRequest(new
                {
                    message = "Account status is required."
                });
            }

            var currentUserId = User.FindFirst(
                ClaimTypes.NameIdentifier)?.Value;

            // Prevent Admin from deactivating their own account
            if (currentUserId == id.ToString() &&
                request.IsActive.Value == false)
            {
                return BadRequest(new
                {
                    message = "You cannot deactivate your own account."
                });
            }

            if (user.IsActive != request.IsActive.Value)
            {
                user.IsActive = request.IsActive.Value;

                // Invalidate previously issued JWTs
                user.SecurityVersion++;

                await _context.SaveChangesAsync();
            }

            return Ok(new
            {
                message = user.IsActive
                    ? "User activated successfully."
                    : "User deactivated successfully."
            });
        }


        // PUT: api/users/1/password
        [HttpPut("{id:int}/password")]
        public async Task<IActionResult> ResetPassword(
            int id,
            [FromBody] ResetPasswordRequest request)
        {
            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.UserId == id);

            if (user == null)
            {
                return NotFound(new
                {
                    message = "User not found."
                });
            }

            if (string.IsNullOrWhiteSpace(request.NewPassword))
            {
                return BadRequest(new
                {
                    message = "New password is required."
                });
            }

            // Hash the new password
            user.PasswordHash = _passwordHasher.HashPassword(
                user,
                request.NewPassword);

            // Invalidate existing JWTs
            user.SecurityVersion++;

            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "Password reset successfully."
            });
        }

    }
}
