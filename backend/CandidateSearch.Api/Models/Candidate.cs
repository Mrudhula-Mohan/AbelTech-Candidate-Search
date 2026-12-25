namespace CandidateSearch.Api.Models;

public class Candidate
{
    public int Id { get; set; }

    public int TenantId { get; set; }

    public string FullName { get; set; } = string.Empty;

    public DateOnly DateOfBirth { get; set; }

    public string Gender { get; set; } = string.Empty;

    public string Location { get; set; } = string.Empty;

    public string Education { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? LastLoginAt { get; set; }

    public Tenant Tenant { get; set; } = null!;

    public User? User { get; set; }
}