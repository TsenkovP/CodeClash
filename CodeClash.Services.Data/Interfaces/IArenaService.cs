using CodeClash.Web.ViewModels.Arena;

namespace CodeClash.Services.Data.Interfaces;

public interface IArenaService
{
    Task<IEnumerable<CodingProblemListViewModel>> GetAllProblemsAsync(string? userId);
    Task<CodingProblemSolveViewModel?> GetProblemForSolveAsync(int id, string? userId);
    Task<int> CreateProblemAsync(CodingProblemFormModel model);
    Task<CodeSubmissionHistoryViewModel> EvaluateSubmissionAsync(int problemId, string sourceCode, string userId);
}
