using Microsoft.EntityFrameworkCore;
using PersonelImza.Domain;

namespace PersonelImza.Application;

public interface IAppDbContext
{
    DbSet<Company> Companies { get; }
    DbSet<User> Users { get; }
    DbSet<RefreshToken> RefreshTokens { get; }
    DbSet<Employee> Employees { get; }
    DbSet<DocumentTemplate> DocumentTemplates { get; }
    DbSet<DocumentVersion> DocumentVersions { get; }
    DbSet<DocumentPackage> DocumentPackages { get; }
    DbSet<DocumentPackageItem> DocumentPackageItems { get; }
    DbSet<SigningProcess> SigningProcesses { get; }
    DbSet<ProcessDocument> ProcessDocuments { get; }
    DbSet<SignatureEvidence> SignatureEvidences { get; }
    DbSet<OtpChallenge> OtpChallenges { get; }
    DbSet<SignatureRequest> SignatureRequests { get; }
    DbSet<ProcessFile> ProcessFiles { get; }
    DbSet<MessageLog> MessageLogs { get; }
    DbSet<AuditLog> AuditLogs { get; }
    DbSet<IntegrationSetting> IntegrationSettings { get; }
    DbSet<DemoRequest> DemoRequests { get; }
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}

public interface ICurrentUser
{
    Guid? Id { get; }
    string? UserName { get; }
    UserRole? Role { get; }
    Guid? CompanyId { get; }
    string? Ip { get; }
    string? UserAgent { get; }
}

public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string hash, string password);
}

public interface ITokenService
{
    (string Token, DateTime ExpiresAt) CreateAccessToken(User user);
    /// <summary>Kriptografik rastgele, URL'de güvenle taşınabilen anahtar.</summary>
    string NewToken(int bytes = 32);
    /// <summary>SHA-256 (hex). Veritabanında yalnız özet saklanır.</summary>
    string Hash(string raw);
    TimeSpan RefreshLifetime { get; }
}

/// <summary>Kişisel ve gizli verilerin şifrelenmesi (AES-256, anahtarlar Data Protection'da).</summary>
public interface ISecretProtector
{
    string Protect(string plain);
    string? Unprotect(string? protectedValue);
    /// <summary>Aynı değeri bulmak için anahtarlı özet (HMAC-SHA256); geri çevrilemez.</summary>
    string Fingerprint(string value);
}

public interface ITwoFactorService
{
    string NewSecret();
    bool Verify(string secret, string? code);
    string OtpAuthUri(string secret, string account);
    string CreateChallenge(Guid userId);
    Guid? ReadChallenge(string? token);
}

public record OutgoingSms(Guid? CompanyId, Guid? ProcessId, string To, string Body, string? StoredBody = null);
public record OutgoingEmail(Guid? CompanyId, Guid? ProcessId, string To, string Subject, string Body, string? AttachmentName = null, byte[]? Attachment = null);

public interface IMessageService
{
    Task<MessageLog> SendSmsAsync(OutgoingSms sms, CancellationToken ct);
    Task<MessageLog?> SendEmailAsync(OutgoingEmail email, CancellationToken ct);
}

// ---------- İmza sağlayıcıları ----------

public record MobileSignInput(string Phone, string? NationalId, string DisplayText, byte[] DataToSign);
public record MobileSignStart(bool Accepted, string? TransactionId, string? Error);
public record SignedResult(SignatureRequestStatus Status, string? SignatureBase64, CertificateInfo? Certificate, string? Error);
public record CertificateInfo(string Subject, string Serial, string Issuer, DateTime NotAfter, string? NationalId, bool IsQualified);

public interface IMobileSignatureProvider
{
    string Name { get; }
    bool IsSimulation { get; }
    Task<MobileSignStart> StartAsync(MobileSignInput input, CancellationToken ct);
    Task<SignedResult> PollAsync(string transactionId, byte[] dataToSign, CancellationToken ct);
}

public interface IMobileSignatureGateway
{
    /// <summary>Ayarlara göre etkin sağlayıcı; tanımlı değilse ve simülasyon kapalıysa null.</summary>
    Task<IMobileSignatureProvider?> ResolveAsync(CancellationToken ct);
}

public record ESignVerification(bool Valid, string? Error, CertificateInfo? Certificate);

