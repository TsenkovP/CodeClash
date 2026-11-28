namespace CodeClash.Web.ViewModels.Teams;

public class TeamMemberViewModel
{
    public int Id { get; set; }
    public string FullName { get; set; } = null!;
    public string? SchoolOrUniversity { get; set; }
    public int? Grade { get; set; }
}

public class TeamDetailsViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = null!;
    public string MentorName { get; set; } = null!;
    public string ContactEmail { get; set; } = null!;
    public DateTime RegisteredOn { get; set; }
    public int CompetitionId { get; set; }
    public string CompetitionTitle { get; set; } = null!;
    public string? MentorUserId { get; set; }
    public IEnumerable<TeamMemberViewModel> Members { get; set; } = new List<TeamMemberViewModel>();
    public int? SubmissionId { get; set; }
    public string? ProjectTitle { get; set; }
    public double? Score { get; set; }
}