using LauncherHero.Pro.Identity.Application.Common.Interfaces;
using OtpNet;
using System.Web;

namespace LauncherHero.Pro.Identity.Infrastructure.Services;

internal sealed class TotpService : ITotpService
{
    public string GenerateSecret()
    {
        var key = KeyGeneration.GenerateRandomKey(20);
        return Base32Encoding.ToString(key);
    }

    public string GetQrCodeUrl(string email, string issuer, string secret)
    {
        var encodedIssuer = HttpUtility.UrlEncode(issuer);
        var encodedEmail  = HttpUtility.UrlEncode(email);
        return $"otpauth://totp/{encodedIssuer}:{encodedEmail}?secret={secret}&issuer={encodedIssuer}&algorithm=SHA1&digits=6&period=30";
    }

    public bool ValidateCode(string secret, string code)
    {
        var key  = Base32Encoding.ToBytes(secret);
        var totp = new Totp(key);
        return totp.VerifyTotp(code, out _, new VerificationWindow(previous: 1, future: 1));
    }
}
