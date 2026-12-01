namespace CodeClash.Services.Data.Interfaces;

public class CertificateVerificationResult
{
    public bool IsValid { get; set; }
    public string Code { get; set; } = null!;
    public string RecipientName { get; set; } = null!;
    public string CertificateType { get; set; } = null!;
    public string TeamName { get; set; } = null!;
    public string CompetitionTitle { get; set; } = null!;
    public string ProjectTitle { get; set; } = null!;
    public int? Rank { get; set; }
    public double? Score { get; set; }
    public string MentorName { get; set; } = null!;
}

public interface ICertificateService
{
    Task<(byte[] Content, string FileName)?> GenerateTeamCertificatesPdfAsync(int teamId);
    Task<CertificateVerificationResult?> VerifyCertificateAsync(string code);
}
