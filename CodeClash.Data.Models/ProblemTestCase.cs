using System.ComponentModel.DataAnnotations;

namespace CodeClash.Data.Models;

public class ProblemTestCase
{
    [Key]
    public int Id { get; set; }

    public string Input { get; set; } = string.Empty;

    [Required]
    public string ExpectedOutput { get; set; } = null!;

    public bool IsSample { get; set; } = false;

    public int CodingProblemId { get; set; }
    public CodingProblem CodingProblem { get; set; } = null!;
}
