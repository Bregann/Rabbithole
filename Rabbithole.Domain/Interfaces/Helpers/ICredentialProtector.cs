namespace Rabbithole.Domain.Interfaces.Helpers
{
    /// <summary>Encrypts the stored Navidrome password. Reversible on purpose: Subsonic token auth needs the plain password</summary>
    public interface ICredentialProtector
    {
        string Protect(string password);
        string Unprotect(string encryptedPassword);
    }
}
