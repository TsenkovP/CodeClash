namespace CodeClash.Web.ViewModels.Competitions;

public class CompetitionAllViewModel
{
    public int Id { get; set; }
    public string Title { get; set; } = null!;
    public string? Description { get; set; }
    public DateTime EventDate { get; set; }
    public int MaxTeamMembers { get; set; }
    public bool IsOpenForRegistration { get; set; }
    public int RegisteredTeamsCount { get; set; }
}

public class CompetitionsQueryModel
{
    public string? SearchTerm { get; set; }
    public bool OnlyOpen { get; set; }
    public int CurrentPage { get; set; } = 1;
    public int TotalPages { get; set; }
    public int TotalCompetitions { get; set; }
    public IEnumerable<CompetitionAllViewModel> Competitions { get; set; } = new List<CompetitionAllViewModel>();
}