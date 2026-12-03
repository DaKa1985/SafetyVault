using System.Security.Cryptography;

namespace SafetyVault.Api.Services
{
    public class AesGcmDocumentEncryptionService : IDocumentEncryptionService
    {
        private readonly byte[] _key;
        private const int NonceSize = 12; // 96 bits
        private const int TagSize = 16; // 128 bits

        public AesGcmDocumentEncryptionService(IConfiguration configuration)
        {
            var keyBase64 = configuration["Vault:EncryptionKey"]
                ?? throw new InvalidOperationException("Konfiguration 'Vault:EncryptionKey' fehlt.");
            _key = Convert.FromBase64String(keyBase64);
            if (_key.Length != 32)
            {
                throw new InvalidOperationException("Der Schlüssel muss 32 Bytes (256 Bit) lang sein.");
            }
        }

        public EncryptedPayload Encrypt(byte[] plaintext)
        {
            byte[] nonce = new byte[NonceSize];
            RandomNumberGenerator.Fill(nonce);
            byte[] ciphertext = new byte[plaintext.Length];
            byte[] tag = new byte[TagSize];
            using var aes = new AesGcm(_key, TagSize);
            aes.Encrypt(nonce, plaintext, ciphertext, tag);
            return new EncryptedPayload(ciphertext, nonce, tag);
        }

        public byte[] Decrypt(byte[] ciphertext, byte[] nonce, byte[] tag)
        {
            byte[] plaintext = new byte[ciphertext.Length];
            using var aes = new AesGcm(_key, TagSize);
            aes.Decrypt(nonce, ciphertext, tag, plaintext);
            return plaintext;
        }   
    }
}
