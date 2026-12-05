using Microsoft.EntityFrameworkCore;
using PersonelImza.Domain;

namespace PersonelImza.Application;

/// <summary>
/// Personelin SMS'teki linkten açtığı ekran. Kimlik: linkteki gizli anahtar + telefona gelen kod.
/// Kod doğrulanınca kısa ömürlü bir oturum anahtarı verilir (X-Sign-Session başlığı).
/// </summary>
public class SigningService(IAppDbContext db, ITokenService tokens, OtpService otp, SignatureEngine engine, ICurrentUser me, SigningOptions options, TimeProvider time)
{
    private DateTime Now => time.GetUtcNow().UtcDateTime;

    private async Task<SigningProcess> LoadAsync(string token, bool includeDocs, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(token) || token.Length is < 20 or > 100) throw new NotFoundException("Link geçersiz.");
        var hash = tokens.Hash(token);
        var q = db.SigningProcesses.IgnoreQueryFilters().Include(p => p.Company).Include(p => p.Employee).Where(p => p.TokenHash == hash);
        if (includeDocs) q = q.Include(p => p.Documents);
        var p = await q.FirstOrDefaultAsync(ct) ?? throw new NotFoundException("Link geçersiz veya yenilenmiş. İK biriminden güncel linki isteyin.");
        if (p.Company is not { IsActive: true }) throw new GoneException("Bu link artık kullanılamıyor.");
        return p;
    }

    private void EnsureUsable(SigningProcess p, bool allowCompleted = false)
    {
        if (p.Status == ProcessStatus.Cancelled) throw new GoneException("Bu evrak süreci iptal edildi.");
        if (p.LockedAt is not null) throw new GoneException("Çok fazla hatalı deneme nedeniyle link kilitlendi. İK biriminden yeni link isteyin.");
        if (p.ExpiresAt < Now) throw new GoneException("Linkin süresi doldu. İK biriminden yeni link isteyin.");
        if (!allowCompleted && p.EmployeeCompletedAt is not null) throw new ConflictException("Evraklarınızı zaten tamamladınız.");
    }

    private async Task<SigningProcess> SessionAsync(string token, string? session, bool allowCompleted, CancellationToken ct)
    {
        var p = await LoadAsync(token, includeDocs: true, ct);
        EnsureUsable(p, allowCompleted);
        if (string.IsNullOrEmpty(session) || p.SessionTokenHash is null || p.SessionExpiresAt < Now ||
            !System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(
                System.Text.Encoding.ASCII.GetBytes(tokens.Hash(session)), System.Text.Encoding.ASCII.GetBytes(p.SessionTokenHash)))
            throw new UnauthorizedException("Oturumunuzun süresi doldu. Telefonunuza gelecek kodla yeniden giriş yapın.");
        p.SessionExpiresAt = Now.AddMinutes(options.SessionMinutes); // kayan süre
        return p;
    }

    private Signer EmployeeSigner(SigningProcess p) =>
        new(SignerRole.Employee, p.Employee!.FullName, null, p.PhoneSnapshot, engine.NationalIdOf(p.Employee), me.Ip, me.UserAgent);

    // ---------- Giriş ----------

    public async Task<SignIntro> IntroAsync(string token, CancellationToken ct)
    {
        var p = await LoadAsync(token, includeDocs: true, ct);
        if (p.OpenedAt is null && p.Status != ProcessStatus.Cancelled)
        {
            p.OpenedAt = Now;
            if (p.Status == ProcessStatus.Sent) p.Status = ProcessStatus.Opened;
            db.AuditLogs.Add(new AuditLog { CompanyId = p.CompanyId, CreatedAt = Now, Action = "sign.opened", Entity = "SigningProcess", EntityId = p.Id.ToString(), Ip = me.Ip, Details = Text.Clean(me.UserAgent, 300) });
            await db.SaveChangesAsync(ct);
        }
        return new SignIntro(p.Company!.Name, p.Employee!.FirstName, options.SmsEnabled ? Phone.Mask(p.PhoneSnapshot) : EmailMask.Mask(p.EmailSnapshot ?? ""),
            p.Documents.Count, p.Documents.Sum(d => d.PageCount), p.Status, p.ExpiresAt < Now, p.LockedAt is not null, p.ExpiresAt, !options.SmsEnabled);
    }

    public async Task<OtpSent> SendAccessCodeAsync(string token, CancellationToken ct)
    {
        var p = await LoadAsync(token, includeDocs: false, ct);
        EnsureUsable(p, allowCompleted: true);
        return await otp.IssueAsync(p, OtpPurpose.Access, null, p.Company!.ShortName, me.Ip, ct);
    }

    public async Task<SignSession> VerifyAccessAsync(string token, VerifyRequest req, CancellationToken ct)
    {
        var p = await LoadAsync(token, includeDocs: false, ct);
        EnsureUsable(p, allowCompleted: true);
        await otp.VerifyAsync(p, OtpPurpose.Access, null, req.Code, ct);
        var session = tokens.NewToken(32);
        p.SessionTokenHash = tokens.Hash(session);
        p.SessionExpiresAt = Now.AddMinutes(options.SessionMinutes);
        p.VerifiedAt ??= Now;
        db.AuditLogs.Add(new AuditLog { CompanyId = p.CompanyId, CreatedAt = Now, Action = "sign.verified", Entity = "SigningProcess", EntityId = p.Id.ToString(), Ip = me.Ip, Details = Text.Clean(me.UserAgent, 300) });
        await db.SaveChangesAsync(ct);
        return new SignSession(session, options.SessionMinutes * 60);
    }

    // ---------- Belgeler ----------

    public async Task<SignOverview> OverviewAsync(string token, string? session, CancellationToken ct)
    {
        var p = await SessionAsync(token, session, allowCompleted: true, ct);
        await db.SaveChangesAsync(ct);
        var notes = await db.DocumentTemplates.IgnoreQueryFilters().Where(t => p.Documents.Select(d => d.TemplateId).Contains(t.Id))
            .ToDictionaryAsync(t => t.Id, t => t.LegalNote, ct);
        var hasPdf = await db.ProcessFiles.AnyAsync(f => f.ProcessId == p.Id && f.Kind == FileKind.Dossier, ct);
        var docs = p.Documents.OrderBy(d => d.Order).Select(d => new SignDocumentDto(d.Id, d.Order, d.Code, d.Title, d.Method, Methods.Label(d.Method), d.Source,
            d.RequiresEmployerSignature, d.PageCount, d.EmployeeSignedAt is not null, d.Status, d.EmployeeSignedAt,
            d.Source == DocumentSource.Pdf ? null : d.RenderedContent, d.ContentHash,
            notes.GetValueOrDefault(d.TemplateId), d.RejectReason)).ToList();
        var form = FormOf(p);
        var uploads = EmployeeUploads.Required(p) ? await EmployeeUploads.ListAsync(db, p.Id, ct) : [];
        var formDone = (form.Count == 0 || p.FormFilledAt is not null) && uploads.All(u => u.FileId is not null);
        return new SignOverview(p.Company!.Name, p.Employee!.FullName, p.PackageName, p.Status, p.EmployeeCompletedAt,
            p.EmployeeCompletedAt is null && docs.All(d => d.EmployeeDone), hasPdf, docs, form, formDone, FormLocked(p), uploads);
    }

    // ---------- Doldurulacak alanlar ----------

    private static Dictionary<string, string> FormValues(SigningProcess p) =>
        string.IsNullOrEmpty(p.FormValuesJson) ? [] : System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string>>(p.FormValuesJson) ?? [];

    /// <summary>Alan içeren bir belge onaylandıktan sonra bilgiler değiştirilemez (onaylanan metin donmuştur).</summary>
    private static bool FormLocked(SigningProcess p) => p.Documents.Any(d => d.SourceContent is not null && d.EmployeeSignedAt is not null);

    private List<FormFieldDto> FormOf(SigningProcess p)
    {
        var saved = FormValues(p);
        var system = DocumentService.Values(p.Company!, p.Employee!, p.CreatedAt);
        var result = new List<FormFieldDto>();
        foreach (var d in p.Documents.Where(d => d.SourceContent is not null).OrderBy(d => d.Order))
            foreach (var f in FormFields.Parse(d.SourceContent))
            {
                var i = result.FindIndex(r => r.Label == f.Label);
                if (i >= 0) { result[i] = result[i] with { Documents = [.. result[i].Documents, d.Code] }; continue; }
                var value = saved.GetValueOrDefault(f.Label) ?? (f.Prefill is { } k ? system.GetValueOrDefault(k) : null);
                result.Add(new FormFieldDto(f.Label, f.Multiline, value, [d.Code], f.IsDate));
            }
        return result;
    }

    public async Task<SignOverview> SaveFormAsync(string token, string? session, FormRequest req, CancellationToken ct)
    {
        var p = await SessionAsync(token, session, false, ct);
        if (FormLocked(p)) throw new ConflictException("Bilgilerin geçtiği belgeyi onayladınız; bilgiler artık değiştirilemez. Hata varsa İK birimine bildirin.");
        var fields = p.Documents.Where(d => d.SourceContent is not null).SelectMany(d => FormFields.Parse(d.SourceContent)).DistinctBy(f => f.Label).ToList();
        if (fields.Count == 0) throw new BadRequestException("Bu evrak setinde doldurulacak alan yok.");
        var input = req.Values ?? [];
        var values = new Dictionary<string, string>();
        var missing = new List<string>();
        foreach (var f in fields)
        {
            var v = input.GetValueOrDefault(f.Label)?.Trim();
            if (string.IsNullOrEmpty(v)) { missing.Add(f.Label); continue; }
            if (v.Length > (f.Multiline ? FormFields.MaxLongLength : FormFields.MaxLength)) throw new BadRequestException($"\"{f.Label}\" çok uzun.");
            if (v.Any(c => char.IsControl(c) && c != '\n' && c != '\r')) throw new BadRequestException($"\"{f.Label}\" geçersiz karakter içeriyor.");
            if (f.IsDate && !DateOnly.TryParseExact(v, "dd.MM.yyyy", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out _))
                throw new BadRequestException($"\"{f.Label}\" gg.aa.yyyy biçiminde bir tarih olmalı.");
            values[f.Label] = f.Multiline ? v.ReplaceLineEndings("\n") : v;
        }
        if (missing.Count > 0) throw new BadRequestException("Doldurulmamış alanlar: " + string.Join(", ", missing));
        var missingUploads = await EmployeeUploads.MissingAsync(db, p, ct);
        if (missingUploads.Count > 0) throw new BadRequestException("Yüklenmemiş belgeler: " + string.Join(", ", missingUploads));
        p.FormValuesJson = System.Text.Json.JsonSerializer.Serialize(values);
        p.FormFilledAt = Now;
        foreach (var d in p.Documents.Where(d => d.SourceContent is not null))
        {
            d.RenderedContent = FormFields.Fill(d.SourceContent!, values);
            d.ContentHash = Text.Sha256(d.RenderedContent);
            d.PageCount = DocumentText.PageCount(d.RenderedContent);
        }
        db.AuditLogs.Add(new AuditLog { CompanyId = p.CompanyId, CreatedAt = Now, Action = "sign.form.saved", Entity = "SigningProcess", EntityId = p.Id.ToString(), Ip = me.Ip,
            Details = Text.Clean(string.Join("; ", values.Select(kv => $"{kv.Key}: {kv.Value}")), 2000) });
        await db.SaveChangesAsync(ct);
        return await OverviewAsync(token, session, ct);
    }

    /// <summary>Zorunlu belgelerden birini yükler; aynı belge yeniden yüklenirse eskisinin yerine geçer.</summary>
    public async Task<SignOverview> UploadAsync(string token, string? session, string key, UploadedFile file, CancellationToken ct)
    {
        var p = await SessionAsync(token, session, false, ct);
        if (!EmployeeUploads.Required(p)) throw new BadRequestException("Bu evrak setinde belge yükleme istenmiyor.");
        var item = RequiredUploads.Find(key) ?? throw new NotFoundException("Böyle bir belge istenmiyor.");
        if (file.Data.Length == 0) throw new BadRequestException("Dosya boş.");
        if (file.Data.Length > RequiredUploads.MaxBytes) throw new BadRequestException("Dosya en fazla 10 MB olabilir.");
        var type = RequiredUploads.ContentType(file.Data) ?? throw new BadRequestException("Yalnız fotoğraf (JPEG, PNG) veya PDF yüklenebilir.");
        var old = await db.ProcessFiles.Where(f => f.ProcessId == p.Id && f.Kind == FileKind.EmployeeUpload).ToListAsync(ct);
        foreach (var f in old.Where(f => RequiredUploads.KeyOf(f.FileName) == key)) db.ProcessFiles.Remove(f);
        var ext = type switch { "image/png" => "png", "application/pdf" => "pdf", _ => "jpg" };
        var hash = Text.Sha256(file.Data);
        db.ProcessFiles.Add(new ProcessFile
        {
            ProcessId = p.Id, Kind = FileKind.EmployeeUpload, FileName = $"{key}-{Slug(p.Employee!.FullName)}.{ext}",
            ContentType = type, Data = file.Data, Sha256 = hash, CreatedAt = Now,
        });
        db.AuditLogs.Add(new AuditLog { CompanyId = p.CompanyId, CreatedAt = Now, Action = "sign.upload", Entity = "SigningProcess", EntityId = p.Id.ToString(), Ip = me.Ip,
            Details = $"{item.Label}: {file.Data.Length / 1024} KB, SHA-256 {hash[..16]}…" });
        await db.SaveChangesAsync(ct);
        return await OverviewAsync(token, session, ct);
    }

    private static string Slug(string s)
    {
        var map = new Dictionary<char, string> { ['ç'] = "c", ['ğ'] = "g", ['ı'] = "i", ['ö'] = "o", ['ş'] = "s", ['ü'] = "u", ['Ç'] = "c", ['Ğ'] = "g", ['İ'] = "i", ['Ö'] = "o", ['Ş'] = "s", ['Ü'] = "u" };
        var sb = new System.Text.StringBuilder();
        foreach (var c in s) sb.Append(map.TryGetValue(c, out var r) ? r : char.IsLetterOrDigit(c) && c < 128 ? char.ToLowerInvariant(c).ToString() : "-");
        return System.Text.RegularExpressions.Regex.Replace(sb.ToString(), "-+", "-").Trim('-');
    }

    public async Task<OtpSent> SendDocumentCodeAsync(string token, string? session, Guid docId, CancellationToken ct)
    {
        var p = await SessionAsync(token, session, false, ct);
        var d = Doc(p, docId);
        if (d.Method != SignatureMethod.SmsOtp) throw new BadRequestException("Bu belge SMS koduyla onaylanmaz.");
        return await otp.IssueAsync(p, OtpPurpose.Document, d, p.Company!.ShortName, me.Ip, ct);
    }

    /// <summary>"Okudum, onaylıyorum", SMS kodlu onay ve ıslak imzalı belgede okuma beyanı.</summary>
    public async Task<SignOverview> ApproveAsync(string token, string? session, Guid docId, ApproveRequest req, CancellationToken ct)
    {
        var p = await SessionAsync(token, session, false, ct);
        var d = Doc(p, docId);
        if (d.EmployeeSignedAt is not null) throw new ConflictException("Bu belgeyi zaten onayladınız.");
        if (!req.ReadToEnd) throw new BadRequestException("Onaylamadan önce belgeyi sonuna kadar okuyun.");
        if (d.SourceContent is not null && p.FormFilledAt is null) throw new BadRequestException("Önce belgedeki boş alanları doldurun.");
        if ((await EmployeeUploads.MissingAsync(db, p, ct)).Count > 0) throw new BadRequestException("Önce istenen belgeleri (sabıka kaydı, kimlik vb.) yükleyin.");
        Guid? otpId = null;
        switch (d.Method)
        {
            case SignatureMethod.Approval:
            case SignatureMethod.WetSignature:
                break;
            case SignatureMethod.SmsOtp:
                otpId = (await otp.VerifyAsync(p, OtpPurpose.Document, d.Id, req.Code, ct)).Id;
                break;
            default:
                throw new BadRequestException($"Bu belge {Methods.Label(d.Method)} ile imzalanmalı.");
        }
        var statement = d.Method == SignatureMethod.WetSignature
            ? "Bu belgeyi okudum; ıslak imzayla imzalayacağımı biliyorum."
            : SignatureEngine.EmployeeStatement;
        engine.RecordEvidence(p, d, EmployeeSigner(p), d.Method == SignatureMethod.WetSignature ? SignatureMethod.Approval : d.Method, statement,
            scrolled: true, readSeconds: req.ReadSeconds, otpId: otpId);
        await db.SaveChangesAsync(ct);
        return await OverviewAsync(token, session, ct);
    }

    /// <summary>
    /// Personel belgeyi onaylamaz ve gerekçesini yazar. Kayıt delil olarak saklanır, süreç "Reddedildi" durumuna geçer;
    /// personel fikrini değiştirirse aynı belgeyi sonradan onaylayabilir.
    /// </summary>
    public async Task<SignOverview> RejectAsync(string token, string? session, Guid docId, RejectRequest req, CancellationToken ct)
    {
        var p = await SessionAsync(token, session, false, ct);
        var d = Doc(p, docId);
        if (d.EmployeeSignedAt is not null) throw new ConflictException("Onayladığınız belge reddedilemez. İK birimiyle görüşün.");
        var reason = Text.Clean(req.Reason, 500);
        if (reason is null || reason.Length < 5) throw new BadRequestException("Lütfen neden onaylamadığınızı kısaca yazın.");
        d.RejectedAt = Now;
        d.RejectReason = reason;
        d.Status = DocumentStatus.Rejected;
        p.Status = ProcessStatus.Rejected;
        db.SignatureEvidences.Add(new SignatureEvidence
        {
            ProcessId = p.Id, ProcessDocumentId = d.Id, SignerRole = SignerRole.Employee, SignerName = p.Employee!.FullName, Method = d.Method,
            CreatedAt = Now, Ip = me.Ip, UserAgent = Text.Clean(me.UserAgent, 300), ContentHash = d.ContentHash,
            Statement = "Onaylamadı. Gerekçe: " + reason, ScrolledToEnd = false, IsRejection = true,
        });
        db.AuditLogs.Add(new AuditLog { CompanyId = p.CompanyId, CreatedAt = Now, Action = "sign.rejected", Entity = "SigningProcess", EntityId = p.Id.ToString(), Ip = me.Ip, Details = $"{d.Code}: {reason}" });
        await db.SaveChangesAsync(ct);
        return await OverviewAsync(token, session, ct);
    }

    // ---------- Mobil imza ----------

    public async Task<SignRequestStatusDto> StartMobileAsync(string token, string? session, Guid docId, CancellationToken ct)
    {
        var p = await SessionAsync(token, session, false, ct);
        var d = Doc(p, docId);
        if (d.Method != SignatureMethod.MobileSignature) throw new BadRequestException("Bu belge mobil imzayla imzalanmaz.");
        if (d.EmployeeSignedAt is not null) throw new ConflictException("Bu belgeyi zaten imzaladınız.");
        var req = await engine.StartMobileAsync(p, d, EmployeeSigner(p), p.Company!.Name, ct);
        return Status(req);
    }

    public async Task<SignRequestStatusDto> MobileStatusAsync(string token, string? session, Guid docId, Guid requestId, CancellationToken ct)
    {
        var p = await SessionAsync(token, session, false, ct);
        var d = Doc(p, docId);
        var req = await db.SignatureRequests.FirstOrDefaultAsync(r => r.Id == requestId && r.ProcessDocumentId == d.Id && r.SignerRole == SignerRole.Employee, ct)
                  ?? throw new NotFoundException("İmza isteği bulunamadı.");
        req = await engine.PollMobileAsync(p, d, req, EmployeeSigner(p), p.Company!.Name, ct);
        return Status(req);
    }

    // ---------- E-imza ----------

    public async Task<ESignData> ESignDataAsync(string token, string? session, Guid docId, CancellationToken ct)
    {
        var p = await SessionAsync(token, session, false, ct);
        var d = Doc(p, docId);
        if (d.Method != SignatureMethod.ESignature) throw new BadRequestException("Bu belge e-imzayla imzalanmaz.");
        await db.SaveChangesAsync(ct);
        return new ESignData(Convert.ToBase64String(await engine.PayloadAsync(d, p.Company!.Name, ct)), d.ContentHash, SignatureEngine.PayloadFileName(d));
    }

    public async Task<SignOverview> SubmitESignAsync(string token, string? session, Guid docId, ESignSubmit req, bool simulate, CancellationToken ct)
    {
        var p = await SessionAsync(token, session, false, ct);
        var d = Doc(p, docId);
        if (d.Method != SignatureMethod.ESignature) throw new BadRequestException("Bu belge e-imzayla imzalanmaz.");
        await engine.SubmitESignAsync(p, d, EmployeeSigner(p), p.Company!.Name, req.SignatureBase64, simulate, ct);
        return await OverviewAsync(token, session, ct);
    }

    // ---------- Tamamlama ----------

    public async Task<OtpSent> SendCompleteCodeAsync(string token, string? session, CancellationToken ct)
    {
        var p = await SessionAsync(token, session, false, ct);
        if (p.Documents.Any(d => d.EmployeeSignedAt is null)) throw new BadRequestException("Önce tüm belgeleri onaylayın.");
        return await otp.IssueAsync(p, OtpPurpose.Complete, null, p.Company!.ShortName, me.Ip, ct);
    }

    public const int MaxSignatureBytes = 600 * 1024;

    public async Task<SignOverview> CompleteAsync(string token, string? session, CompleteRequest req, CancellationToken ct)
    {
        var p = await SessionAsync(token, session, false, ct);
        if (p.Documents.Any(d => d.EmployeeSignedAt is null)) throw new BadRequestException("Önce tüm belgeleri onaylayın.");
        var signature = ParseSignature(req.Signature);
        await otp.VerifyAsync(p, OtpPurpose.Complete, null, req.Code, ct);
        p.EmployeeCompletedAt = Now;
        var sigHash = Text.Sha256(signature);
        db.ProcessFiles.Add(new ProcessFile
        {
            ProcessId = p.Id, Kind = FileKind.HandSignature, FileName = "personel-imzasi.png", ContentType = "image/png",
            Data = signature, Sha256 = sigHash, CreatedAt = Now,
        });
        // İmza bütün belgelere uygulanır; her belgenin delil kaydına imzanın özeti yazılır.
        foreach (var d in p.Documents)
            db.SignatureEvidences.Add(new SignatureEvidence
            {
                ProcessId = p.Id, ProcessDocumentId = d.Id, SignerRole = SignerRole.Employee, SignerName = p.Employee!.FullName, Method = SignatureMethod.Approval,
                CreatedAt = Now, Ip = me.Ip, UserAgent = Text.Clean(me.UserAgent, 300), ContentHash = d.ContentHash, ScrolledToEnd = true,
                Statement = $"El yazısı imzasını telefonda çizerek ekledi (imza görüntüsü SHA-256 {sigHash[..16]}…) ve son onayı SMS koduyla verdi.",
            });
        db.AuditLogs.Add(new AuditLog { CompanyId = p.CompanyId, CreatedAt = Now, Action = "sign.employee.completed", Entity = "SigningProcess", EntityId = p.Id.ToString(), Ip = me.Ip });
        await db.SaveChangesAsync(ct);
        await engine.TryCompleteAsync(p, ct);
        await db.SaveChangesAsync(ct);
        return await OverviewAsync(token, session, ct);
    }

    /// <summary>Çizilen imza: PNG olmalı, boş olmamalı, makul boyutta olmalı.</summary>
    public static byte[] ParseSignature(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) throw new BadRequestException("Lütfen imzanızı çizin.");
        var b64 = raw.StartsWith("data:", StringComparison.Ordinal) ? raw[(raw.IndexOf(',') + 1)..] : raw;
        byte[] data;
        try { data = Convert.FromBase64String(b64); }
        catch (FormatException) { throw new BadRequestException("İmza okunamadı. Tekrar çizin."); }
        if (data.Length > MaxSignatureBytes) throw new BadRequestException("İmza görüntüsü çok büyük.");
        if (data.Length < 300 || data[0] != 0x89 || data[1] != 0x50 || data[2] != 0x4E || data[3] != 0x47) throw new BadRequestException("İmza okunamadı. Tekrar çizin.");
        return data;
    }

    public async Task<ProcessFile> PdfAsync(string token, string? session, CancellationToken ct)
    {
        var p = await SessionAsync(token, session, allowCompleted: true, ct);
        await db.SaveChangesAsync(ct);
        return await db.ProcessFiles.Where(f => f.ProcessId == p.Id && f.Kind == FileKind.Dossier).OrderByDescending(f => f.CreatedAt).FirstOrDefaultAsync(ct)
               ?? throw new NotFoundException("Belgeleriniz tamamlandığında indirilebilir.");
    }

    /// <summary>PDF belgenin personele özel (adı ve T.C. kimlik no basılmış) hali.</summary>
    public async Task<(byte[] Data, string FileName)> DocumentFileAsync(string token, string? session, Guid docId, CancellationToken ct)
    {
        var p = await SessionAsync(token, session, allowCompleted: true, ct);
        await db.SaveChangesAsync(ct);
        var d = Doc(p, docId);
        if (d.Source != DocumentSource.Pdf) throw new NotFoundException("Bu belge PDF değil.");
        return (await engine.DocumentPdfAsync(d, ct), SignatureEngine.PayloadFileName(d));
    }

    private static ProcessDocument Doc(SigningProcess p, Guid id) =>
        p.Documents.FirstOrDefault(d => d.Id == id) ?? throw new NotFoundException("Belge bulunamadı.");

    public static SignRequestStatusDto Status(SignatureRequest r) => new(r.Id, r.Status, r.Error, r.Provider == "Simülasyon", r.Status switch
    {
        SignatureRequestStatus.Pending => "Telefonunuza operatörünüzden mobil imza onay mesajı gönderildi. Mesajdaki adımları izleyin.",
        SignatureRequestStatus.Signed => "Belge mobil imzayla imzalandı.",
        SignatureRequestStatus.Rejected => "İmza isteği telefonda reddedildi.",
        SignatureRequestStatus.Expired => "İmza isteğinin süresi doldu. Tekrar deneyin.",
        _ => r.Error ?? "Mobil imza tamamlanamadı.",
    });
}
