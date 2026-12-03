using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SafetyVault.Api.Extensions;
using SafetyVault.Api.Services;
using SafetyVault.Shared.Models;

namespace SafetyVault.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class DocumentsController : ControllerBase
    {
        private const long MaxFileSizeBytes = 10 * 1024 * 1024; // 10 MB
        private const int MaxFileNameLength = 255;

        // Whitelist: nur bekannte, sinnvolle Dateitypen
        private static readonly HashSet<string> AllowedContentTypes =
            new(StringComparer.OrdinalIgnoreCase)
            {
                "application/pdf",
                "image/jpeg",
                "image/png"
            };

        private readonly IDocumentService _documentService;

        public DocumentsController(IDocumentService documentService)
        {
            _documentService = documentService;
        }

        [HttpPost]
        public async Task<ActionResult<DocumentDto>> Upload(
            IFormFile file,
            CancellationToken cancellationToken)
        {
            if (file.Length == 0)
            {
                return Problem(detail: "Die Datei ist leer.",
                    statusCode: StatusCodes.Status400BadRequest);
            }

            if (file.Length > MaxFileSizeBytes)
            {
                return Problem(detail: "Die Datei ist größer als 10 MB.",
                    statusCode: StatusCodes.Status400BadRequest);
            }

            if (!AllowedContentTypes.Contains(file.ContentType))
            {
                return Problem(detail: "Erlaubt sind nur PDF, JPG und PNG.",
                    statusCode: StatusCodes.Status400BadRequest);
            }

            // Pfadanteile vom Client entfernen – nur der reine Dateiname zählt
            var fileName = Path.GetFileName(file.FileName);

            if (string.IsNullOrWhiteSpace(fileName) || fileName.Length > MaxFileNameLength)
            {
                return Problem(detail: "Der Dateiname ist ungültig.",
                    statusCode: StatusCodes.Status400BadRequest);
            }

            using var memory = new MemoryStream();
            await file.CopyToAsync(memory, cancellationToken);

            var userId = User.GetUserId();

            var dto = await _documentService.UploadAsync(
                userId, fileName, file.ContentType, memory.ToArray(), cancellationToken);

            return Created($"/api/documents/{dto.Id}", dto);
        }
    }
}