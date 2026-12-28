using CandidateSearch.Api.Data;
using CandidateSearch.Api.DTOs;
using CandidateSearch.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CandidateSearch.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class CandidateImportsController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public CandidateImportsController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpPost]
    public async Task<IActionResult> ImportCandidates(
        [FromBody] CandidateImportRequest request,
        CancellationToken cancellationToken)
    {
        // Get tenant ID from the authenticated user's JWT.
        var tenantIdValue = User.FindFirst("TenantId")?.Value;

        if (!int.TryParse(tenantIdValue, out var tenantId))
        {
            return Unauthorized(new
            {
                message = "Invalid tenant information."
            });
        }

        // Validate candidate details.
        if (request.Candidates.Any(c =>
            string.IsNullOrWhiteSpace(c.FullName) ||
            string.IsNullOrWhiteSpace(c.Gender) ||
            string.IsNullOrWhiteSpace(c.Location) ||
            string.IsNullOrWhiteSpace(c.Education) ||
            c.DateOfBirth >= DateOnly.FromDateTime(DateTime.UtcNow)))
        {
            return BadRequest(new
            {
                message = "One or more candidate records contain invalid details."
            });
        }

        // Assign every imported candidate to the authenticated tenant.
        var candidates = request.Candidates.Select(item => new Candidate
        {
            TenantId = tenantId,
            FullName = item.FullName.Trim(),
            DateOfBirth = item.DateOfBirth,
            Gender = item.Gender.Trim(),
            Location = item.Location.Trim(),
            Education = item.Education.Trim(),
            CreatedAt = DateTime.UtcNow,
            LastLoginAt = null
        }).ToList();

        // Save the complete batch.
        await _context.Candidates.AddRangeAsync(
            candidates,
            cancellationToken);

        await _context.SaveChangesAsync(cancellationToken);

        return Ok(new
        {
            message = "Candidates imported successfully.",
            tenantId,
            importedCount = candidates.Count
        });
    }
}