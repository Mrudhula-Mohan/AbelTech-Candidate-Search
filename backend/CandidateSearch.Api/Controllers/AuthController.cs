using CandidateSearch.Api.Data;
using CandidateSearch.Api.DTOs;
using CandidateSearch.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace CandidateSearch.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly IPasswordHasher<User> _passwordHasher;

    public AuthController(
        ApplicationDbContext context,
        IPasswordHasher<User> passwordHasher,
        IConfiguration configuration)
    {
        _context = context;
        _passwordHasher = passwordHasher;
        _configuration = configuration;
    }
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

    // Check whether email already exists
    var existingUser = await _context.Users
        .AnyAsync(u => u.Email == request.Email);

    if (existingUser)
    {
        return Conflict(new
        {
            message = "An account with this email already exists."
        });
    }

    // Verify that the tenant exists
    var tenantExists = await _context.Tenants
        .AnyAsync(t => t.Id == request.TenantId);

    if (!tenantExists)
    {
        return BadRequest(new
        {
            message = "Invalid tenant ID."
        });
    }

    // Create candidate profile
    var candidate = new Candidate
    {
        TenantId = request.TenantId,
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
        Email = request.Email.Trim().ToLowerInvariant(),
        TenantId = request.TenantId,
        Candidate = candidate,
        CreatedAt = DateTime.UtcNow
    };

    // Hash the password
    user.PasswordHash = _passwordHasher.HashPassword(
        user,
        request.Password
    );

    // Save both records
    _context.Users.Add(user);

    await _context.SaveChangesAsync();

    return Created("/api/auth/register", new
    {
        message = "Registration successful.",
        userId = user.Id,
        candidateId = candidate.Id
    });
}
[HttpPost("login")]
public async Task<IActionResult> Login(LoginRequest request)
{
    // Find the user by email
    var normalizedEmail = request.Email.Trim().ToLowerInvariant();

    var user = await _context.Users
        .Include(u => u.Candidate)
        .FirstOrDefaultAsync(u => u.Email == normalizedEmail);

    // Return generic error if user does not exist
    if (user == null)
    {
        return Unauthorized(new
        {
            message = "Invalid email or password."
        });
    }

    // Verify the password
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

    // Create user claims
    var claims = new[]
    {
        new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
        new Claim(ClaimTypes.Email, user.Email),
        new Claim("TenantId", user.TenantId.ToString())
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

    var tokenString = new JwtSecurityTokenHandler().WriteToken(token);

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

private readonly IConfiguration _configuration;
}