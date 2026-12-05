namespace PersonelImza.Domain;

// ---------- Sabit listeler ----------

/// <summary>Panel kullanıcı rolleri. PlatformAdmin = Comodo; diğerleri müşteri şirketin çalışanları.</summary>
public enum UserRole { PlatformAdmin, Owner, HrManager, Viewer }

/// <summary>Bir belgenin personelden nasıl onaylatılacağı. Hukuki ağırlık yukarıdan aşağı artar.</summary>
public enum SignatureMethod
{
    /// <summary>"Okudum, onaylıyorum" — oturum SMS koduyla doğrulanmış kişiden basit elektronik onay.</summary>
    Approval,
    /// <summary>Belgeye özel SMS koduyla onay (her belge için ayrı kod).</summary>
    SmsOtp,
    /// <summary>Operatör üzerinden mobil imza (5070 s. Kanun güvenli elektronik imza).</summary>
    MobileSignature,
    /// <summary>Nitelikli sertifikalı e-imza (akıllı kart / USB token, CAdES).</summary>
    ESignature,
    /// <summary>Kâğıt üzerinde ıslak imza; personel online okur, İK imzalı kâğıdı aldığını işaretler.</summary>
    WetSignature,
}

public enum ProcessStatus { Sent, Opened, InProgress, AwaitingEmployer, Completed, Cancelled, Rejected }
public enum DocumentStatus { Pending, AwaitingEmployer, Completed, Rejected }
public enum SignerRole { Employee, Employer }
public enum OtpPurpose { Access, Document, Complete }
public enum SignatureRequestStatus { Pending, Signed, Rejected, Expired, Failed }
public enum MessageChannel { Sms, Email }
public enum MessageStatus { Sent, Failed, Simulated }
public enum DemoRequestStatus { New, Contacted, Won, Lost }
public enum FileKind
{
    /// <summary>Tamamlanan sürecin onay tutanağı + belgeler.</summary>
    Dossier,
    /// <summary>PDF kaynaklı belgenin personele özel (kimlik bandı basılmış), donmuş hali.</summary>
    DocumentPdf,
    /// <summary>İK'nın yüklediği ıslak imzalı kâğıt fotoğrafı.</summary>
    WetPhoto,
    /// <summary>Islak imza fotoğraflarından üretilen PDF.</summary>
    WetScanPdf,
    /// <summary>Personelin telefonda parmağıyla çizdiği imza (PNG).</summary>
    HandSignature,
    /// <summary>İşveren yetkilisinin karşı onayda çizdiği imza (PNG); her sayfanın sol altına basılır.</summary>
    EmployerSignature,
    /// <summary>Personelin form adımında yüklediği belge (sabıka kaydı, kimlik vb.). Dosya adı anahtarla başlar.</summary>
    EmployeeUpload,
}

/// <summary>Belge metni sistemde mi yazılıyor, yoksa şirket kendi PDF'ini mi yüklüyor.</summary>
public enum DocumentSource { Text, Pdf }

// ---------- Şirket ve kullanıcılar ----------

