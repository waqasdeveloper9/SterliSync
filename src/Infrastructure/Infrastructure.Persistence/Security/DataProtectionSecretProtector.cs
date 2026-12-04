using Core.Contracts.Interfaces;
using Microsoft.AspNetCore.DataProtection;

namespace Infrastructure.Persistence.Security;

/// <summary>
/// Encrypts OAuth refresh tokens and supplier API keys at rest using ASP.NET Core Data Protection.
/// </summary>
public sealed class DataProtectionSecretProtector : ISecretProtector
{
    private const string Purpose = "EbayAutomation.TenantSecrets.v1";
    private readonly IDataProtector _protector;

    public DataProtectionSecretProtector(IDataProtectionProvider provider)
    {
        _protector = provider.CreateProtector(Purpose);
    }

    public string Encrypt(string plaintext)
    {
        ArgumentException.ThrowIfNullOrEmpty(plaintext);
        return _protector.Protect(plaintext);
    }

    public string Decrypt(string ciphertext)
    {
        ArgumentException.ThrowIfNullOrEmpty(ciphertext);
        return _protector.Unprotect(ciphertext);
    }
}
