using PersonelImza.Domain;

namespace PersonelImza.Application;

// ---------- Kimlik ----------
public record LoginRequest(string? UserName, string? Password);
public record TwoFactorLoginRequest(string? ChallengeToken, string? Code);
public record LoginResponse(bool RequiresTwoFactor, string? ChallengeToken, AuthResult? Auth);
public record AuthResult(string AccessToken, DateTime AccessTokenExpiresAt, string RefreshToken, DateTime RefreshTokenExpiresAt, UserDto User);
public record ChangePasswordRequest(string? CurrentPassword, string? NewPassword);
public record TwoFactorSetupDto(string Secret, string OtpAuthUri);
public record TwoFactorCodeRequest(string? Code, string? Password);

public record UserDto(Guid Id, string UserName, string FullName, string? Phone, string? Title, UserRole Role, bool CanCountersign, bool HasNationalId,
    bool IsActive, bool TwoFactorEnabled, DateTime? LastLoginAt, DateTime? LockoutEnd, bool MustChangePassword, Guid? CompanyId, string? CompanyName, DateTime CreatedAt);
public record CreateUserRequest(string? UserName, string? FullName, string? Phone, string? Title, string? NationalId, UserRole Role, bool CanCountersign, string? Password);
public record UpdateUserRequest(string? FullName, string? Phone, string? Title, string? NationalId, UserRole Role, bool CanCountersign, bool IsActive);
public record ResetPasswordRequest(string? NewPassword);

// ---------- Şirket ----------
public record CompanyDto(Guid Id, string Name, string ShortName, string? TaxNumber, string? TaxOffice, string? Address, string? Phone, string? Email,
    bool IsActive, int LinkValidDays, bool AutoReminders, string PlanName, DateTime? PlanEndsAt, DateTime CreatedAt, int UserCount, int ProcessCount);
public record CompanyRequest(string? Name, string? ShortName, string? TaxNumber, string? TaxOffice, string? Address, string? Phone, string? Email,
    int? LinkValidDays, string? PlanName, DateTime? PlanEndsAt, bool IsActive);
public record CreateCompanyRequest(CompanyRequest Company, string? OwnerEmail, string? OwnerName, string? OwnerPassword, bool InstallLibrary);
public record CompanyProfileRequest(string? Name, string? ShortName, string? TaxNumber, string? TaxOffice, string? Address, string? Phone, string? Email, int? LinkValidDays, bool? AutoReminders);

// ---------- Personel ----------
public record EmployeeDto(Guid Id, string FirstName, string LastName, string FullName, string NationalIdMasked, string Phone, string PhoneDisplay, string? Email,
    string? Position, string? Department, DateOnly? StartDate, bool IsArchived, DateTime CreatedAt, ProcessStatus? LastProcessStatus, Guid? LastProcessId);
public record EmployeeRequest(string? FirstName, string? LastName, string? NationalId, string? Phone, string? Email, string? Position, string? Department, DateOnly? StartDate);

// ---------- Belgeler ----------
public record TemplateListItem(Guid Id, string Code, string Title, string? Category, SignatureMethod Method, DocumentSource Source, bool RequiresEmployerSignature,
    string? LegalNote, bool IsActive, int CurrentVersion, int PageCount, DateTime UpdatedAt);
public record TemplateDto(Guid Id, string Code, string Title, string? Category, SignatureMethod Method, DocumentSource Source, bool RequiresEmployerSignature,
    string? LegalNote, bool IsActive, int CurrentVersion, string Content, string ContentHash, int PageCount, string? PdfFileName, IReadOnlyList<VersionInfo> Versions);
public record VersionInfo(int Version, string ContentHash, int PageCount, string? PdfFileName, DateTime CreatedAt);
public record TemplateRequest(string? Code, string? Title, string? Category, SignatureMethod Method, bool RequiresEmployerSignature, string? LegalNote, bool IsActive, string? Content);
public record FieldInfo(string Key, string Label);
public record PreviewRequest(string? Content, Guid? EmployeeId);

