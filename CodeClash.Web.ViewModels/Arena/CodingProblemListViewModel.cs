using CodeClash.Common.Enums;

namespace CodeClash.Web.ViewModels.Arena;

public class CodingProblemListViewModel
{
    public int Id { get; set; }
    public string Title { get; set; } = null!;
    public ProblemLanguage Language { get; set; }
    public int MaxPoints { get; set; }
    public string? CompetitionTitle { get; set; }
    public int BestUserPoints { get; set; }
    public bool IsSolved { get; set; }
    public bool IsPublished { get; set; } = true;
}
