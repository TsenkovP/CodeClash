using System.ComponentModel.DataAnnotations;

namespace CodeClash.Web.ViewModels.SmartTest;

public enum SmartQuestionType
{
    SingleChoice = 1,
    OpenAnswer = 2
}

public class SmartTestListItemViewModel
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int DurationMinutes { get; set; }
    public int QuestionsCount { get; set; }
    public int MaxPoints { get; set; }
    public int AttemptsCount { get; set; }
    public bool ShuffleQuestions { get; set; }
    public bool ShuffleOptions { get; set; }
    public int? QuestionTimeLimitSeconds { get; set; }
    public bool OneQuestionPerPage { get; set; }
    public bool StrictMode { get; set; }
}

public class SmartTestTakeViewModel
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int DurationMinutes { get; set; }
    public int MaxPoints { get; set; }
    public bool ShuffleQuestions { get; set; }
    public bool ShuffleOptions { get; set; }
    public int? QuestionTimeLimitSeconds { get; set; }
    public bool OneQuestionPerPage { get; set; }
    public bool StrictMode { get; set; }
    public List<SmartQuestionTakeViewModel> Questions { get; set; } = new();
}

public class SmartQuestionTakeViewModel
{
    public int Id { get; set; }
    public int Number { get; set; }
    public string Text { get; set; } = string.Empty;
    public string? CodeSnippet { get; set; }
    public SmartQuestionType Type { get; set; }
    public int Points { get; set; }
    public List<string> Options { get; set; } = new();
    public List<SmartOptionItemViewModel> OptionItems { get; set; } = new();
}

public class SmartOptionItemViewModel
{
    public int OriginalIndex { get; set; }
    public string Text { get; set; } = string.Empty;
}

public class SmartTestSubmissionInputModel
{
    public int TestId { get; set; }
    public int TimeSpentSeconds { get; set; }
    public int ExitAttempts { get; set; }
    public Dictionary<int, string> Answers { get; set; } = new();
}

public class SmartTestResultViewModel
{
    public string AttemptId { get; set; } = string.Empty;
    public int TestId { get; set; }
    public string TestTitle { get; set; } = string.Empty;
    public string StudentName { get; set; } = string.Empty;
    public DateTime SubmittedOn { get; set; }
    public int TimeSpentSeconds { get; set; }
    public int ExitAttempts { get; set; }
    public int EarnedPoints { get; set; }
    public int MaxPoints { get; set; }
    public double Percentage { get; set; }
    public double BulgarianGrade { get; set; }
    public List<SmartQuestionResultViewModel> QuestionResults { get; set; } = new();
}

public class SmartQuestionResultViewModel
{
    public int Number { get; set; }
    public string QuestionText { get; set; } = string.Empty;
    public string? CodeSnippet { get; set; }
    public SmartQuestionType Type { get; set; }
    public string UserAnswer { get; set; } = string.Empty;
    public string CorrectAnswer { get; set; } = string.Empty;
    public string? Explanation { get; set; }
    public int EarnedPoints { get; set; }
    public int MaxPoints { get; set; }
    public bool IsCorrect => EarnedPoints == MaxPoints && MaxPoints > 0;
    public bool IsPartial => EarnedPoints > 0 && EarnedPoints < MaxPoints;
}

public class SmartTestCreateViewModel
{
    [Required(ErrorMessage = "Заглавието е задължително.")]
    [StringLength(150)]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Предметът/категорията е задължителна.")]
    [StringLength(80)]
    public string Subject { get; set; } = "Информатика / C#";

    [StringLength(500)]
    public string Description { get; set; } = string.Empty;

    [Range(5, 180)]
    public int DurationMinutes { get; set; } = 20;

    public bool ShuffleQuestions { get; set; }
    public bool ShuffleOptions { get; set; }

    [Range(0, 600)]
    public int? QuestionTimeLimitSeconds { get; set; }

    public bool OneQuestionPerPage { get; set; }
    public bool StrictMode { get; set; }

    public List<SmartQuestionCreateInputModel> Questions { get; set; } = new();
}

public class SmartQuestionCreateInputModel
{
    public string Text { get; set; } = string.Empty;
    public string? CodeSnippet { get; set; }
    public SmartQuestionType Type { get; set; } = SmartQuestionType.SingleChoice;
    public int Points { get; set; } = 5;
    public string? OptionA { get; set; }
    public string? OptionB { get; set; }
    public string? OptionC { get; set; }
    public string? OptionD { get; set; }
    public int CorrectOptionIndex { get; set; } = 0;
    public string? ExpectedOpenAnswer { get; set; }
    public string? Explanation { get; set; }
}
