namespace SafetyVault.Api.Services
{
    public record DocumentDownloadResult(
        byte[] Content,
        string FileName,
        string ContentType);
}