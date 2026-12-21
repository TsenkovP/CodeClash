using CodeClash.Common.Enums;
using CodeClash.Web.ViewModels.SmartTest;

namespace CodeClash.Web.ViewModels.Profile;

public class MyResultsViewModel
{
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Organization { get; set; }

    public int TotalArenaSubmissions { get; set; }
    public int AcceptedArenaSubmissions { get; set; }
    public int TotalArenaPoints { get; set; }

    public List<MyArenaSubmissionItem> ArenaSubmissions { get; set; } = new();
    public List<SmartTestResultViewModel> TestResults { get; set; } = new();
    public List<MyTeamItem> Teams { get; set; } = new();
}

public class MyArenaSubmissionItem
{
    public int Id { get; set; }
    public int ProblemId { get; set; }
    public string ProblemTitle { get; set; } = string.Empty;
    public string Language { get; set; } = string.Empty;
    public SubmissionStatus Status { get; set; }
    public int EarnedPoints { get; set; }
    public int MaxPoints { get; set; }
    public int PassedTests { get; set; }
    public int TotalTests { get; set; }
    public DateTime SubmittedOn { get; set; }
}

public class MyTeamItem
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string CompetitionTitle { get; set; } = string.Empty;
    public double? Score { get; set; }
}
