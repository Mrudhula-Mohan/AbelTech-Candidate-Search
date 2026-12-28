using CandidateSearch.Api.Data;
using CandidateSearch.Api.DTOs;
using CandidateSearch.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace CandidateSearch.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly IPasswordHasher<User> _passwordHasher;
    private readonly IConfiguration _configuration;

    public AuthController(
        ApplicationDbContext context,
        IPasswordHasher<User> passwordHasher,
        IConfiguration configuration)
    {
        _context = context;
        _passwordHasher = passwordHasher;
        _configuration = configuration;
    }

    // REGISTER
    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterRequest request)
    {
        // Check password strength
        if (request.Password.Length < 8 ||
            !request.Password.Any(char.IsUpper) ||
            !request.Password.Any(char.IsLower) ||
            !request.Password.Any(char.IsDigit))
        {
            return BadRequest(new
            {
                message = "Password must contain at least 8 characters, including uppercase, lowercase and a number."
            });
        }

        // Validate date of birth
        if (request.DateOfBirth == default ||
            request.DateOfBirth >= DateOnly.FromDateTime(DateTime.UtcNow))
        {
            return BadRequest(new
            {
                message = "Please provide a valid date of birth."
            });
        }

        // Normalize email
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();

        // Check whether email already exists
        var existingUser = await _context.Users
            .AnyAsync(u => u.Email == normalizedEmail);

        if (existingUser)
        {
            return Conflict(new
            {
                message = "An account with this email already exists."
            });
        }

        // Validate invitation code
        var invitationCode = request.InvitationCode.Trim();

        var invitationCodeHash = Convert.ToHexString(
            SHA256.HashData(Encoding.UTF8.GetBytes(invitationCode))
        );

        var tenant = await _context.Tenants
            .FirstOrDefaultAsync(t =>
                t.InvitationCodeHash == invitationCodeHash);

        if (tenant == null)
        {
            return BadRequest(new
            {
                message = "Invalid invitation code."
            });
        }

        // Create candidate profile
        var candidate = new Candidate
        {
            TenantId = tenant.Id,
            FullName = request.FullName,
            DateOfBirth = request.DateOfBirth,
            Gender = request.Gender,
            Location = request.Location,
            Education = request.Education,
            CreatedAt = DateTime.UtcNow
        };

        // Create user account
        var user = new User
        {
            Email = normalizedEmail,
            TenantId = tenant.Id,
            Candidate = candidate,
            CreatedAt = DateTime.UtcNow
        };

        // Hash password
        user.PasswordHash = _passwordHasher.HashPassword(
            user,
            request.Password
        );

        // Save records
        _context.Users.Add(user);

        await _context.SaveChangesAsync();

        return Created("/api/auth/register", new
        {
            message = "Registration successful.",
            userId = user.Id,
            candidateId = candidate.Id,
            tenantId = tenant.Id
        });
    }

    // LOGIN
    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        // Find user by email
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();

        var user = await _context.Users
            .Include(u => u.Candidate)
            .FirstOrDefaultAsync(u => u.Email == normalizedEmail);

        // Generic error if user does not exist
        if (user == null)
        {
            return Unauthorized(new
            {
                message = "Invalid email or password."
            });
        }

        // Verify password
        var passwordResult = _passwordHasher.VerifyHashedPassword(
            user,
            user.PasswordHash,
            request.Password
        );

        if (passwordResult == PasswordVerificationResult.Failed)
        {
            return Unauthorized(new
            {
                message = "Invalid email or password."
            });
        }

        // Update last login time
        var loginTime = DateTime.UtcNow;

        if (user.Candidate != null)
        {
            user.Candidate.LastLoginAt = loginTime;
        }

        await _context.SaveChangesAsync();

        // Read JWT configuration
        var jwtKey = _configuration["Jwt:Key"]!;
        var jwtIssuer = _configuration["Jwt:Issuer"]!;
        var jwtAudience = _configuration["Jwt:Audience"]!;

        var expiryMinutes = Convert.ToDouble(
            _configuration["Jwt:ExpiryMinutes"] ?? "60"
        );

        // Create JWT claims
        var claims = new[]
        {
            new Claim(
                ClaimTypes.NameIdentifier,
                user.Id.ToString()
            ),

            new Claim(
                ClaimTypes.Email,
                user.Email
            ),

            new Claim(
                "TenantId",
                user.TenantId.ToString()
            )
        };

        // Create signing credentials
        var key = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(jwtKey)
        );

        var credentials = new SigningCredentials(
            key,
            SecurityAlgorithms.HmacSha256
        );

        // Generate JWT
        var token = new JwtSecurityToken(
            issuer: jwtIssuer,
            audience: jwtAudience,
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(expiryMinutes),
            signingCredentials: credentials
        );

        var tokenString =
            new JwtSecurityTokenHandler().WriteToken(token);

        return Ok(new
        {
            message = "Login successful.",
            token = tokenString,
            expiresIn = expiryMinutes * 60,

            user = new
            {
                id = user.Id,
                email = user.Email,
                tenantId = user.TenantId
            }
        });
    }
}