public interface IESignatureService
{
    /// <summary>CAdES/CMS (ayrık) imzayı doğrular: imza matematiği, içerik eşleşmesi, sertifika süresi, nitelikli sertifika ve T.C. kimlik eşleşmesi.</summary>
    ESignVerification Verify(byte[] cms, byte[] content, string? expectedNationalId, bool requireQualified);
    /// <summary>Yalnız test/demo: geçici öz-imzalı sertifikayla imza üretir.</summary>
    byte[] SimulateSign(byte[] content, string signerName, string? nationalId);
}

public record DossierDocument(string Code, string Title, int VersionNo, string Method, string Content, string ContentHash, IReadOnlyList<DossierEvidence> Evidences, string? WetNote,
    byte[]? Pdf = null, byte[]? WetScan = null);
public record DossierEvidence(string Signer, string Role, string Method, DateTime At, string? Ip, string? Provider, string? Certificate, bool Simulated);
public record DossierModel(string CompanyName, string CompanyAddress, string EmployeeName, string NationalIdMasked, string Phone, string? Position,
    string PackageName, Guid ProcessId, DateTime SentAt, DateTime? VerifiedAt, DateTime CompletedAt, IReadOnlyList<DossierDocument> Documents,
    byte[]? HandSignature = null, string? HandSignatureHash = null, DateTime? HandSignedAt = null,
    byte[]? EmployerSignature = null, string? EmployerSignerName = null);

/// <summary>Personele özel PDF'in her sayfasının altına basılan kimlik bandı.</summary>
public record IdentityStamp(string CompanyName, string EmployeeName, string NationalId, string? Position, string? StartDate, string DocumentCode, string SentDate);

public interface IPdfService
{
    byte[] Dossier(DossierModel model);
    /// <summary>Yüklenen PDF'i doğrular ve sayfa sayısını döner; bozuk, şifreli veya çok büyükse BadRequestException.</summary>
    int Inspect(byte[] pdf);
    /// <summary>Her sayfanın altına personel ad soyad, T.C. kimlik no, görev ve sayfa bilgisini basar.</summary>
    byte[] StampIdentity(byte[] pdf, IdentityStamp stamp);
    /// <summary>Fotoğrafları (JPEG/PNG) her biri bir A4 sayfa olacak şekilde PDF'e çevirir.</summary>
    byte[] ImagesToPdf(IReadOnlyList<byte[]> images, string title);
}

public record UploadedFile(string FileName, string ContentType, byte[] Data);

public record ImportRow(int Row, string? FirstName, string? LastName, string? NationalId, string? Phone, string? Email, string? Position, string? Department, DateOnly? StartDate);

/// <summary>Excel okuma/yazma (ClosedXML).</summary>
public interface IExcelService
{
    IReadOnlyList<ImportRow> ReadEmployees(byte[] xlsx);
    byte[] EmployeeTemplate();
    byte[] ProcessReport(ReportDto report);
}

public record SmsSettings(string Provider, string? User, string? Password, string? Header, string? ApiKey, string? ApiSecret);
public record SmtpSettings(string? Host, int Port, string? User, string? Password, string? FromEmail, string? FromName);
public record MobileSignSettings(string Provider, string? ApiUrl, string? ApiKey, string? ApiSecret);
public record RuntimeSettings(SmsSettings Sms, SmtpSettings Smtp, MobileSignSettings MobileSign);

public interface ISettingsStore
{
    Task<RuntimeSettings> LoadAsync(CancellationToken ct);
    Task<IReadOnlyList<SettingDto>> ListAsync(CancellationToken ct);
    Task SaveAsync(IReadOnlyDictionary<string, string?> values, Guid? userId, CancellationToken ct);
}

/// <summary>Uygulama ayarları (appsettings "Signing" bölümü).</summary>
public static class EmailMask
{
    /// <summary>"mehmet@ornek.com" → "me***@ornek.com"</summary>
    public static string Mask(string email)
    {
        var at = email.IndexOf('@');
        return at <= 0 ? "***" : email[..Math.Min(2, at)] + "***" + email[at..];
    }
}

public class SigningOptions
{
    /// <summary>Personele giden linkin kök adresi, örn. https://personelimza.com.tr</summary>
    public string PublicBaseUrl { get; set; } = "http://localhost:5173";
    /// <summary>Sağlayıcı tanımlı değilken mobil imza/e-imza/SMS simülasyonuna izin ver (yalnız demo ve geliştirme).</summary>
    public bool AllowSimulation { get; set; }
    /// <summary>Simüle SMS kodunu API yanıtında döndür (yalnız geliştirme/test).</summary>
    public bool ExposeOtp { get; set; }
    /// <summary>E-imzada nitelikli elektronik sertifika (NES) politika kimliği şartı.</summary>
    public bool RequireQualifiedCertificate { get; set; } = true;
    /// <summary>SMS gönderimi açık mı. Kapalıyken davet, doğrulama kodu ve hatırlatmalar yalnız e-postayla gider.</summary>
    public bool SmsEnabled { get; set; }
    public int OtpMinutes { get; set; } = 3;
    public int SessionMinutes { get; set; } = 30;
}

