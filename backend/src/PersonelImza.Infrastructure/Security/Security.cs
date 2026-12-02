using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using PersonelImza.Application;
using PersonelImza.Domain;

namespace PersonelImza.Infrastructure.Security;

/// <summary>ASP.NET Identity v3 şifre özeti (PBKDF2-HMAC-SHA512, 100.000 tur, tuzlu).</summary>
public class PasswordHasher : IPasswordHasher
{
    private static readonly PasswordHasher<object> Inner = new();
    private static readonly object Subject = new();

    public string Hash(string password) => Inner.HashPassword(Subject, password);

    public bool Verify(string hash, string password)
    {
        try { return Inner.VerifyHashedPassword(Subject, hash, password) != PasswordVerificationResult.Failed; }
        catch (FormatException) { return false; }
    }
}

public class JwtOptions
{
    public const string Issuer = "personel-imza";
    public const string Audience = "personel-imza-api";
    public string Key { get; set; } = "";
    public int AccessMinutes { get; set; } = 15;
    public int RefreshDays { get; set; } = 7;

    public SymmetricSecurityKey SigningKey()
    {
        if (Encoding.UTF8.GetByteCount(Key) < 48)
            throw new InvalidOperationException("Jwt:Key en az 48 karakter olmalı (ortam değişkeni Jwt__Key veya web.config).");
        return new SymmetricSecurityKey(Encoding.UTF8.GetBytes(Key));
    }
}

public static class Claims
{
    public const string Role = "role";
    public const string Name = "name";
    public const string Stamp = "stamp";
    public const string Company = "cid";
}

public class TokenService(JwtOptions options, TimeProvider time) : ITokenService
{
    public TimeSpan RefreshLifetime => TimeSpan.FromDays(options.RefreshDays);

    public (string Token, DateTime ExpiresAt) CreateAccessToken(User user)
    {
        var now = time.GetUtcNow().UtcDateTime;
        var exp = now.AddMinutes(options.AccessMinutes);
        var claims = new Dictionary<string, object>
        {
            [JwtRegisteredClaimNames.Sub] = user.Id.ToString(),
            [JwtRegisteredClaimNames.Jti] = Guid.NewGuid().ToString("N"),
            [Claims.Role] = user.Role.ToString(),
            [Claims.Name] = user.UserName,
            [Claims.Stamp] = user.SecurityStamp,
        };
        if (user.CompanyId is { } cid) claims[Claims.Company] = cid.ToString();
        var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = JwtOptions.Issuer,
            Audience = JwtOptions.Audience,
            Claims = claims,
            IssuedAt = now,
            NotBefore = now,
            Expires = exp,
            SigningCredentials = new SigningCredentials(options.SigningKey(), SecurityAlgorithms.HmacSha256),
        });
        return (token, exp);
    }

    public string NewToken(int bytes = 32) => Base64Url(RandomNumberGenerator.GetBytes(bytes));

    public string Hash(string raw) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(raw)));

    private static string Base64Url(byte[] b) => Convert.ToBase64String(b).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}

public class SecurityOptions
{
    /// <summary>T.C. kimlik no gibi verilerin anahtarlı özeti için gizli anahtar (en az 32 karakter).</summary>
    public string PiiKey { get; set; } = "";
}

/// <summary>Kişisel veriler Data Protection (AES-256-CBC + HMAC-SHA256) ile şifreli saklanır.</summary>
public class SecretProtector(IDataProtectionProvider dp, SecurityOptions options) : ISecretProtector
{
    private readonly IDataProtector _protector = dp.CreateProtector("PersonelImza.Pii.v1");

    public string Protect(string plain) => _protector.Protect(plain);

    public string? Unprotect(string? protectedValue)
    {
        if (string.IsNullOrEmpty(protectedValue)) return null;
        try { return _protector.Unprotect(protectedValue); }
        catch (CryptographicException) { return null; }
    }

    public string Fingerprint(string value)
    {
        if (Encoding.UTF8.GetByteCount(options.PiiKey) < 32) throw new InvalidOperationException("Security:PiiKey en az 32 karakter olmalı.");
        return Convert.ToHexStringLower(HMACSHA256.HashData(Encoding.UTF8.GetBytes(options.PiiKey), Encoding.UTF8.GetBytes(value)));
    }
}

/// <summary>Uygulama tabanlı iki adımlı doğrulama (RFC 6238 TOTP: Google/Microsoft Authenticator).</summary>
public class TwoFactorService(IDataProtectionProvider dp, TimeProvider time) : ITwoFactorService
{
    private readonly ITimeLimitedDataProtector _challenge = dp.CreateProtector("PersonelImza.2fa.challenge.v1").ToTimeLimitedDataProtector();
    private const string Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";

    public string NewSecret()
    {
        var bytes = RandomNumberGenerator.GetBytes(20);
        var sb = new StringBuilder();
        int buffer = 0, bits = 0;
        foreach (var b in bytes)
        {
            buffer = (buffer << 8) | b;
            bits += 8;
            while (bits >= 5) { sb.Append(Alphabet[(buffer >> (bits - 5)) & 31]); bits -= 5; }
        }
        if (bits > 0) sb.Append(Alphabet[(buffer << (5 - bits)) & 31]);
        return sb.ToString();
    }

    public bool Verify(string secret, string? code)
    {
        var c = new string((code ?? "").Where(char.IsAsciiDigit).ToArray());
        if (c.Length != 6) return false;
        var key = FromBase32(secret);
        var step = time.GetUtcNow().ToUnixTimeSeconds() / 30;
        for (var drift = -1; drift <= 1; drift++)
            if (CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(Totp(key, step + drift)), Encoding.ASCII.GetBytes(c))) return true;
        return false;
    }

    public string OtpAuthUri(string secret, string account) =>
        $"otpauth://totp/{Uri.EscapeDataString("Personel İmza:" + account)}?secret={secret}&issuer={Uri.EscapeDataString("Personel İmza")}&digits=6&period=30";

    public string CreateChallenge(Guid userId) => _challenge.Protect(userId.ToString(), TimeSpan.FromMinutes(5));

    public Guid? ReadChallenge(string? token)
    {
        if (string.IsNullOrEmpty(token) || token.Length > 1000) return null;
        try { return Guid.TryParse(_challenge.Unprotect(token), out var id) ? id : null; }
        catch (CryptographicException) { return null; }
    }

    private static string Totp(byte[] key, long step)
    {
        var msg = BitConverter.GetBytes(step);
        if (BitConverter.IsLittleEndian) Array.Reverse(msg);
        var hash = HMACSHA1.HashData(key, msg);
        var offset = hash[^1] & 0x0F;
        var bin = ((hash[offset] & 0x7F) << 24) | (hash[offset + 1] << 16) | (hash[offset + 2] << 8) | hash[offset + 3];
        return (bin % 1_000_000).ToString("D6");
    }

    private static byte[] FromBase32(string s)
    {
        var output = new List<byte>();
        int buffer = 0, bits = 0;
        foreach (var ch in s.TrimEnd('=').ToUpperInvariant())
        {
            var v = Alphabet.IndexOf(ch);
            if (v < 0) continue;
            buffer = (buffer << 5) | v;
            bits += 5;
            if (bits >= 8) { output.Add((byte)((buffer >> (bits - 8)) & 0xFF)); bits -= 8; }
        }
        return output.ToArray();
    }
}
