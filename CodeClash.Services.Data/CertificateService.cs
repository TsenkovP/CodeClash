using CodeClash.Data;
using CodeClash.Services.Data.Interfaces;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace CodeClash.Services.Data;

public class CertificateService : ICertificateService
{
    private readonly ApplicationDbContext dbContext;
    private readonly ILeaderboardService leaderboardService;

    static CertificateService()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public CertificateService(
        ApplicationDbContext dbContext,
        ILeaderboardService leaderboardService)
    {
        this.dbContext = dbContext;
        this.leaderboardService = leaderboardService;
    }

    public async Task<(byte[] Content, string FileName)?> GenerateTeamCertificatesPdfAsync(int teamId)
    {
        var team = await this.dbContext.Teams
            .AsNoTracking()
            .Include(t => t.Competition)
            .Include(t => t.ProjectSubmission)
            .Include(t => t.Members)
            .FirstOrDefaultAsync(t => t.Id == teamId);

        if (team == null)
        {
            return null;
        }

        var leaderboard = (await this.leaderboardService.GetLeaderboardAsync(team.CompetitionId)).ToList();
        var entry = leaderboard.FirstOrDefault(e => e.TeamId == teamId);

        int? rank = entry?.Rank;
        double? score = entry?.Score ?? team.ProjectSubmission?.Score;
        string projectTitle = team.ProjectSubmission?.ProjectTitle ?? "Състезателен проект";
        string competitionTitle = team.Competition.Title;
        string verificationCode = $"CC-{team.CompetitionId:D2}-{team.Id:D4}";
        string issueDate = DateTime.Now.ToString("dd.MM.yyyy г.");

        var members = team.Members.OrderBy(m => m.Id).ToList();
        string membersSummary = members.Any()
            ? string.Join(", ", members.Select(m => m.FullName))
            : "Няма вписани индивидуални участници";

        byte[] pdfBytes = Document.Create(container =>
        {
            RenderCertificatePage(
                container: container,
                recipientTitle: $"Отбор „{team.Name}“",
                recipientSubtitle: $"Участници: {membersSummary}",
                competitionTitle: competitionTitle,
                projectTitle: projectTitle,
                rank: rank,
                score: score,
                mentorName: team.MentorName,
                issueDate: issueDate,
                verificationCode: verificationCode);

            foreach (var member in members)
            {
                var details = new List<string> { $"Отбор „{team.Name}“" };
                if (!string.IsNullOrWhiteSpace(member.SchoolOrUniversity))
                {
                    details.Add(member.SchoolOrUniversity);
                }
                if (member.Grade.HasValue)
                {
                    details.Add($"{member.Grade}. клас");
                }

                RenderCertificatePage(
                    container: container,
                    recipientTitle: member.FullName,
                    recipientSubtitle: string.Join("  •  ", details),
                    competitionTitle: competitionTitle,
                    projectTitle: projectTitle,
                    rank: rank,
                    score: score,
                    mentorName: team.MentorName,
                    issueDate: issueDate,
                    verificationCode: $"{verificationCode}-M{member.Id}");
            }
        }).GeneratePdf();

        string safeTeamName = string.Concat(team.Name.Select(ch => char.IsLetterOrDigit(ch) ? ch : '_'));
        string fileName = $"CodeClash_Gramota_{safeTeamName}_{DateTime.Now:yyyyMMdd}.pdf";

        return (pdfBytes, fileName);
    }


