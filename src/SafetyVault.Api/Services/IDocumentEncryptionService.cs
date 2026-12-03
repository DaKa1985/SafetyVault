namespace SafetyVault.Api.Services
{
    public interface IDocumentEncryptionService
    {
        EncryptedPayload Encrypt(byte[] plaintext);

        byte[] Decrypt(byte[] ciphertext, byte[] nonce, byte[] tag);
    }
}
