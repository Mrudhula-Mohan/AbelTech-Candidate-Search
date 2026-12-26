namespace CandidateSearch.Api.DTOs;

public class CandidateSearchRequest
{
    public int? MinAge { get; set; }

    public int? MaxAge { get; set; }

    public string? Gender { get; set; }

    public string? Location { get; set; }

    public string? Education { get; set; }

    public DateTime? CreatedFrom { get; set; }

    public DateTime? CreatedTo { get; set; }

    public DateTime? LastLoginFrom { get; set; }

    public DateTime? LastLoginTo { get; set; }

    public int Page { get; set; } = 1;

    public int PageSize { get; set; } = 10;

    public string SortBy { get; set; } = "createdAt";

    public string SortOrder { get; set; } = "desc";
}