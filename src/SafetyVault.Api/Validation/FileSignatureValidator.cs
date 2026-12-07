namespace SafetyVault.Api.Validation
{
    public static class FileSignatureValidator
    {
        private static readonly Dictionary<string, List<byte[]>> FileSignatures = new(StringComparer.OrdinalIgnoreCase)
        {
            { "application/pdf", new List<byte[]> { new byte[] { 0x25, 0x50, 0x44, 0x46 } } }, // PDF
            { "image/jpeg", new List<byte[]> { new byte[] { 0xFF, 0xD8, 0xFF } } }, // JPEG
            { "image/png", new List<byte[]> { new byte[] { 0x89, 0x50, 0x4E, 0x47 } } } // PNG
        };

        public static bool IsValid(string contentType, byte[] content)
        {
            if (!FileSignatures.TryGetValue(contentType, out var signatures))
            {
                return false; // Unbekannter Content-Type
            }

            foreach (var signature in signatures)
            {
                if (content.AsSpan().StartsWith(signature))
                {
                    return true; // Signatur stimmt überein
                }
            }

            return false; // Keine übereinstimmende Signatur gefunden
        }
    }
}
