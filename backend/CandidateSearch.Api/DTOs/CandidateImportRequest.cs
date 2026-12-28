using System.ComponentModel.DataAnnotations;

namespace CandidateSearch.Api.DTOs;

public class CandidateImportRequest
{
    [Required]
    [MinLength(1)]
    [MaxLength(5000)]
    public List<CandidateImportItem> Candidates { get; set; } = new();
}

public class CandidateImportItem
{
    [Required]
    [MaxLength(150)]
    public string FullName { get; set; } = string.Empty;

    [Required]
    public DateOnly DateOfBirth { get; set; }

    [Required]
    [MaxLength(30)]
    public string Gender { get; set; } = string.Empty;

    [Required]
    [MaxLength(150)]
    public string Location { get; set; } = string.Empty;

    [Required]
    [MaxLength(150)]
    public string Education { get; set; } = string.Empty;
}