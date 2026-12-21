using CodeClash.Data.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace CodeClash.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }
    public DbSet<CodingProblem> CodingProblems { get; set; } = null!;
    public DbSet<ProblemTestCase> ProblemTestCases { get; set; } = null!;
    public DbSet<CodeSubmission> CodeSubmissions { get; set; } = null!;

    public DbSet<Competition> Competitions { get; set; } = null!;
    public DbSet<Team> Teams { get; set; } = null!;
    public DbSet<TeamMember> TeamMembers { get; set; } = null!;
    public DbSet<ProjectSubmission> ProjectSubmissions { get; set; } = null!;
    public DbSet<JudgeReview> JudgeReviews { get; set; } = null!;
    public DbSet<SmartTest> SmartTests { get; set; } = null!;
    public DbSet<SmartQuestion> SmartQuestions { get; set; } = null!;
    public DbSet<SmartTestAttempt> SmartTestAttempts { get; set; } = null!;
    public DbSet<SmartQuestionAnswer> SmartQuestionAnswers { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        

        // Връзка 1:1 между Team и ProjectSubmission
        builder.Entity<Team>()
            .HasOne(t => t.ProjectSubmission)
            .WithOne(ps => ps.Team)
            .HasForeignKey<ProjectSubmission>(ps => ps.TeamId)
            .OnDelete(DeleteBehavior.Cascade);

        // Забрана на множествено каскадно изтриване (Multiple Cascade Paths) в SQL Server
        builder.Entity<JudgeReview>()
            .HasOne(jr => jr.ProjectSubmission)
            .WithMany(ps => ps.Reviews)
            .HasForeignKey(jr => jr.ProjectSubmissionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<JudgeReview>()
            .HasOne(jr => jr.Judge)
            .WithMany(u => u.Reviews)
            .HasForeignKey(jr => jr.JudgeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Team>()
            .HasOne(t => t.MentorUser)
            .WithMany(u => u.ManagedTeams)
            .HasForeignKey(t => t.MentorUserId)
            .OnDelete(DeleteBehavior.SetNull);
        
        builder.Entity<CodeSubmission>()
            .HasOne(s => s.User)
            .WithMany()
            .HasForeignKey(s => s.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<SmartQuestion>()
            .HasOne(q => q.SmartTest)
            .WithMany(t => t.Questions)
            .HasForeignKey(q => q.SmartTestId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<SmartTestAttempt>()
            .HasOne(a => a.SmartTest)
            .WithMany(t => t.Attempts)
            .HasForeignKey(a => a.SmartTestId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<SmartQuestionAnswer>()
            .HasOne(a => a.SmartTestAttempt)
            .WithMany(att => att.Answers)
            .HasForeignKey(a => a.SmartTestAttemptId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}