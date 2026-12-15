using CodeClash.Data;
using CodeClash.Data.Models;
using CodeClash.Services.Data.Interfaces;
using CodeClash.Web.ViewModels.Teams;
using Microsoft.EntityFrameworkCore;

namespace CodeClash.Services.Data;

public class TeamService : ITeamService
{
    private readonly ApplicationDbContext dbContext;

    public TeamService(ApplicationDbContext dbContext)
    {
        this.dbContext = dbContext;
    }

    public async Task<IEnumerable<TeamAllViewModel>> AllAsync(int? competitionId = null, string? searchTerm = null)
    {
        IQueryable<Team> query = this.dbContext.Teams
            .Include(t => t.Competition)
            .Include(t => t.Members)
            .Include(t => t.ProjectSubmission)
            .AsNoTracking();

        if (competitionId.HasValue)
        {
            query = query.Where(t => t.CompetitionId == competitionId.Value);
        }

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            string term = searchTerm.Trim().ToLower();
            query = query.Where(t =>
                t.Name.ToLower().Contains(term) ||
                t.MentorName.ToLower().Contains(term));
        }

        return await query
            .OrderByDescending(t => t.RegisteredOn)
            .Select(t => new TeamAllViewModel
            {
                Id = t.Id,
                Name = t.Name,
                MentorName = t.MentorName,
                CompetitionTitle = t.Competition.Title,
                MembersCount = t.Members.Count,
                HasSubmission = t.ProjectSubmission != null,
                Score = t.ProjectSubmission != null ? t.ProjectSubmission.Score : null
            })
            .ToListAsync();
    }

    public async Task<TeamDetailsViewModel?> GetDetailsAsync(int id)
    {
        return await this.dbContext.Teams
            .AsNoTracking()
            .Where(t => t.Id == id)
            .Select(t => new TeamDetailsViewModel
            {
                Id = t.Id,
                Name = t.Name,
                MentorName = t.MentorName,
                ContactEmail = t.ContactEmail,
                RegisteredOn = t.RegisteredOn,
                CompetitionId = t.CompetitionId,
                CompetitionTitle = t.Competition.Title,
                MentorUserId = t.MentorUserId,
                SubmissionId = t.ProjectSubmission != null ? t.ProjectSubmission.Id : null,
                ProjectTitle = t.ProjectSubmission != null ? t.ProjectSubmission.ProjectTitle : null,
                Score = t.ProjectSubmission != null ? t.ProjectSubmission.Score : null,
                Members = t.Members.Select(m => new TeamMemberViewModel
                {
                    Id = m.Id,
                    FullName = m.FullName,
                    SchoolOrUniversity = m.SchoolOrUniversity,
                    Grade = m.Grade
                }).ToList()
            })
            .FirstOrDefaultAsync();
    }

    public async Task<int> CreateAsync(TeamFormModel model, string? mentorUserId)
    {
        var team = new Team
        {
            Name = model.Name,
            MentorName = model.MentorName,
            ContactEmail = model.ContactEmail,
            CompetitionId = model.CompetitionId,
            MentorUserId = mentorUserId,
            RegisteredOn = DateTime.UtcNow
        };

        await this.dbContext.Teams.AddAsync(team);
        await this.dbContext.SaveChangesAsync();
        return team.Id;
    }

    public async Task<bool> AddMemberAsync(int teamId, string fullName, string? school, int? grade)
    {
        var team = await this.dbContext.Teams
            .Include(t => t.Competition)
            .Include(t => t.Members)
            .FirstOrDefaultAsync(t => t.Id == teamId);

        if (team == null || team.Members.Count >= team.Competition.MaxTeamMembers)
        {
            return false;
        }

        var member = new TeamMember
        {
            TeamId = teamId,
            FullName = fullName,
            SchoolOrUniversity = school,
            Grade = grade
        };

        await this.dbContext.TeamMembers.AddAsync(member);
        await this.dbContext.SaveChangesAsync();
        return true;
    }

    public async Task<bool> IsUserMentorOfTeamAsync(int teamId, string userId)
    {
        return await this.dbContext.Teams
            .AnyAsync(t => t.Id == teamId && t.MentorUserId == userId);
    }

    public async Task<TeamFormModel?> GetForEditAsync(int id)
    {
        return await this.dbContext.Teams
            .AsNoTracking()
            .Where(t => t.Id == id)
            .Select(t => new TeamFormModel
            {
                Name = t.Name,
                MentorName = t.MentorName,
                ContactEmail = t.ContactEmail,
                CompetitionId = t.CompetitionId
            })
            .FirstOrDefaultAsync();
    }

    public async Task<bool> UpdateAsync(int id, TeamFormModel model)
    {
        var team = await this.dbContext.Teams.FirstOrDefaultAsync(t => t.Id == id);
        if (team == null)
        {
            return false;
        }

        team.Name = model.Name;
        team.MentorName = model.MentorName;
        team.ContactEmail = model.ContactEmail;
        team.CompetitionId = model.CompetitionId;

        await this.dbContext.SaveChangesAsync();
        return true;
    }

    public async Task<bool> ExistsAsync(int id)
    {
        return await this.dbContext.Teams.AnyAsync(t => t.Id == id);
    }
}