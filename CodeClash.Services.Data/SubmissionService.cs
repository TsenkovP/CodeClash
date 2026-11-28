using CodeClash.Data;
using CodeClash.Data.Models;
using CodeClash.Services.Data.Interfaces;
using CodeClash.Web.ViewModels.Submissions;
using Microsoft.EntityFrameworkCore;

namespace CodeClash.Services.Data;

public class SubmissionService : ISubmissionService
{
    private readonly ApplicationDbContext dbContext;

    public SubmissionService(ApplicationDbContext dbContext)
    {
        this.dbContext = dbContext;
    }

    public async Task<int> SubmitProjectAsync(SubmissionFormModel model)
    {
        var existing = await this.dbContext.ProjectSubmissions
            .FirstOrDefaultAsync(ps => ps.TeamId == model.TeamId);

        if (existing != null)
        {
            existing.ProjectTitle = model.ProjectTitle;
            existing.GitHubUrl = model.GitHubUrl;
            existing.LiveDemoUrl = model.LiveDemoUrl;
            existing.Summary = model.Summary;
            existing.SubmittedOn = DateTime.UtcNow;

            await this.dbContext.SaveChangesAsync();
            return existing.Id;
        }

        var submission = new ProjectSubmission
        {
            ProjectTitle = model.ProjectTitle,
            GitHubUrl = model.GitHubUrl,
            LiveDemoUrl = model.LiveDemoUrl,
            Summary = model.Summary,
            TeamId = model.TeamId,
            SubmittedOn = DateTime.UtcNow
        };

        await this.dbContext.ProjectSubmissions.AddAsync(submission);
        await this.dbContext.SaveChangesAsync();
        return submission.Id;
    }

    public async Task<SubmissionDetailsViewModel?> GetDetailsAsync(int id)
    {
        return await this.dbContext.ProjectSubmissions
            .AsNoTracking()
            .Where(ps => ps.Id == id)
            .Select(ps => new SubmissionDetailsViewModel
            {
                Id = ps.Id,
                ProjectTitle = ps.ProjectTitle,
                GitHubUrl = ps.GitHubUrl,
                LiveDemoUrl = ps.LiveDemoUrl,
                Summary = ps.Summary,
                SubmittedOn = ps.SubmittedOn,
                Score = ps.Score,
                TeamName = ps.Team.Name,
                CompetitionTitle = ps.Team.Competition.Title,
                Reviews = ps.Reviews
                    .OrderByDescending(r => r.ReviewedOn)
                    .Select(r => new JudgeReviewViewModel
                    {
                        JudgeName = $"{r.Judge.FirstName} {r.Judge.LastName}",
                        Points = r.Points,
                        Comment = r.Comment,
                        ReviewedOn = r.ReviewedOn
                    })
                    .ToList()
            })
            .FirstOrDefaultAsync();
    }

    public async Task<bool> AddJudgeReviewAsync(ReviewFormModel model, string judgeId)
    {
        var submission = await this.dbContext.ProjectSubmissions
            .Include(ps => ps.Reviews)
            .FirstOrDefaultAsync(ps => ps.Id == model.ProjectSubmissionId);

        if (submission == null)
        {
            return false;
        }

        var review = new JudgeReview
        {
            ProjectSubmissionId = model.ProjectSubmissionId,
            JudgeId = judgeId,
            Points = model.Points,
            Comment = model.Comment,
            ReviewedOn = DateTime.UtcNow
        };

        await this.dbContext.JudgeReviews.AddAsync(review);
        await this.dbContext.SaveChangesAsync();

        // Преизчисляваме средната оценка на проекта от всички рецензии на журито
        double averageScore = await this.dbContext.JudgeReviews
            .Where(r => r.ProjectSubmissionId == model.ProjectSubmissionId)
            .AverageAsync(r => r.Points);

        submission.Score = Math.Round(averageScore, 2);
        await this.dbContext.SaveChangesAsync();

        return true;
    }

    public async Task<bool> HasTeamSubmittedAsync(int teamId)
    {
        return await this.dbContext.ProjectSubmissions.AnyAsync(ps => ps.TeamId == teamId);
    }
}