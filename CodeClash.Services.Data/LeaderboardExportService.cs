using ClosedXML.Excel;
using CodeClash.Services.Data.Interfaces;
using CodeClash.Web.ViewModels.Leaderboard;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace CodeClash.Services.Data;

public class LeaderboardExportService : ILeaderboardExportService
{
    static LeaderboardExportService()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public byte[] ExportToExcel(IEnumerable<LeaderboardEntryViewModel> entries, string competitionTitle)
    {
        using var workbook = new XLWorkbook();
        var worksheet = workbook.Worksheets.Add("Класиране");

        worksheet.Cell(1, 1).Value = $"CodeClash — Официален протокол: {competitionTitle}";
        worksheet.Range(1, 1, 1, 7).Merge().Style
            .Font.SetBold()
            .Font.SetFontSize(14)
            .Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);

        worksheet.Cell(2, 1).Value = $"Генериран на: {DateTime.Now:dd.MM.yyyy HH:mm}";
        worksheet.Range(2, 1, 2, 7).Merge().Style
            .Font.SetItalic()
            .Font.SetFontColor(XLColor.Gray)
            .Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);

        string[] headers = { "Място", "Отбор", "Проект", "GitHub URL", "Състезание", "Рецензии", "Краен резултат (т.)" };
        for (int col = 0; col < headers.Length; col++)
        {
            var cell = worksheet.Cell(4, col + 1);
            cell.Value = headers[col];
            cell.Style.Font.SetBold();
            cell.Style.Fill.SetBackgroundColor(XLColor.FromHtml("#0F172A"));
            cell.Style.Font.SetFontColor(XLColor.White);
            cell.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
        }

        int row = 5;
        foreach (var entry in entries)
        {
            worksheet.Cell(row, 1).Value = entry.Rank;
            worksheet.Cell(row, 2).Value = entry.TeamName;
            worksheet.Cell(row, 3).Value = entry.ProjectTitle;
            worksheet.Cell(row, 4).Value = entry.GitHubUrl;
            worksheet.Cell(row, 5).Value = entry.CompetitionTitle;
            worksheet.Cell(row, 6).Value = entry.ReviewsCount;
            worksheet.Cell(row, 7).Value = entry.Score;
            worksheet.Cell(row, 7).Style.NumberFormat.Format = "0.00";
            row++;
        }

        worksheet.Columns().AdjustToContents();

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    public byte[] ExportToPdf(IEnumerable<LeaderboardEntryViewModel> entries, string competitionTitle)
    {
        var list = entries.ToList();

        return Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(35);
                page.DefaultTextStyle(x => x.FontSize(10).FontFamily("Arial"));

                page.Header().Column(col =>
                {
                    col.Item().Row(row =>
                    {
                        row.RelativeItem().Text("CodeClash — Официален протокол от класиране")
                            .FontSize(16).Bold().FontColor("#0F172A");
                        row.ConstantItem(130).AlignRight().Text(DateTime.Now.ToString("dd.MM.yyyy HH:mm"))
                            .FontSize(9).FontColor(Colors.Grey.Darken1);
                    });
                    col.Item().PaddingTop(4).Text($"Състезание: {competitionTitle}")
                        .FontSize(12).SemiBold().FontColor("#2563EB");
                    col.Item().PaddingVertical(8).LineHorizontal(1).LineColor(Colors.Grey.Lighten1);
                });

                page.Content().Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.ConstantColumn(45);
                        columns.RelativeColumn(2);
                        columns.RelativeColumn(2.5f);
                        columns.RelativeColumn(2);
                        columns.ConstantColumn(55);
                        columns.ConstantColumn(65);
                    });

                    table.Header(header =>
                    {
                        string[] titles = { "Място", "Отбор", "Проект", "Състезание", "Оценки", "Резултат" };
                        foreach (var title in titles)
                        {
                            header.Cell().Background("#0F172A").Padding(6)
                                .Text(title).FontColor(Colors.White).Bold().FontSize(9);
                        }
                    });

                    for (int i = 0; i < list.Count; i++)
                    {
                        var item = list[i];
                        string bg = i % 2 == 1 ? "#F8FAFC" : "#FFFFFF";

                        table.Cell().Background(bg).BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(5).Text($"#{item.Rank}").Bold();
                        table.Cell().Background(bg).BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(5).Text(item.TeamName);
                        table.Cell().Background(bg).BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(5).Text(item.ProjectTitle);
                        table.Cell().Background(bg).BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(5).Text(item.CompetitionTitle);
                        table.Cell().Background(bg).BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(5).AlignCenter().Text(item.ReviewsCount.ToString());
                        table.Cell().Background(bg).BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(5).AlignRight().Text($"{item.Score:F2} т.").Bold();
                    }
                });

                page.Footer().Column(col =>
                {
                    col.Item().PaddingTop(25).Row(row =>
                    {
                        row.RelativeItem().Text("Председател на журито: ______________________").FontSize(10);
                        row.RelativeItem().AlignRight().Text("Организатор: ______________________").FontSize(10);
                    });
                    col.Item().PaddingTop(10).AlignCenter().Text(x =>
                    {
                        x.Span("Страница ");
                        x.CurrentPageNumber();
                        x.Span(" от ");
                        x.TotalPages();
                    });
                });
            });
        }).GeneratePdf();
    }
}
