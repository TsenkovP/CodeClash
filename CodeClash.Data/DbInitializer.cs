using CodeClash.Data.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static CodeClash.Common.GeneralApplicationConstants;

namespace CodeClash.Data;

public static class DbInitializer
{
    public static async Task SeedAsync(IServiceProvider serviceProvider)
    {
        var context = serviceProvider.GetRequiredService<ApplicationDbContext>();
        var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = serviceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        // 1. Създаване на ролите (Administrator, Judge, User)
        string[] roles = { AdminRoleName, JudgeRoleName, UserRoleName };
        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }

        // 2. Създаване на администраторски акаунт
        const string adminEmail = "admin@codeclash.bg";
        var adminUser = await userManager.FindByEmailAsync(adminEmail);
        if (adminUser == null)
        {
            adminUser = new ApplicationUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                FirstName = "Администратор",
                LastName = "CodeClash",
                Organization = "ППМГ Бургас",
                EmailConfirmed = true
            };
            await userManager.CreateAsync(adminUser, "Admin123!");
            await userManager.AddToRoleAsync(adminUser, AdminRoleName);
        }

        // 3. Създаване на акаунт за жури
        const string judgeEmail = "judge@codeclash.bg";
        var judgeUser = await userManager.FindByEmailAsync(judgeEmail);
        if (judgeUser == null)
        {
            judgeUser = new ApplicationUser
            {
                UserName = judgeEmail,
                Email = judgeEmail,
                FirstName = "Иван",
                LastName = "Журиев",
                Organization = "Софтуерна комисия",
                EmailConfirmed = true
            };
            await userManager.CreateAsync(judgeUser, "Judge123!");
            await userManager.AddToRoleAsync(judgeUser, JudgeRoleName);
        }

        // 4. Ако вече има състезания в базата, не добавяме повторно
        if (await context.Competitions.AnyAsync())
        {
            return;
        }

        var comp1 = new Competition
        {
            Title = "Национална олимпиада по информационни технологии (НОИТ) – Регионален кръг",
            Description = "Представяне и защита на уеб приложения, софтуерни системи и хардуерни разработки пред жури.",
            EventDate = new DateTime(2026, 12, 15, 9, 0, 0, DateTimeKind.Utc),
            MaxTeamMembers = 2,
            IsOpenForRegistration = true
        };

        var comp2 = new Competition
        {
            Title = "CodeClash Winter Hackathon 2026",
            Description = "24-часово отборно предизвикателство за изграждане на иновативни ASP.NET Core и AI решения.",
            EventDate = new DateTime(2026, 12, 20, 10, 0, 0, DateTimeKind.Utc),
            MaxTeamMembers = 4,
            IsOpenForRegistration = true
        };

        await context.Competitions.AddRangeAsync(comp1, comp2);
        await context.SaveChangesAsync();

        var team1 = new Team
        {
            Name = "ByteBuilders",
            MentorName = "Панайот Ценков",
            ContactEmail = "bytebuilders@school.bg",
            CompetitionId = comp1.Id,
            MentorUserId = adminUser.Id,
            Members = new List<TeamMember>
            {
                new() { FullName = "Петър Костов", SchoolOrUniversity = "ППМГ \"Акад. Никола Обрешков\"", Grade = 11 },
                new() { FullName = "Виктор Тенев", SchoolOrUniversity = "ППМГ \"Акад. Никола Обрешков\"", Grade = 11 }
            }
        };

        await context.Teams.AddAsync(team1);
        await context.SaveChangesAsync();

        var submission1 = new ProjectSubmission
        {
            ProjectTitle = "SmartSchool Hub – Система за училищни събития",
            GitHubUrl = "https://github.com/TsenkovP/CodeClash",
            LiveDemoUrl = "https://codeclash-demo.azurewebsites.net",
            Summary = "Платформа за управление на състезания, екипи и оценяване в реално време.",
            Score = 95.5,
            TeamId = team1.Id
        };

        await context.ProjectSubmissions.AddAsync(submission1);
        await context.SaveChangesAsync();

        var review1 = new JudgeReview
        {
            Points = 95.5,
            Comment = "Отлична многослойна архитектура, чисто разделение на отговорностите и изпипан интерфейс.",
            ProjectSubmissionId = submission1.Id,
            JudgeId = judgeUser.Id
        };

        await context.JudgeReviews.AddAsync(review1);
        await context.SaveChangesAsync();
    }
}