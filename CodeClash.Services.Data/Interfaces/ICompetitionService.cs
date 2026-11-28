using CodeClash.Web.ViewModels.Competitions;

namespace CodeClash.Services.Data.Interfaces;

public interface ICompetitionService
{
    Task<CompetitionsQueryModel> AllAsync(string? searchTerm = null, bool onlyOpen = false, int currentPage = 1, int itemsPerPage = 6);
    Task<CompetitionAllViewModel?> GetByIdAsync(int id);
    Task<int> CreateAsync(CompetitionFormModel model);
    Task<CompetitionFormModel?> GetForEditAsync(int id);
    Task<bool> EditAsync(int id, CompetitionFormModel model);
    Task<bool> DeleteAsync(int id);
    Task<bool> ExistsAsync(int id);
}