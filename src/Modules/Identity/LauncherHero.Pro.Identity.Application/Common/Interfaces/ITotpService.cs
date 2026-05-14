namespace LauncherHero.Pro.Identity.Application.Common.Interfaces;

public interface ITotpService
{
    string GenerateSecret();
    string GetQrCodeUrl(string email, string issuer, string secret);
    bool ValidateCode(string secret, string code);
}
