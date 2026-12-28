using CandidateSearch.Api.Data;
using CandidateSearch.Api.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace CandidateSearch.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class CandidatesController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public CandidatesController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet("search")]
    public async Task<IActionResult> Search(
        [FromQuery] CandidateSearchRequest request)
    {
        // Get TenantId from the authenticated user's JWT
var tenantIdClaim = User.FindFirst("TenantId")?.Value;

if (!int.TryParse(tenantIdClaim, out var tenantId))
{
    return Unauthorized(new
    {
        message = "Invalid tenant information."
    });
}

// Get the authenticated user's ID from the JWT
var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

if (!int.TryParse(userIdClaim, out var userId))
{
    return Unauthorized(new
    {
        message = "Invalid user information."
    });
}

// Retrieve the candidate ID associated with the authenticated user
var candidateId = await _context.Users
    .Where(u => u.Id == userId && u.TenantId == tenantId)
    .Select(u => (int?)u.CandidateId)
    .SingleOrDefaultAsync();

if (candidateId == null)
{
    return Unauthorized(new
    {
        message = "User candidate information not found."
    });
}
// Retrieve candidates belonging to the same tenant,
// excluding the currently authenticated user's own candidate record.
var query = _context.Candidates
    .AsNoTracking()
    .Where(c =>
        c.TenantId == tenantId &&
        c.Id != candidateId.Value);
        // Filters will be added here in the next steps.
        // Validate age filters
if (request.MinAge < 0 || request.MaxAge < 0 ||
    request.MinAge > 120 || request.MaxAge > 120)
{
    return BadRequest(new
    {
        message = "Age must be between 0 and 120."
    });
}

if (request.MinAge.HasValue &&
    request.MaxAge.HasValue &&
    request.MinAge > request.MaxAge)
{
    return BadRequest(new
    {
        message = "Minimum age cannot be greater than maximum age."
    });
}

// Apply minimum age filter
var today = DateOnly.FromDateTime(DateTime.UtcNow);

if (request.MinAge.HasValue)
{
    var latestDateOfBirth = today.AddYears(-request.MinAge.Value);

    query = query.Where(c =>
        c.DateOfBirth <= latestDateOfBirth);
}

// Apply maximum age filter
if (request.MaxAge.HasValue)
{
    var earliestDateOfBirth = today.AddYears(-(request.MaxAge.Value + 1));

    query = query.Where(c =>
        c.DateOfBirth > earliestDateOfBirth);
}

// Apply case-insensitive gender filter
if (!string.IsNullOrWhiteSpace(request.Gender))
{
    var gender = request.Gender.Trim();

    query = query.Where(c =>
        EF.Functions.ILike(c.Gender, gender));
}

// Apply case-insensitive location substring filter
if (!string.IsNullOrWhiteSpace(request.Location))
{
    var location = $"%{request.Location.Trim()}%";

    query = query.Where(c =>
        EF.Functions.ILike(c.Location, location));
}

// Apply multi-select education filter
if (!string.IsNullOrWhiteSpace(request.Education))
{
    var educationList = request.Education
        .Split(',', StringSplitOptions.RemoveEmptyEntries)
        .Select(e => e.Trim())
        .Where(e => !string.IsNullOrWhiteSpace(e))
        .ToList();

    if (educationList.Count > 0)
    {
        query = query.Where(c =>
            educationList.Contains(c.Education));
    }
}

// Apply candidate registration date filters
if (request.CreatedFrom.HasValue)
{
    var createdFrom = DateTime.SpecifyKind(
        request.CreatedFrom.Value.Date,
        DateTimeKind.Utc
    );

    query = query.Where(c => c.CreatedAt >= createdFrom);
}

if (request.CreatedTo.HasValue)
{
    var createdTo = DateTime.SpecifyKind(
        request.CreatedTo.Value.Date.AddDays(1),
        DateTimeKind.Utc
    );

    query = query.Where(c => c.CreatedAt < createdTo);
}

// Apply last login date filters
if (request.LastLoginFrom.HasValue)
{
    var lastLoginFrom = DateTime.SpecifyKind(
        request.LastLoginFrom.Value.Date,
        DateTimeKind.Utc
    );

    query = query.Where(c =>
        c.LastLoginAt.HasValue &&
        c.LastLoginAt.Value >= lastLoginFrom);
}

if (request.LastLoginTo.HasValue)
{
    var lastLoginTo = DateTime.SpecifyKind(
        request.LastLoginTo.Value.Date.AddDays(1),
        DateTimeKind.Utc
    );

    query = query.Where(c =>
        c.LastLoginAt.HasValue &&
        c.LastLoginAt.Value < lastLoginTo);
}

// Validate pagination parameters
if (request.Page < 1)
{
    return BadRequest(new
    {
        message = "Page must be greater than or equal to 1."
    });
}

if (request.PageSize < 1 || request.PageSize > 100)
{
    return BadRequest(new
    {
        message = "Page size must be between 1 and 100."
    });
}

// Get total number of matching candidates before pagination
var totalRecords = await query.CountAsync();

// Calculate records to skip
var skip = (request.Page - 1) * request.PageSize;
       
       // Validate sorting parameters
var sortBy = request.SortBy.Trim().ToLowerInvariant();
var sortOrder = request.SortOrder.Trim().ToLowerInvariant();

if (sortBy != "createdat" &&
    sortBy != "lastloginat" &&
    sortBy != "age")
{
    return BadRequest(new
    {
        message = "Invalid sort field. Use createdAt, lastLoginAt or age."
    });
}

if (sortOrder != "asc" && sortOrder != "desc")
{
    return BadRequest(new
    {
        message = "Invalid sort order. Use asc or desc."
    });
}

// Apply sorting
query = sortBy switch
{
    "createdat" => sortOrder == "asc"
        ? query.OrderBy(c => c.CreatedAt)
        : query.OrderByDescending(c => c.CreatedAt),

    "lastloginat" => sortOrder == "asc"
        ? query.OrderBy(c => c.LastLoginAt)
        : query.OrderByDescending(c => c.LastLoginAt),

    "age" => sortOrder == "asc"
        ? query.OrderByDescending(c => c.DateOfBirth)
        : query.OrderBy(c => c.DateOfBirth),

    _ => query.OrderByDescending(c => c.CreatedAt)
};

// Apply pagination
var candidates = await query
    .Skip(skip)
    .Take(request.PageSize)
    .Select(c => new
    {
        c.Id,
        c.FullName,
        c.DateOfBirth,
        c.Gender,
        c.Location,
        c.Education,
        c.CreatedAt,
        c.LastLoginAt
    })
    .ToListAsync();
       
       return Ok(new
{
    tenantId,

    pagination = new
    {
        currentPage = request.Page,
        pageSize = request.PageSize,
        totalRecords,
        totalPages = (int)Math.Ceiling(
            (double)totalRecords / request.PageSize
        )
    },

    candidates
});
    }
}