public record PackageDto(Guid Id, string Name, string? Description, bool IsDefault, bool IsActive, IReadOnlyList<PackageItemDto> Items, int PageCount);
public record PackageItemDto(Guid TemplateId, string Code, string Title, SignatureMethod Method, int Order);
public record PackageRequest(string? Name, string? Description, bool IsDefault, bool IsActive, IReadOnlyList<Guid>? TemplateIds);

// ---------- Süreçler (panel) ----------
public record ProcessListItem(Guid Id, Guid EmployeeId, string EmployeeName, string? Position, string PackageName, ProcessStatus Status,
    int DocumentCount, int CompletedCount, int EmployeeDoneCount, DateTime CreatedAt, DateTime ExpiresAt, DateTime? CompletedAt, bool IsExpired, bool IsLocked);
public record ProcessDetail(Guid Id, EmployeeDto Employee, string PackageName, ProcessStatus Status, DateTime CreatedAt, DateTime ExpiresAt, DateTime? OpenedAt,
    DateTime? VerifiedAt, DateTime? EmployeeCompletedAt, DateTime? CompletedAt, DateTime? CancelledAt, string? CancelReason, bool IsExpired, bool IsLocked,
    int ReminderCount, bool HasPdf, IReadOnlyList<ProcessDocumentDto> Documents, IReadOnlyList<MessageDto> Messages, Guid? HandSignatureFileId, Guid? EmployerSignatureFileId = null, IReadOnlyList<UploadDto>? Uploads = null);
public record ProcessDocumentDto(Guid Id, int Order, string Code, string Title, int VersionNo, SignatureMethod Method, DocumentSource Source, bool RequiresEmployerSignature,
    DocumentStatus Status, int PageCount, string ContentHash, DateTime? EmployeeSignedAt, DateTime? EmployerSignedAt, string? WetSignatureNote,
    DateTime? RejectedAt, string? RejectReason, IReadOnlyList<EvidenceDto> Evidences, IReadOnlyList<FileDto> Files);
public record FileDto(Guid Id, FileKind Kind, string FileName, string ContentType, int Size, string Sha256, DateTime CreatedAt);
public record EvidenceDto(Guid Id, SignerRole SignerRole, string SignerName, SignatureMethod Method, DateTime CreatedAt, string? Ip, string? UserAgent,
    string ContentHash, string Statement, bool ScrolledToEnd, int? ReadSeconds, string? Provider, string? ProviderTransactionId,
    string? CertificateSubject, string? CertificateSerial, string? CertificateIssuer, bool IsSimulated, bool IsRejection);
public record CreateProcessRequest(Guid EmployeeId, Guid PackageId, bool SendSms, bool SendEmail);
public record CreatedProcess(Guid Id, string Link, MessageDto? Sms);
public record CancelRequest(string? Reason);
public record WetSignatureRequest(string? Note);
public record CountersignStart(Guid RequestId, string Method, string? DataToSignBase64, string Message);
public record CountersignApproval(string? Password, string? Signature = null);
public record ESignSubmit(string? SignatureBase64);

public record MessageDto(Guid Id, MessageChannel Channel, string To, string? Subject, string Body, MessageStatus Status, string Provider, string? Error, DateTime CreatedAt);

// ---------- Personel imza ekranı (herkese açık, linkle) ----------
public record SignIntro(string CompanyName, string EmployeeFirstName, string PhoneMasked, int DocumentCount, int PageCount, ProcessStatus Status,
    bool IsExpired, bool IsLocked, DateTime ExpiresAt, bool ByEmail = false);
public record OtpSent(string SentTo, int ExpiresInSeconds, int ResendInSeconds, string? DevCode);
public record VerifyRequest(string? Code);
public record SignSession(string SessionToken, int ExpiresInSeconds);
public record SignOverview(string CompanyName, string EmployeeName, string PackageName, ProcessStatus Status, DateTime? EmployeeCompletedAt,
    bool CanComplete, bool HasPdf, IReadOnlyList<SignDocumentDto> Documents, IReadOnlyList<FormFieldDto> Form, bool FormDone, bool FormLocked, IReadOnlyList<UploadDto>? Uploads = null);
