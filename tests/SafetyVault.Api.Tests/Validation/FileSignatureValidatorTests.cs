using SafetyVault.Api.Validation;

namespace SafetyVault.Api.Tests.Validation
{
    public class FileSignatureValidatorTests
    {
        [Fact]
        public void IsValid_PdfContentWithPdfType_ReturnsTrue()
        {
            // Arrange
            var contentType = "application/pdf";
            var content = new byte[] { 0x25, 0x50, 0x44, 0x46, 0x2D }; // PDF signature
            
            // Act
            var result = FileSignatureValidator.IsValid(contentType, content);
            
            // Assert
            Assert.True(result);
        }

        [Fact]
        public void IsValid_JpegContentWithJpegType_ReturnsTrue()
        {
            // Arrange
            var contentType = "image/jpeg";
            var content = new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 }; // JPEG signature
            
            // Act
            var result = FileSignatureValidator.IsValid(contentType, content);
            
            // Assert
            Assert.True(result);
        }

        [Fact]
        public void IsValid_PngContentWithPngType_ReturnsTrue()
        {
            // Arrange
            var contentType = "image/png";
            var content = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D }; // PNG signature
            
            // Act
            var result = FileSignatureValidator.IsValid(contentType, content);
            
            // Assert
            Assert.True(result);
        }

        [Fact]
        public void IsValid_UnallowedContentType_ReturnsFalse()
        {
            // Arrange
            var contentType = "application/docx"; // Not in the allowed list
            var content = new byte[] { 0x50, 0x4B, 0x03, 0x04 }; // DOCX signature
            
            // Act
            var result = FileSignatureValidator.IsValid(contentType, content);
            
            // Assert
            Assert.False(result);
        }

        [Fact]
        public void IsValid_AllowedContentTypeWithWrongSignature_ReturnsFalse()
        {
            // Arrange
            var contentType = "application/pdf"; // Allowed type
            var content = new byte[] { 0x50, 0x4B, 0x03, 0x04 }; // DOCX signature, not PDF
            
            // Act
            var result = FileSignatureValidator.IsValid(contentType, content);
            
            // Assert
            Assert.False(result);
        }

        [Fact]
        public void IsValid_AllowedContentWithAnotherAllowedContentType_ReturnsFalse()
        {
            // Arrange
            var contentType = "image/jpeg"; // Allowed type
            var content = new byte[] { 0x89, 0x50, 0x4E, 0x47 }; // PNG signature, not JPEG
            
            // Act
            var result = FileSignatureValidator.IsValid(contentType, content);
            
            // Assert
            Assert.False(result);
        }

        [Fact]
        public void IsValid_AllowedContentTypeWithEmptyContent_ReturnsFalse()
        {
            // Arrange
            var contentType = "image/png"; // Allowed type
            var content = Array.Empty<byte>(); // Empty content
            
            // Act
            var result = FileSignatureValidator.IsValid(contentType, content);
            
            // Assert
            Assert.False(result);
        }

        [Fact]
        public void IsValid_AllowedContentTypeWithShortContent_ReturnsFalse()
        {
            // Arrange
            var contentType = "application/pdf"; // Allowed type
            var content = new byte[] { 0x25 }; // Too short to match PDF signature
            
            // Act
            var result = FileSignatureValidator.IsValid(contentType, content);
            
            // Assert
            Assert.False(result);
        }

        [Fact]
        public void IsValid_UpperCaseType_ReturnsTrue()
        {
            // Arrange
            var contentType = "APPLICATION/PDF"; // Allowed type with different casing
            var content = new byte[] { 0x25, 0x50, 0x44, 0x46 }; // PDF signature
            
            // Act
            var result = FileSignatureValidator.IsValid(contentType, content);
            
            // Assert
            Assert.True(result);
        }
    }
}
