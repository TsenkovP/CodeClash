using CodeClash.Web.ViewModels.Teams;

namespace CodeClash.Services.Data.Interfaces;

public interface ITeamService
{
    Task<IEnumerable<TeamAllViewModel>> AllAsync(int? competitionId = null, string? searchTerm = null);
    Task<TeamDetailsViewModel?> GetDetailsAsync(int id);
    Task<int> CreateAsync(TeamFormModel model, string? mentorUserId);
    Task<bool> AddMemberAsync(int teamId, string fullName, string? school, int? grade);
    Task<bool> IsUserMentorOfTeamAsync(int teamId, string userId);
    Task<TeamFormModel?> GetForEditAsync(int id);
    Task<bool> UpdateAsync(int id, TeamFormModel model);
    Task<bool> ExistsAsync(int id);
}