    public async Task<CertificateVerificationResult?> VerifyCertificateAsync(string code)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return null;
        }

        string normalized = code.Trim().ToUpperInvariant();
        var parts = normalized.Split("-", StringSplitOptions.RemoveEmptyEntries);

        // Очакван формат: CC-{CompetitionId}-{TeamId} или CC-{CompetitionId}-{TeamId}-M{MemberId}
        if (parts.Length < 3 || parts[0] != "CC"
            || !int.TryParse(parts[1], out int competitionId)
            || !int.TryParse(parts[2], out int teamId))
        {
            return null;
        }

        int? memberId = null;
        if (parts.Length == 4 && parts[3].StartsWith("M") && int.TryParse(parts[3][1..], out int parsedMemberId))
        {
            memberId = parsedMemberId;
        }
        else if (parts.Length > 3)
        {
            return null;
        }

        var team = await this.dbContext.Teams
            .AsNoTracking()
            .Include(t => t.Competition)
            .Include(t => t.ProjectSubmission)
            .Include(t => t.Members)
            .FirstOrDefaultAsync(t => t.Id == teamId && t.CompetitionId == competitionId);

        if (team == null)
        {
            return null;
        }

        var leaderboard = (await this.leaderboardService.GetLeaderboardAsync(team.CompetitionId)).ToList();
        var entry = leaderboard.FirstOrDefault(e => e.TeamId == teamId);

        string recipientName = $"Отбор „{team.Name}“";
        string certificateType = "Отборна грамота";

        if (memberId.HasValue)
        {
            var member = team.Members.FirstOrDefault(m => m.Id == memberId.Value);
            if (member == null)
            {
                return null;
            }
            recipientName = member.FullName;
            certificateType = "Индивидуална грамота";
        }

        return new CertificateVerificationResult
        {
            IsValid = true,
            Code = normalized,
            RecipientName = recipientName,
            CertificateType = certificateType,
            TeamName = team.Name,
            CompetitionTitle = team.Competition.Title,
            ProjectTitle = team.ProjectSubmission?.ProjectTitle ?? "Състезателен проект",
            Rank = entry?.Rank,
            Score = entry?.Score ?? team.ProjectSubmission?.Score,
            MentorName = team.MentorName
        };
    }

    private static void RenderCertificatePage(
        IDocumentContainer container,
        string recipientTitle,
        string recipientSubtitle,
        string competitionTitle,
        string projectTitle,
        int? rank,
        double? score,
        string mentorName,
        string issueDate,
        string verificationCode)
    {
        string awardHeading = rank switch
        {
            1 => "ГРАМОТА ЗА ПЪРВО МЯСТО",
            2 => "ГРАМОТА ЗА ВТОРО МЯСТО",
            3 => "ГРАМОТА ЗА ТРЕТО МЯСТО",
            _ => "ГРАМОТА ЗА ДОСТОЙНО ПРЕДСТАВЯНЕ"
        };

        string accentColor = rank switch
        {
            1 => "#B45309",
            2 => "#475569",
            3 => "#9A3412",
            _ => "#1D4ED8"
        };

        container.Page(page =>
        {
            page.Size(PageSizes.A4.Landscape());
            page.Margin(24);
            page.PageColor(Colors.White);
            page.DefaultTextStyle(x => x.FontSize(11).FontColor("#0F172A"));

            page.Content()
                .Border(3).BorderColor("#0F172A")
                .Padding(6)
                .Border(1).BorderColor(accentColor)
                .PaddingVertical(22)
                .PaddingHorizontal(36)
                .Column(col =>
                {
                    col.Item().Row(row =>
                    {
                        row.RelativeItem().Text("CODECLASH  |  ПЛАТФОРМА ЗА СЪСТЕЗАНИЯ ПО ПРОГРАМИРАНЕ")
                            .FontSize(10).Bold().FontColor("#475569").LetterSpacing(0.06f);
                        row.ConstantItem(180).AlignRight().Text($"Код: {verificationCode}")
                            .FontSize(9).FontColor(Colors.Grey.Darken1);
                    });

                    col.Item().PaddingTop(14).AlignCenter().Text(awardHeading)
                        .FontSize(26).Bold().FontColor(accentColor).LetterSpacing(0.04f);

                    col.Item().PaddingTop(4).AlignCenter().Text("Настоящата грамота се присъжда на")
                        .FontSize(12).Italic().FontColor("#475569");

                    col.Item().PaddingTop(12).AlignCenter().Text(recipientTitle)
                        .FontSize(24).Bold().FontColor("#0F172A");

                    col.Item().PaddingTop(4).AlignCenter().Text(recipientSubtitle)
                        .FontSize(11).FontColor("#334155");

                    col.Item().PaddingVertical(12).PaddingHorizontal(80)
                        .LineHorizontal(1).LineColor(Colors.Grey.Lighten1);

                    col.Item().AlignCenter().Text(text =>
                    {
                        text.Span("за представяне в състезанието ").FontSize(12);
                        text.Span($"„{competitionTitle}“").FontSize(12).Bold().FontColor("#0F172A");
                    });

                    col.Item().PaddingTop(4).AlignCenter().Text(text =>
                    {
                        text.Span("с проект ").FontSize(12);
                        text.Span($"„{projectTitle}“").FontSize(12).Bold().FontColor("#1D4ED8");

                        if (rank.HasValue && score.HasValue)
                        {
                            text.Span($"  —  Класиране: #{rank.Value} ({score.Value:F2} точки)").FontSize(12).Bold();
                        }
                        else if (score.HasValue)
                        {
                            text.Span($"  —  Оценка: {score.Value:F2} точки").FontSize(12).Bold();
                        }
                    });

                    col.Item().PaddingTop(6).AlignCenter().Text($"Научен ръководител / ментор: {mentorName}")
                        .FontSize(11).FontColor("#334155");

                    col.Item().ExtendVertical().AlignBottom().PaddingTop(18).Row(row =>
                    {
                        row.RelativeItem().Column(left =>
                        {
                            left.Item().Text($"Дата на издаване: {issueDate}").FontSize(10).FontColor("#475569");
                            left.Item().PaddingTop(2).Text("Генерирано автоматично от CodeClash").FontSize(8).FontColor(Colors.Grey.Darken1);
                        });

                        row.RelativeItem().AlignCenter().Column(center =>
                        {
                            center.Item().Text("___________________________").FontSize(10);
                            center.Item().PaddingTop(2).AlignCenter().Text("Председател на журито").FontSize(9).FontColor("#475569");
                        });

                        row.RelativeItem().AlignRight().Column(right =>
                        {
                            right.Item().AlignRight().Text("___________________________").FontSize(10);
                            right.Item().PaddingTop(2).AlignRight().Text("Организатор").FontSize(9).FontColor("#475569");
                        });
                    });
                });
        });
    }
}
