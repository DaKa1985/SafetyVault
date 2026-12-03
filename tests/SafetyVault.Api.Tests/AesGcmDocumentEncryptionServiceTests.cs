using Microsoft.Extensions.Configuration;
using SafetyVault.Api.Services;
using System.Security.Cryptography;
using System.Text;

namespace SafetyVault.Api.Tests
{
    public class AesGcmDocumentEncryptionServiceTests
    {
        // Nur Testschlüssel - kein Geheimnis, niemals in Produktion verwenden!
        private static readonly string TestKey = Convert.ToBase64String(new byte[32]);
        private static readonly string OtherKey = Convert.ToBase64String(Enumerable.Repeat((byte)1,32).ToArray());

        private static AesGcmDocumentEncryptionService CreateService(string? key)
        {
            var settings = new Dictionary<string, string?>
            {
                ["Vault:EncryptionKey"] = key
            };

            var configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(settings)
                .Build();

            return new AesGcmDocumentEncryptionService(configuration);
        }

        [Fact]
        public void Decrypt_AfterEncrypt_ReturnsOriginal()
        {
            // Arrange
            var service = CreateService(TestKey);
            var original = Encoding.UTF8.GetBytes("Notfallplan: Wasser, Taschenlampe, Radio");

            // Act
            var payload = service.Encrypt(original);
            var result = service.Decrypt(payload.Ciphertext, payload.Nonce, payload.Tag);

            // Assert
            Assert.Equal(original, result);
            Assert.NotEqual(original, payload.Ciphertext);
        }

        [Fact]
        //Assert that the same input produces different ciphertexts due to random nonce generation
        public void Encrypt_SameInputTwice_ProducesDifferentCiphertext()
        {
            var service = CreateService(TestKey);
            var original = Encoding.UTF8.GetBytes("gleicher Input");

            var first = service.Encrypt(original);
            var second = service.Encrypt(original);

            Assert.NotEqual(first.Nonce, second.Nonce);
            Assert.NotEqual(first.Ciphertext, second.Ciphertext);
        }

        [Fact]
        public void Decrypt_TamperedCiphertext_Throws()
        {
            var service = CreateService(TestKey);
            var payload = service.Encrypt(Encoding.UTF8.GetBytes("geheim"));

            payload.Ciphertext[0] ^= 0xFF; // ein Byte manipulieren (hier Bits des ersten Bytes umkehren)

            Assert.Throws<AuthenticationTagMismatchException>(
                () => service.Decrypt(payload.Ciphertext, payload.Nonce, payload.Tag));
        }

        [Fact]
        public void Decrypt_WithWrongKey_Throws()
        {
            var payload = CreateService(TestKey).Encrypt(Encoding.UTF8.GetBytes("geheim"));
            var otherService = CreateService(OtherKey);

            Assert.Throws<AuthenticationTagMismatchException>(
                () => otherService.Decrypt(payload.Ciphertext, payload.Nonce, payload.Tag));
        }

        [Fact]
        public void Constructor_MissingKey_Throws()
        {
            Assert.Throws<InvalidOperationException>(() => CreateService(null));
        }

        [Fact]
        public void Constructor_KeyTooShort_Throws()
        {
            var shortKey = Convert.ToBase64String(new byte[16]); // nur 128 Bit

            Assert.Throws<InvalidOperationException>(() => CreateService(shortKey));
        }
    }
}
