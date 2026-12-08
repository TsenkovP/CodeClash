using CodeClash.Web.ViewModels.Arena;

namespace CodeClash.Services.Data.Interfaces;

public interface IArenaService
{
    Task<IEnumerable<CodingProblemListViewModel>> GetAllProblemsAsync(string? userId, bool includeHidden = false);
    Task<CodingProblemSolveViewModel?> GetProblemForSolveAsync(int id, string? userId, bool includeHidden = false);
    Task<int> CreateProblemAsync(CodingProblemFormModel model);
    Task<CodeSubmissionHistoryViewModel> EvaluateSubmissionAsync(int problemId, string sourceCode, string userId);
    Task<bool> ToggleProblemVisibilityAsync(int id);
    Task<bool> DeleteProblemAsync(int id);
    Task<int> SetProblemsVisibilityBulkAsync(IEnumerable<int> ids, bool isPublished);
    Task<int> DeleteProblemsBulkAsync(IEnumerable<int> ids);
}