public class Company
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public string Name { get; set; } = "";            // Ticari unvan (belgelerde geçer)
    public string ShortName { get; set; } = "";       // SMS'te görünen kısa ad
    public string? TaxNumber { get; set; }
    public string? TaxOffice { get; set; }
    public string? Address { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public bool IsActive { get; set; } = true;
    public int LinkValidDays { get; set; } = 7;
    /// <summary>Linki açmayan / bitirmeyen personele otomatik SMS hatırlatması.</summary>
    public bool AutoReminders { get; set; } = true;
    public string PlanName { get; set; } = "Deneme";
    public DateTime? PlanEndsAt { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class User
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid? CompanyId { get; set; }
    public Company? Company { get; set; }
    public string UserName { get; set; } = "";        // e-posta, küçük harf
    public string FullName { get; set; } = "";
    public string? Phone { get; set; }
    public string? Title { get; set; }                // Unvan (karşı imzada görünür)
    public string? NationalIdProtected { get; set; }  // Mobil/e-imza ile karşı imza için, şifreli
    public UserRole Role { get; set; }
    public bool CanCountersign { get; set; }          // İşveren adına imza yetkisi
    public string PasswordHash { get; set; } = "";
    public string SecurityStamp { get; set; } = Guid.NewGuid().ToString("N");
    public bool IsActive { get; set; } = true;
    public int FailedLoginCount { get; set; }
    public DateTime? LockoutEnd { get; set; }
    public DateTime? LastLoginAt { get; set; }
    public bool MustChangePassword { get; set; }
    public string? TwoFactorSecretProtected { get; set; }
    public bool TwoFactorEnabled { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class RefreshToken
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid UserId { get; set; }
    public User? User { get; set; }
    public Guid FamilyId { get; set; }
    public string TokenHash { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public DateTime? RevokedAt { get; set; }
    public Guid? ReplacedById { get; set; }
    public string? CreatedIp { get; set; }
    public string? UserAgent { get; set; }
}

// ---------- Personel ----------

public class Employee
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid CompanyId { get; set; }
    public string FirstName { get; set; } = "";
    public string LastName { get; set; } = "";
    public string? NationalIdProtected { get; set; }   // T.C. kimlik no, şifreli
    public string? NationalIdHash { get; set; }        // Şirket içinde tekrar kontrolü için HMAC
    public string? NationalIdLast2 { get; set; }       // Maskeli gösterim: *********34
    public string Phone { get; set; } = "";            // 905xxxxxxxxx
    public string? Email { get; set; }
    public string? Position { get; set; }
    public string? Department { get; set; }
    public DateOnly? StartDate { get; set; }
    public bool IsArchived { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public string FullName => $"{FirstName} {LastName}";
}

// ---------- Belgeler ----------

public class DocumentTemplate
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid CompanyId { get; set; }
    public string Code { get; set; } = "";             // İGE-01
    public string Title { get; set; } = "";
    public string? Category { get; set; }
    public SignatureMethod Method { get; set; } = SignatureMethod.Approval;
    public DocumentSource Source { get; set; } = DocumentSource.Text;
    public bool RequiresEmployerSignature { get; set; }
    public string? LegalNote { get; set; }
    public bool IsActive { get; set; } = true;
    public int CurrentVersion { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public List<DocumentVersion> Versions { get; set; } = [];
}

/// <summary>Belge metninin değiştirilemez sürümü. Metin değişirse yeni sürüm açılır; gönderilmiş süreçler eski sürümle kalır.</summary>
public class DocumentVersion
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid TemplateId { get; set; }
    public DocumentTemplate? Template { get; set; }
    public int Version { get; set; }
    public string Content { get; set; } = "";
    public string ContentHash { get; set; } = "";
    /// <summary>PDF kaynaklı belgede yüklenen dosya (metin belgede null).</summary>
    public byte[]? PdfData { get; set; }
    public string? PdfFileName { get; set; }
    public int PageCount { get; set; }
    public DateTime CreatedAt { get; set; }
    public Guid? CreatedById { get; set; }
}

public class DocumentPackage
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid CompanyId { get; set; }
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public bool IsDefault { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public List<DocumentPackageItem> Items { get; set; } = [];
}

public class DocumentPackageItem
{
    public Guid PackageId { get; set; }
    public DocumentPackage? Package { get; set; }
    public Guid TemplateId { get; set; }
    public DocumentTemplate? Template { get; set; }
    public int Order { get; set; }
}

// ---------- İmza süreci ----------

/// <summary>Bir personele gönderilen evrak seti: link, durum ve zaman çizelgesi.</summary>
public class SigningProcess
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid CompanyId { get; set; }
    public Company? Company { get; set; }
    public Guid EmployeeId { get; set; }
    public Employee? Employee { get; set; }
    public Guid? PackageId { get; set; }
    public string PackageName { get; set; } = "";
    public string TokenHash { get; set; } = "";
    public ProcessStatus Status { get; set; } = ProcessStatus.Sent;
    public string PhoneSnapshot { get; set; } = "";
    public string? EmailSnapshot { get; set; }
    public DateTime CreatedAt { get; set; }
    public Guid? CreatedById { get; set; }
    public DateTime ExpiresAt { get; set; }
    public DateTime? OpenedAt { get; set; }
    public DateTime? VerifiedAt { get; set; }
    public DateTime? EmployeeCompletedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public DateTime? CancelledAt { get; set; }
    public string? CancelReason { get; set; }
    public string? SessionTokenHash { get; set; }
    public DateTime? SessionExpiresAt { get; set; }
    public int FailedOtpCount { get; set; }
    public DateTime? LockedAt { get; set; }
    public int ReminderCount { get; set; }
    public int AutoReminderCount { get; set; }
    public DateTime? LastReminderAt { get; set; }
    public string? FormValuesJson { get; set; }            // Personelin doldurduğu alanlar (etiket → değer)
    public DateTime? FormFilledAt { get; set; }
    public List<ProcessDocument> Documents { get; set; } = [];
}

public class ProcessDocument
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid ProcessId { get; set; }
    public SigningProcess? Process { get; set; }
    public Guid TemplateId { get; set; }
    public Guid VersionId { get; set; }
    public int VersionNo { get; set; }
    public int Order { get; set; }
    public string Code { get; set; } = "";
    public string Title { get; set; } = "";
    public SignatureMethod Method { get; set; }
    public DocumentSource Source { get; set; } = DocumentSource.Text;
    public bool RequiresEmployerSignature { get; set; }
    public string RenderedContent { get; set; } = "";   // Personelin bilgileriyle doldurulmuş, donmuş metin
    public string? SourceContent { get; set; }           // Personelin dolduracağı [[alan]]'ları içeren hali (yalnız alan varsa)
    public string ContentHash { get; set; } = "";        // SHA-256(RenderedContent)
    public int PageCount { get; set; }
    public DocumentStatus Status { get; set; } = DocumentStatus.Pending;
    public DateTime? EmployeeSignedAt { get; set; }
    public DateTime? EmployerSignedAt { get; set; }
    public DateTime? RejectedAt { get; set; }
    public string? RejectReason { get; set; }
    public DateTime? WetSignatureReceivedAt { get; set; }
    public string? WetSignatureNote { get; set; }
    public List<SignatureEvidence> Evidences { get; set; } = [];
}

