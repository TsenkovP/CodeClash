namespace CodeClash.Services.Data.Interfaces;

public interface ICertificateService
{
    Task<(byte[] Content, string FileName)?> GenerateTeamCertificatesPdfAsync(int teamId);
}
