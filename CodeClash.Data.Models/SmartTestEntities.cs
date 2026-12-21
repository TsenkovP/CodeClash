using CodeClash.Web.ViewModels.SmartTest;

namespace CodeClash.Data.Models;

public class SmartTest
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int DurationMinutes { get; set; }
    public bool ShuffleQuestions { get; set; }
    public bool ShuffleOptions { get; set; }
    public int? QuestionTimeLimitSeconds { get; set; }
    public bool OneQuestionPerPage { get; set; }
    public bool StrictMode { get; set; }
    public DateTime CreatedOn { get; set; } = DateTime.UtcNow;

    public ICollection<SmartQuestion> Questions { get; set; } = new List<SmartQuestion>();
    public ICollection<SmartTestAttempt> Attempts { get; set; } = new List<SmartTestAttempt>();
}

public class SmartQuestion
{
    public int Id { get; set; }
    public int SmartTestId { get; set; }
    public SmartTest SmartTest { get; set; } = null!;

    public string Text { get; set; } = string.Empty;
    public string? CodeSnippet { get; set; }
    public SmartQuestionType Type { get; set; }
    public int Points { get; set; }

    public string? OptionA { get; set; }
    public string? OptionB { get; set; }
    public string? OptionC { get; set; }
    public string? OptionD { get; set; }
    public int CorrectOptionIndex { get; set; }

    public string ExpectedOpenAnswer { get; set; } = string.Empty;
    public string? Explanation { get; set; }
}

public class SmartTestAttempt
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..10].ToUpperInvariant();
    public int SmartTestId { get; set; }
    public SmartTest SmartTest { get; set; } = null!;

    public string TestTitle { get; set; } = string.Empty;
    public string StudentName { get; set; } = string.Empty;
    public DateTime SubmittedOn { get; set; } = DateTime.Now;
    public int TimeSpentSeconds { get; set; }
    public int ExitAttempts { get; set; }
    public int EarnedPoints { get; set; }
    public int MaxPoints { get; set; }
    public double Percentage { get; set; }
    public double BulgarianGrade { get; set; }

    public ICollection<SmartQuestionAnswer> Answers { get; set; } = new List<SmartQuestionAnswer>();
}

public class SmartQuestionAnswer
{
    public int Id { get; set; }
    public string SmartTestAttemptId { get; set; } = string.Empty;
    public SmartTestAttempt SmartTestAttempt { get; set; } = null!;

    public int Number { get; set; }
    public string QuestionText { get; set; } = string.Empty;
    public string? CodeSnippet { get; set; }
    public SmartQuestionType Type { get; set; }
    public string UserAnswer { get; set; } = string.Empty;
    public string CorrectAnswer { get; set; } = string.Empty;
    public string? Explanation { get; set; }
    public int EarnedPoints { get; set; }
    public int MaxPoints { get; set; }
}
