using Azure.Storage.Blobs;
using Microsoft.EntityFrameworkCore;
using SafetyVault.Api.Data;
using SafetyVault.Api.Entities;
using SafetyVault.Shared.Models;

namespace SafetyVault.Api.Services
{
    public class DocumentService : IDocumentService
    {
        private readonly AppDbContext _db;
        private readonly BlobContainerClient _container;
        private readonly IDocumentEncryptionService _encryption;
        private readonly TimeProvider _timeProvider;

        public DocumentService(
            AppDbContext db,
            BlobContainerClient container,
            IDocumentEncryptionService encryption,
            TimeProvider timeProvider)
        {
            _db = db;
            _container = container;
            _encryption = encryption;
            _timeProvider = timeProvider;
        }

        public async Task<DocumentDto> UploadAsync(
            int userId,
            string fileName,
            string contentType,
            byte[] content,
            CancellationToken cancellationToken = default)
        {
            // Verschlüsseln des Inhalts
            var payload = _encryption.Encrypt(content);

            // Speichern des verschlüsselten Inhalts in Azure Blob Storage
            var blobName = $"{userId}/{Guid.NewGuid()}";

            // Hochladen des verschlüsselten Inhalts in den Blob Storage
            await _container.UploadBlobAsync(
                blobName, BinaryData.FromBytes(payload.Ciphertext), cancellationToken);

            // Erstellen des Dokumenteintrags in der Datenbank
            var document = new Document
            {
                UserId = userId,
                FileName = fileName,
                ContentType = contentType,
                SizeBytes = content.Length,
                UploadedAt = _timeProvider.GetUtcNow(),
                BlobName = blobName,
                Nonce = payload.Nonce,
                Tag = payload.Tag
            };

            _db.Documents.Add(document);

            try
            {
                await _db.SaveChangesAsync(cancellationToken);
            }
            catch
            {
                // Wenn das Speichern in der Datenbank fehlschlägt, löschen wir den Blob, um Inkonsistenzen zu vermeiden
                await _container.DeleteBlobIfExistsAsync(blobName);
                throw;
            }

            return new DocumentDto
            {
                Id = document.Id,
                FileName = document.FileName,
                ContentType = document.ContentType,
                SizeBytes = document.SizeBytes,
                UploadedAt = document.UploadedAt
            };
        }

        public async Task<IEnumerable<DocumentDto>> GetAllAsync(
            int userId,
            CancellationToken cancellationToken = default)
        {
            var documents = await _db.Documents
                .Where(d => d.UserId == userId)
                .OrderBy(d => d.FileName)
                .Select(d => new DocumentDto
                {
                    Id = d.Id,
                    FileName = d.FileName,
                    ContentType = d.ContentType,
                    SizeBytes = d.SizeBytes,
                    UploadedAt = d.UploadedAt
                })
                .ToListAsync(cancellationToken);
            return documents;
        }

        public async Task<DocumentDownloadResult?> DownloadAsync(
            int userId,
            int documentId,
            CancellationToken cancellationToken = default)
        {
            var document = await _db.Documents
                .FirstOrDefaultAsync(d => d.Id == documentId && d.UserId == userId, cancellationToken);
            if (document is null)
            {
                return null;
            }

            // Herunterladen des verschlüsselten Inhalts aus Azure Blob Storage
            var blobClient = _container.GetBlobClient(document.BlobName);
            var downloadResponse = await blobClient.DownloadContentAsync(cancellationToken);
            var ciphertext = downloadResponse.Value.Content.ToArray();

            // Entschlüsseln des Inhalts
            var decryptedContent = _encryption.Decrypt(ciphertext, document.Nonce, document.Tag);
            return new DocumentDownloadResult(
                Content: decryptedContent,
                FileName: document.FileName,
                ContentType: document.ContentType);
        }
    }
}