// ---------- Hatalar (API katmanı HTTP durum kodlarına çevirir) ----------

public class AppException(string message) : Exception(message);
public class NotFoundException(string message = "Kayıt bulunamadı.") : AppException(message);
public class ForbiddenException(string message = "Bu işlem için yetkiniz yok.") : AppException(message);
public class UnauthorizedException(string message = "Oturum geçersiz.") : AppException(message);
public class ConflictException(string message) : AppException(message);
public class GoneException(string message) : AppException(message);
public class TooManyException(string message) : AppException(message);
public class BadRequestException(string message, IDictionary<string, string[]>? errors = null) : AppException(message)
{
    public IDictionary<string, string[]>? Errors { get; } = errors;
}

public record Paged<T>(IReadOnlyList<T> Items, int Total, int Page, int PageSize);

public static class Paging
{
    public static (int Page, int Size) Clamp(int? page, int? size, int max = 100) =>
        (Math.Max(1, page ?? 1), Math.Clamp(size ?? 25, 1, max));
}

/// <summary>Kimin hangi şirketin verisine dokunabileceği ve işlem kaydı.</summary>
public class AccessGuard(IAppDbContext db, ICurrentUser me, TimeProvider time)
{
    public Guid UserId => me.Id ?? throw new UnauthorizedException();
    public UserRole Role => me.Role ?? throw new UnauthorizedException();
    public string? Ip => me.Ip;
    public string? UserAgent => me.UserAgent;
    public bool IsPlatformAdmin => me.Role == UserRole.PlatformAdmin;

    /// <summary>Müşteri şirket kimliği. Platform yöneticisinin şirket verisine erişimi yoktur (KVKK: veri sorumlusu müşteridir).</summary>
    public Guid CompanyId => me.CompanyId ?? throw new ForbiddenException("Bu işlem bir şirket hesabıyla yapılabilir.");

    public DateTime Now => time.GetUtcNow().UtcDateTime;

    public void RequireRole(params UserRole[] roles)
    {
        if (!roles.Contains(Role)) throw new ForbiddenException();
    }

    public void Audit(string action, string? entity = null, object? entityId = null, string? details = null, Guid? companyId = null) =>
        db.AuditLogs.Add(new AuditLog
        {
            CompanyId = companyId ?? me.CompanyId,
            CreatedAt = Now,
            UserId = me.Id,
            UserName = me.UserName,
            Action = action,
            Entity = entity,
            EntityId = entityId?.ToString(),
            Details = details is { Length: > 2000 } ? details[..2000] : details,
            Ip = me.Ip,
        });
}

public static class Text
{
    public static string? Clean(string? s, int max)
    {
        if (string.IsNullOrWhiteSpace(s)) return null;
        s = s.Trim();
        return s.Length > max ? s[..max] : s;
    }

    public static string Required(string? s, int max, string field) =>
        Clean(s, max) ?? throw new BadRequestException($"{field} zorunludur.", new Dictionary<string, string[]> { [field] = [$"{field} zorunludur."] });

    public static string? Email(string? s)
    {
        var v = Clean(s, 254)?.ToLowerInvariant();
        if (v is null) return null;
        var at = v.IndexOf('@');
        if (at < 1 || at != v.LastIndexOf('@') || v.IndexOf('.', at) < at + 2 || v.EndsWith('.') || v.Any(char.IsWhiteSpace))
            throw new BadRequestException($"Geçersiz e-posta: {v}");
        return v;
    }

    public static string PhoneRequired(string? s) =>
        Phone.Normalize(s) ?? throw new BadRequestException("Geçerli bir cep telefonu girin (05xx xxx xx xx).");

    public static string? PhoneOptional(string? s) =>
        string.IsNullOrWhiteSpace(s) ? null : Phone.Normalize(s) ?? throw new BadRequestException($"Geçersiz telefon: {s}");

    public static string Sha256(string s) =>
        Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(s)));

    public static string Sha256(byte[] b) => Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(b));
}
