using CodeClash.Web.ViewModels.SmartTest;

namespace CodeClash.Services.Data.Interfaces;

public interface ISmartTestService
{
    IEnumerable<SmartTestListItemViewModel> GetAllTests();
    SmartTestTakeViewModel? GetTestForTaking(int testId);
    SmartTestResultViewModel? EvaluateSubmission(SmartTestSubmissionInputModel input, string studentName);
    SmartTestResultViewModel? GetResultById(string attemptId);
    IEnumerable<SmartTestResultViewModel> GetRecentResults(int count = 20);
    int CreateTest(SmartTestCreateViewModel model);
    bool DeleteTest(int testId);
    Task<SmartTestCreateViewModel> ParseTestFromDocumentAsync(Stream stream, string fileName);
    byte[] GenerateSampleTestDocxTemplate();
    bool UpdateAttemptQuestionScore(string attemptId, int questionNumber, int newPoints);

    SmartTestCreateViewModel? GetTestForEdit(int id);

    bool UpdateTest(int id, SmartTestCreateViewModel model);

    byte[] ExportResultsCsv();

    byte[] ExportResultsPdf();
}
