using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SafetyVault.Api.Extensions;
using SafetyVault.Api.Services;
using SafetyVault.Api.Validation;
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

        private readonly IDocumentService _documentService;

        public DocumentsController(IDocumentService documentService)
        {
            _documentService = documentService;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<DocumentDto>>> GetAll(CancellationToken cancellationToken)
        {
            var userId = User.GetUserId();
            var documents = await _documentService.GetAllAsync(userId, cancellationToken);
            return Ok(documents);
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> Download(
            int id,
            CancellationToken cancellationToken)
        {
            var userId = User.GetUserId();
            var result = await _documentService.DownloadAsync(userId, id, cancellationToken);
            if (result is null)
            {
                return NotFound();
            }
            return File(result.Content, result.ContentType, result.FileName);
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

            // Pfadanteile vom Client entfernen – nur der reine Dateiname zählt
            var fileName = Path.GetFileName(file.FileName);

            if (string.IsNullOrWhiteSpace(fileName) || fileName.Length > MaxFileNameLength)
            {
                return Problem(detail: "Der Dateiname ist ungültig.",
                    statusCode: StatusCodes.Status400BadRequest);
            }

            using var memory = new MemoryStream();
            await file.CopyToAsync(memory, cancellationToken);

            var content = memory.ToArray();

            if (!FileSignatureValidator.IsValid(file.ContentType, content))
            {
                return Problem(detail: "Inhalt muss zum Dateityp passen. Erlaubte Dateitypen: pdf, png, jpg.",
                    statusCode: StatusCodes.Status400BadRequest);
            }

            var userId = User.GetUserId();

            var dto = await _documentService.UploadAsync(
                userId, fileName, file.ContentType, content, cancellationToken);

            return Created($"/api/documents/{dto.Id}", dto);
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(
            int id,
            CancellationToken cancellationToken)
        {
            var userId = User.GetUserId();
            var deleted = await _documentService.DeleteAsync(userId, id, cancellationToken);
            if (!deleted)
            {
                return NotFound();
            }

            return NoContent();
        }
    }
}