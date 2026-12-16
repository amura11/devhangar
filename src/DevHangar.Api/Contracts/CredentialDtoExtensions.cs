using DevHangar.Core.Domain;

namespace DevHangar.Api.Contracts;

public static class CredentialDtoExtensions
{
    public static CredentialDto ToDto(this GitCredential credential)
    {
        return new CredentialDto(
            credential.Id,
            credential.Label,
            credential.Kind,
            credential.Host,
            credential.Username,
            credential.PublicKey,
            credential.CreatedAt);
    }
}