public record UploadDto(string Key, string Label, Guid? FileId, string? FileName, string? ContentType, int Size, DateTime? UploadedAt);
public record FormFieldDto(string Label, bool Multiline, string? Value, IReadOnlyList<string> Documents, bool IsDate = false);
public record FormRequest(Dictionary<string, string?>? Values);
public record SignDocumentDto(Guid Id, int Order, string Code, string Title, SignatureMethod Method, string MethodLabel, DocumentSource Source, bool RequiresEmployerSignature,
    int PageCount, bool EmployeeDone, DocumentStatus Status, DateTime? EmployeeSignedAt, string? Content, string ContentHash, string? LegalNote, string? RejectReason);
public record ApproveRequest(bool ReadToEnd, int? ReadSeconds, string? Code);
public record RejectRequest(string? Reason);
/// <summary>Son onay: SMS kodu + telefonda çizilen imza (PNG, base64 ya da data URL).</summary>
public record CompleteRequest(string? Code, string? Signature);
public record BulkProcessRequest(IReadOnlyList<Guid>? EmployeeIds, Guid PackageId, bool SendSms, bool SendEmail);
public record BulkProcessResult(Guid EmployeeId, string EmployeeName, bool Success, Guid? ProcessId, string? Error);
public record ImportRowResult(int Row, string Name, string? Phone, string? Error);
public record ImportResult(int Total, int Valid, int Created, bool DryRun, IReadOnlyList<ImportRowResult> Rows);
public record ReportDto(DateTime From, DateTime To, int Sent, int Completed, int Rejected, int Pending, int AwaitingEmployer, double? AvgHoursToComplete,
    IReadOnlyList<PendingRow> PendingList, IReadOnlyList<DocStat> Documents);
public record PendingRow(Guid ProcessId, string EmployeeName, string? Position, string? Phone, ProcessStatus Status, int Done, int Total, int DaysWaiting,
    DateTime SentAt, DateTime ExpiresAt, bool Opened, int Reminders, string? Rejection);
public record DocStat(string Code, string Title, int Sent, int Approved, int Rejected, double? AvgReadSeconds);
public record MobileSignStartRequest(string? Phone);
public record SignRequestStatusDto(Guid RequestId, SignatureRequestStatus Status, string? Error, bool IsSimulation, string Message);
public record ESignData(string DataBase64, string ContentHash, string FileName);

// ---------- Diğer ----------
public record DashboardDto(int Employees, int ActiveProcesses, int AwaitingEmployer, int Rejected, int CompletedThisMonth, int PagesSigned, int ExpiringSoon,
    IReadOnlyList<ProcessListItem> Recent, IReadOnlyList<DailyCount> Last30Days);
public record DailyCount(DateOnly Day, int Completed, int Sent);
public record AuditDto(long Id, DateTime CreatedAt, string? UserName, string Action, string? Entity, string? EntityId, string? Details, string? Ip);
public record SettingDto(string Key, string Group, string Label, bool IsSecret, string? Value, bool HasValue, string? Hint, DateTime? UpdatedAt);
public record SettingsSaveRequest(Dictionary<string, string?> Values);
public record DemoRequestCreate(string? FullName, string? CompanyName, string? Phone, string? Email, string? EmployeeCount, string? Message, string? Source, bool Consent, string? Website);
public record DemoRequestDto(Guid Id, DateTime CreatedAt, string FullName, string CompanyName, string Phone, string? Email, string? EmployeeCount,
    string? Message, string? Source, DemoRequestStatus Status, string? Notes);
public record DemoRequestUpdate(DemoRequestStatus Status, string? Notes);
public record SetupStatus(bool SmsConfigured, string SmsProvider, bool MobileSignConfigured, string MobileSignProvider, bool EmailConfigured, bool SimulationAllowed, bool SmsEnabled = false);

public record EmployeeFileDto(Guid FileId, Guid ProcessId, string PackageName, string Key, string Label, string FileName, string ContentType, int Size, DateTime UploadedAt);
