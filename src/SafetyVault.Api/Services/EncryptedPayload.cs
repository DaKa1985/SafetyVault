namespace SafetyVault.Api.Services
{
    public record EncryptedPayload(
        byte[] Ciphertext,
        byte[] Nonce,
        byte[] Tag
        );
}
