using SafetyVault.Shared.Models;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace SafetyVault.Wpf.Services
{
    public class DocumentApiClient : IDocumentApiClient
    {
        private readonly HttpClient _httpClient;

        public DocumentApiClient(HttpClient httpClient)
        {
            _httpClient = httpClient
                ?? throw new ArgumentNullException(nameof(httpClient));
            if (_httpClient.BaseAddress is null)
            {
                throw new InvalidOperationException("HttpClient BaseAddress is not set.");
            }
        }

        public async Task<IEnumerable<DocumentDto>> GetDocumentsAsync()
        {
            return await _httpClient.GetFromJsonAsync<IEnumerable<DocumentDto>>("api/documents")
                ?? Enumerable.Empty<DocumentDto>();
        }

        public async Task DeleteDocumentAsync(int id)
        {
            var response = await _httpClient.DeleteAsync($"api/documents/{id}");

            // 404 = schon gelöscht (z.B. auf anderem Gerät), Ziel erreicht -> also kein Fehler
            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return;
            }

            response.EnsureSuccessStatusCode();
        }

        public async Task<byte[]?> DownloadDocumentAsync(int id)
        {
            var response = await _httpClient.GetAsync($"api/documents/{id}");

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return null;
            }

            response.EnsureSuccessStatusCode();

            return await response.Content.ReadAsByteArrayAsync();
        }

        public async Task<DocumentDto> UploadDocumentAsync(string filePath)
        {
            var fileBytes = await File.ReadAllBytesAsync(filePath);

            var fileName = Path.GetFileName(filePath);

            var fileContent = new ByteArrayContent(fileBytes);
            fileContent.Headers.ContentType = new MediaTypeHeaderValue(GetContentType(filePath));

            using var content = new MultipartFormDataContent();
            content.Add(fileContent, "file", fileName);

            var response = await _httpClient.PostAsync("api/documents", content);

            if (response.StatusCode == HttpStatusCode.BadRequest)
            {
                var problem = await response.Content.ReadFromJsonAsync<ApiProblem>();
                throw new InvalidOperationException(problem?.Detail ?? "Die Datei wurde von der API abgelehnt.");
            }

            response.EnsureSuccessStatusCode();

            return await response.Content.ReadFromJsonAsync<DocumentDto>()
                ?? throw new InvalidOperationException("Die API hat das Dokument nicht zurückgegeben.");
        }

        private static string GetContentType(string filePath)
        {
            var extension = Path.GetExtension(filePath).ToLowerInvariant();
            return extension switch
            {
                ".pdf" => "application/pdf",
                ".png" => "image/png",
                ".jpg" or ".jpeg" => "image/jpeg",

                _ => "application/octet-stream", // Default für unbekannte Dateitypen
            };
        }
    }
}
