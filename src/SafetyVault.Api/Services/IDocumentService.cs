using SafetyVault.Shared.Models;

namespace SafetyVault.Api.Services
{
    public interface IDocumentService
    {
        Task<DocumentDto> UploadAsync(
            int userId,
            string fileName,
            string contentType,
            byte[] content,
            CancellationToken cancellationToken = default);

        Task<IEnumerable<DocumentDto>> GetAllAsync(
            int userId,
            CancellationToken cancellationToken = default);

        Task<DocumentDownloadResult?> DownloadAsync(
            int userId,
            int documentId,
            CancellationToken cancellationToken = default);

        Task<bool> DeleteAsync(
            int userId,
            int documentId,
            CancellationToken cancellationToken = default);
    }
}
