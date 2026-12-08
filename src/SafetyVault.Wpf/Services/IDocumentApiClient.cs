using SafetyVault.Shared.Models;

namespace SafetyVault.Wpf.Services
{
    public interface IDocumentApiClient
    {
        Task<IEnumerable<DocumentDto>> GetDocumentsAsync();
        Task<DocumentDto> UploadDocumentAsync(string filePath);
        Task<byte[]?> DownloadDocumentAsync(int id);
        Task DeleteDocumentAsync(int id);
    }
}
