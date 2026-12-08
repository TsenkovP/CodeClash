using CodeClash.Web.ViewModels.Arena;

namespace CodeClash.Services.Data.Interfaces;

public interface IProblemDocumentImportService
{
    Task<List<ImportedProblemItemViewModel>> ParseDocumentAsync(
        Stream fileStream,
        string fileName,
        Stream? databaseStream = null,
        string? databaseFileName = null);

    byte[] GenerateSampleDocxTemplate();
}
