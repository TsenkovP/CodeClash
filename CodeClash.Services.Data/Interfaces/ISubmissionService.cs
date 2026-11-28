using CodeClash.Web.ViewModels.Submissions;

namespace CodeClash.Services.Data.Interfaces;

public interface ISubmissionService
{
    Task<int> SubmitProjectAsync(SubmissionFormModel model);
    Task<SubmissionDetailsViewModel?> GetDetailsAsync(int id);
    Task<bool> AddJudgeReviewAsync(ReviewFormModel model, string judgeId);
    Task<bool> HasTeamSubmittedAsync(int teamId);
}