/// <summary>Her onay/imza için hukuki delil kaydı. Silinmez, güncellenmez.</summary>
public class SignatureEvidence
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid ProcessId { get; set; }
    public Guid ProcessDocumentId { get; set; }
    public ProcessDocument? ProcessDocument { get; set; }
    public SignerRole SignerRole { get; set; }
    public string SignerName { get; set; } = "";
    public Guid? SignerUserId { get; set; }
    public SignatureMethod Method { get; set; }
    public DateTime CreatedAt { get; set; }
    public string? Ip { get; set; }
    public string? UserAgent { get; set; }
    public string ContentHash { get; set; } = "";
    public string Statement { get; set; } = "";
    public bool ScrolledToEnd { get; set; }
    public int? ReadSeconds { get; set; }
    public Guid? OtpChallengeId { get; set; }
    public string? Provider { get; set; }
    public string? ProviderTransactionId { get; set; }
    public string? SignatureValue { get; set; }         // CAdES/CMS (base64)
    public string? CertificateSubject { get; set; }
    public string? CertificateSerial { get; set; }
    public string? CertificateIssuer { get; set; }
    public DateTime? CertificateNotAfter { get; set; }
    public bool IsSimulated { get; set; }
    /// <summary>Personel belgeyi onaylamadı (gerekçe Statement alanında).</summary>
    public bool IsRejection { get; set; }
}

public class OtpChallenge
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid ProcessId { get; set; }
    public Guid? ProcessDocumentId { get; set; }
    public OtpPurpose Purpose { get; set; }
    public string CodeHash { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public int Attempts { get; set; }
    public DateTime? ConsumedAt { get; set; }
    public string SentTo { get; set; } = "";             // maskeli
    public string? Ip { get; set; }
}

/// <summary>Mobil imza / e-imza sağlayıcısına giden imza isteği (asenkron).</summary>
public class SignatureRequest
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid ProcessId { get; set; }
    public Guid ProcessDocumentId { get; set; }
    public SignerRole SignerRole { get; set; }
    public Guid? SignerUserId { get; set; }
    public SignatureMethod Method { get; set; }
    public string Provider { get; set; } = "";
    public string? TransactionId { get; set; }
    public SignatureRequestStatus Status { get; set; } = SignatureRequestStatus.Pending;
    public string? Phone { get; set; }
    public string DataHash { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public string? Error { get; set; }
    public string? Ip { get; set; }
    public string? UserAgent { get; set; }
}

public class ProcessFile
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid ProcessId { get; set; }
    public Guid? ProcessDocumentId { get; set; }
    public FileKind Kind { get; set; }
    public string FileName { get; set; } = "";
    public string ContentType { get; set; } = "application/pdf";
    public byte[] Data { get; set; } = [];
    public string Sha256 { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public Guid? CreatedById { get; set; }
}

// ---------- Kayıtlar ve ayarlar ----------

public class MessageLog
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid? CompanyId { get; set; }
    public Guid? ProcessId { get; set; }
    public MessageChannel Channel { get; set; }
    public string To { get; set; } = "";
    public string? Subject { get; set; }
    public string Body { get; set; } = "";               // Doğrulama kodları maskelenerek saklanır
    public MessageStatus Status { get; set; }
    public string Provider { get; set; } = "";
    public string? ProviderMessageId { get; set; }
    public string? Error { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class AuditLog
{
    public long Id { get; set; }
    public Guid? CompanyId { get; set; }
    public DateTime CreatedAt { get; set; }
    public Guid? UserId { get; set; }
    public string? UserName { get; set; }
    public string Action { get; set; } = "";
    public string? Entity { get; set; }
    public string? EntityId { get; set; }
    public string? Details { get; set; }
    public string? Ip { get; set; }
}

public class IntegrationSetting
{
    public string Key { get; set; } = "";
    public string? Value { get; set; }
    public bool IsSecret { get; set; }
    public DateTime UpdatedAt { get; set; }
    public Guid? UpdatedById { get; set; }
}

/// <summary>Tanıtım sitesinden gelen demo/teklif talepleri (satış hunisi).</summary>
public class DemoRequest
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public DateTime CreatedAt { get; set; }
    public string FullName { get; set; } = "";
    public string CompanyName { get; set; } = "";
    public string Phone { get; set; } = "";
    public string? Email { get; set; }
    public string? EmployeeCount { get; set; }
    public string? Message { get; set; }
    public string? Source { get; set; }
    public DemoRequestStatus Status { get; set; } = DemoRequestStatus.New;
    public string? Notes { get; set; }
    public string? Ip { get; set; }
    public DateTime ConsentAt { get; set; }
}
