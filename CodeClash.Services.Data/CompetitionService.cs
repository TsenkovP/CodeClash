using CodeClash.Data;
using CodeClash.Data.Models;
using CodeClash.Services.Data.Interfaces;
using CodeClash.Web.ViewModels.Competitions;
using Microsoft.EntityFrameworkCore;

namespace CodeClash.Services.Data;

public class CompetitionService : ICompetitionService
{
    private readonly ApplicationDbContext dbContext;

    public CompetitionService(ApplicationDbContext dbContext)
    {
        this.dbContext = dbContext;
    }

    public async Task<CompetitionsQueryModel> AllAsync(
        string? searchTerm = null,
        bool onlyOpen = false,
        int currentPage = 1,
        int itemsPerPage = 6)
    {
        IQueryable<Competition> query = this.dbContext.Competitions
            .Include(c => c.Teams)
            .AsNoTracking();

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            string normalizedSearch = searchTerm.Trim().ToLower();
            query = query.Where(c =>
                c.Title.ToLower().Contains(normalizedSearch) ||
                (c.Description != null && c.Description.ToLower().Contains(normalizedSearch)));
        }

        if (onlyOpen)
        {
            query = query.Where(c => c.IsOpenForRegistration);
        }

        int totalCount = await query.CountAsync();
        int totalPages = (int)Math.Ceiling(totalCount / (double)itemsPerPage);
        if (currentPage < 1) currentPage = 1;
        if (totalPages > 0 && currentPage > totalPages) currentPage = totalPages;

        var competitions = await query
            .OrderBy(c => c.EventDate)
            .Skip((currentPage - 1) * itemsPerPage)
            .Take(itemsPerPage)
            .Select(c => new CompetitionAllViewModel
            {
                Id = c.Id,
                Title = c.Title,
                Description = c.Description,
                EventDate = c.EventDate,
                MaxTeamMembers = c.MaxTeamMembers,
                IsOpenForRegistration = c.IsOpenForRegistration,
                RegisteredTeamsCount = c.Teams.Count
            })
            .ToListAsync();

        return new CompetitionsQueryModel
        {
            SearchTerm = searchTerm,
            OnlyOpen = onlyOpen,
            CurrentPage = currentPage,
            TotalPages = totalPages,
            TotalCompetitions = totalCount,
            Competitions = competitions
        };
    }

    public async Task<CompetitionAllViewModel?> GetByIdAsync(int id)
    {
        return await this.dbContext.Competitions
            .AsNoTracking()
            .Where(c => c.Id == id)
            .Select(c => new CompetitionAllViewModel
            {
                Id = c.Id,
                Title = c.Title,
                Description = c.Description,
                EventDate = c.EventDate,
                MaxTeamMembers = c.MaxTeamMembers,
                IsOpenForRegistration = c.IsOpenForRegistration,
                RegisteredTeamsCount = c.Teams.Count
            })
            .FirstOrDefaultAsync();
    }

    public async Task<int> CreateAsync(CompetitionFormModel model)
    {
        var competition = new Competition
        {
            Title = model.Title,
            Description = model.Description,
            EventDate = model.EventDate,
            EndDate = model.EndDate,
            MaxTeamMembers = model.MaxTeamMembers,
            IsOpenForRegistration = model.IsOpenForRegistration
        };

        await this.dbContext.Competitions.AddAsync(competition);
        await this.dbContext.SaveChangesAsync();

        return competition.Id;
    }

    public async Task<CompetitionFormModel?> GetForEditAsync(int id)
    {
        return await this.dbContext.Competitions
            .AsNoTracking()
            .Where(c => c.Id == id)
            .Select(c => new CompetitionFormModel
            {
                Title = c.Title,
                Description = c.Description,
                EventDate = c.EventDate,
                EndDate = c.EndDate,
                MaxTeamMembers = c.MaxTeamMembers,
                IsOpenForRegistration = c.IsOpenForRegistration
            })
            .FirstOrDefaultAsync();
    }

    public async Task<bool> EditAsync(int id, CompetitionFormModel model)
    {
        var competition = await this.dbContext.Competitions.FindAsync(id);
        if (competition == null)
        {
            return false;
        }

        competition.Title = model.Title;
        competition.Description = model.Description;
        competition.EventDate = model.EventDate;
        competition.EndDate = model.EndDate;
        competition.MaxTeamMembers = model.MaxTeamMembers;
        competition.IsOpenForRegistration = model.IsOpenForRegistration;

        await this.dbContext.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var competition = await this.dbContext.Competitions.FindAsync(id);
        if (competition == null)
        {
            return false;
        }

        this.dbContext.Competitions.Remove(competition);
        await this.dbContext.SaveChangesAsync();
        return true;
    }

    public async Task<bool> ExistsAsync(int id)
    {
        return await this.dbContext.Competitions.AnyAsync(c => c.Id == id);
    }
}