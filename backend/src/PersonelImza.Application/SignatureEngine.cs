using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using PersonelImza.Domain;

namespace PersonelImza.Application;

public record Signer(SignerRole Role, string Name, Guid? UserId, string? Phone, string? NationalId, string? Ip, string? UserAgent);

/// <summary>
/// İmza süreci kuralları tek yerde: belge durum geçişleri, delil kaydı, mobil imza ve e-imza doğrulaması, süreç tamamlama ve PDF.
/// Hem personel ekranı (SigningService) hem işveren paneli (ProcessService) bunu kullanır.
/// </summary>
public class SignatureEngine(IAppDbContext db, IMobileSignatureGateway mobile, IESignatureService esign, IPdfService pdf,
    IMessageService messages, ISecretProtector protector, SigningOptions options, TimeProvider time)
{
    public DateTime Now => time.GetUtcNow().UtcDateTime;

    public const string EmployeeStatement = "Bu belgeyi sonuna kadar okudum, anladım ve onaylıyorum.";
    public const string EmployerStatement = "İşveren adına bu belgeyi imzalıyorum.";

    /// <summary>İmzalanan veri: şirket, belge kimliği, sürüm, metin özeti ve metnin kendisi. Mobil imza ve e-imza bu baytları imzalar.</summary>
    /// <summary>
    /// İmzalanan veri. Metin belgede: şirket, belge kimliği, sürüm, metin özeti ve metnin kendisi.
    /// PDF belgede: personele özel (kimlik bandı basılmış) PDF'in kendisi; imza doğrudan PDF üzerine atılır.
    /// </summary>
    public async Task<byte[]> PayloadAsync(ProcessDocument d, string companyName, CancellationToken ct) =>
        d.Source == DocumentSource.Pdf ? await DocumentPdfAsync(d, ct) : TextPayload(d, companyName);

    public static byte[] TextPayload(ProcessDocument d, string companyName) =>
        Encoding.UTF8.GetBytes($"{companyName}\n{d.Code} v{d.VersionNo} — {d.Title}\nSHA-256: {d.ContentHash}\n\n{d.RenderedContent}");

    public static string PayloadFileName(ProcessDocument d) => d.Source == DocumentSource.Pdf ? $"{d.Code}-v{d.VersionNo}.pdf" : $"{d.Code}-v{d.VersionNo}.txt";

    /// <summary>PDF belgenin personele özel donmuş hali.</summary>
    public async Task<byte[]> DocumentPdfAsync(ProcessDocument d, CancellationToken ct) =>
        await db.ProcessFiles.Where(f => f.ProcessDocumentId == d.Id && f.Kind == FileKind.DocumentPdf).Select(f => f.Data).FirstOrDefaultAsync(ct)
        ?? throw new NotFoundException("Belge dosyası bulunamadı.");

    // ---------- Delil ve durum ----------

    public void RecordEvidence(SigningProcess p, ProcessDocument d, Signer s, SignatureMethod method, string statement,
        bool scrolled = true, int? readSeconds = null, Guid? otpId = null, string? provider = null, string? txId = null,
        string? signature = null, CertificateInfo? cert = null, bool simulated = false)
    {
        var ev = new SignatureEvidence
        {
            ProcessId = p.Id,
            ProcessDocumentId = d.Id,
            SignerRole = s.Role,
            SignerName = s.Name,
            SignerUserId = s.UserId,
            Method = method,
            CreatedAt = Now,
            Ip = s.Ip,
            UserAgent = Text.Clean(s.UserAgent, 300),
            ContentHash = d.ContentHash,
            Statement = statement,
            ScrolledToEnd = scrolled,
            ReadSeconds = readSeconds is { } r ? Math.Clamp(r, 0, 86400) : null,
            OtpChallengeId = otpId,
            Provider = provider,
            ProviderTransactionId = txId,
            SignatureValue = signature,
            CertificateSubject = cert?.Subject,
            CertificateSerial = cert?.Serial,
            CertificateIssuer = cert?.Issuer,
            CertificateNotAfter = cert?.NotAfter,
            IsSimulated = simulated,
        };
        db.SignatureEvidences.Add(ev);

        if (s.Role == SignerRole.Employee)
        {
            d.EmployeeSignedAt = Now;
            // Daha önce reddedilmişse personel fikrini değiştirdi; ret kaydı delil olarak kalır.
            d.RejectedAt = null;
            d.RejectReason = null;
            if (d.Status == DocumentStatus.Rejected) d.Status = DocumentStatus.Pending;
            if (p.Status == ProcessStatus.Rejected && p.Documents.All(x => x.Id == d.Id || x.Status != DocumentStatus.Rejected)) p.Status = ProcessStatus.InProgress;
            // Islak imzalı belge, İK imzalı kâğıdı aldığını işaretleyene kadar bekler.
            if (d.Method != SignatureMethod.WetSignature)
                d.Status = d.RequiresEmployerSignature && d.EmployerSignedAt is null ? DocumentStatus.AwaitingEmployer : DocumentStatus.Completed;
            if (p.Status is ProcessStatus.Sent or ProcessStatus.Opened) p.Status = ProcessStatus.InProgress;
        }
        else
        {
            d.EmployerSignedAt = Now;
            if (d.EmployeeSignedAt is not null && d.Method != SignatureMethod.WetSignature) d.Status = DocumentStatus.Completed;
        }
    }

    /// <summary>Personel tüm belgeleri bitirdiyse ve işveren tarafında bekleyen kalmadıysa süreci kapatır, PDF üretir, kopyayı gönderir.</summary>
    public async Task TryCompleteAsync(SigningProcess p, CancellationToken ct)
    {
        if (p.EmployeeCompletedAt is null || p.Status is ProcessStatus.Completed or ProcessStatus.Cancelled) return;
        if (p.Documents.Any(d => d.Status != DocumentStatus.Completed))
        {
            p.Status = ProcessStatus.AwaitingEmployer;
            return;
        }
        p.Status = ProcessStatus.Completed;
        p.CompletedAt = Now;
        await db.SaveChangesAsync(ct);

        var file = await BuildPdfAsync(p, ct);
        db.ProcessFiles.Add(file);
        db.AuditLogs.Add(new AuditLog { CompanyId = p.CompanyId, CreatedAt = Now, Action = "process.completed", Entity = "SigningProcess", EntityId = p.Id.ToString(), Details = $"PDF SHA-256 {file.Sha256}" });
        await db.SaveChangesAsync(ct);

        var company = p.Company ?? await db.Companies.FirstAsync(c => c.Id == p.CompanyId, ct);
        var employee = p.Employee ?? await db.Employees.IgnoreQueryFilters().FirstAsync(e => e.Id == p.EmployeeId, ct);
        if (options.SmsEnabled)
            await messages.SendSmsAsync(new OutgoingSms(p.CompanyId, p.Id, p.PhoneSnapshot,
                $"{company.ShortName}: İşe giriş evraklarınız tamamlandı. Onaylı kopyanızı aynı linkten indirebilirsiniz."), ct);
        if (p.EmailSnapshot is { } email)
            await messages.SendEmailAsync(new OutgoingEmail(p.CompanyId, p.Id, email, $"{company.Name} – işe giriş evraklarınız",
                $"Merhaba {employee.FirstName},\n\n{company.Name} işe giriş evraklarınızın tamamı onaylandı. Onaylı belgelerin ve elektronik onay tutanağının kopyası ektedir.\n\nBelge özeti (SHA-256): {file.Sha256}",
                file.FileName, file.Data), ct);
    }

    public async Task<ProcessFile> BuildPdfAsync(SigningProcess p, CancellationToken ct)
    {
        var company = p.Company ?? await db.Companies.FirstAsync(c => c.Id == p.CompanyId, ct);
        var employee = p.Employee ?? await db.Employees.IgnoreQueryFilters().FirstAsync(e => e.Id == p.EmployeeId, ct);
        var docIds = p.Documents.Select(d => d.Id).ToList();
        var evidences = await db.SignatureEvidences.Where(e => docIds.Contains(e.ProcessDocumentId)).OrderBy(e => e.CreatedAt).ToListAsync(ct);
        var files = await db.ProcessFiles.Where(f => f.ProcessId == p.Id && (f.Kind == FileKind.DocumentPdf || f.Kind == FileKind.WetScanPdf))
            .Select(f => new { f.ProcessDocumentId, f.Kind, f.Data, f.CreatedAt }).ToListAsync(ct);
        var hand = await db.ProcessFiles.Where(f => f.ProcessId == p.Id && f.Kind == FileKind.HandSignature).OrderByDescending(f => f.CreatedAt)
            .Select(f => new { f.Data, f.Sha256, f.CreatedAt }).FirstOrDefaultAsync(ct);
        var employerSig = await db.ProcessFiles.Where(f => f.ProcessId == p.Id && f.Kind == FileKind.EmployerSignature).OrderByDescending(f => f.CreatedAt)
            .Select(f => new { f.Data, f.CreatedById }).FirstOrDefaultAsync(ct);
        var employerName = employerSig?.CreatedById is { } uid ? await db.Users.IgnoreQueryFilters().Where(u => u.Id == uid).Select(u => u.FullName).FirstOrDefaultAsync(ct) : null;
        byte[]? FileOf(Guid docId, FileKind kind) => files.Where(f => f.ProcessDocumentId == docId && f.Kind == kind).OrderByDescending(f => f.CreatedAt).Select(f => f.Data).FirstOrDefault();
        var model = new DossierModel(company.Name, company.Address ?? "", employee.FullName, NationalId.Mask(employee.NationalIdLast2), Phone.Mask(p.PhoneSnapshot),
            employee.Position, p.PackageName, p.Id, p.CreatedAt, p.VerifiedAt, p.CompletedAt ?? Now,
            p.Documents.OrderBy(d => d.Order).Select(d => new DossierDocument(d.Code, d.Title, d.VersionNo, Methods.Label(d.Method), d.RenderedContent, d.ContentHash,
                evidences.Where(e => e.ProcessDocumentId == d.Id).Select(e => new DossierEvidence(e.SignerName,
                    e.SignerRole == SignerRole.Employee ? "Personel" : "İşveren",
                    e.Statement.StartsWith("El yazısı imzasını") ? "Çizilen el imzası + SMS son onay" : e.IsRejection ? "Onaylamadı" : Methods.Label(e.Method), e.CreatedAt, e.Ip, e.Provider,
                    e.CertificateSubject is null ? null : $"{e.CertificateSubject} (seri {e.CertificateSerial})", e.IsSimulated)).ToList(),
                d.WetSignatureNote, FileOf(d.Id, FileKind.DocumentPdf), FileOf(d.Id, FileKind.WetScanPdf))).ToList(),
            hand?.Data, hand?.Sha256, hand?.CreatedAt, employerSig?.Data, employerName);
        var bytes = pdf.Dossier(model);
        return new ProcessFile
        {
            ProcessId = p.Id,
            Kind = FileKind.Dossier,
            FileName = $"ise-giris-evraklari-{Slug(employee.FullName)}.pdf",
            Data = bytes,
            Sha256 = Text.Sha256(bytes),
            CreatedAt = Now,
        };
    }

    // ---------- Mobil imza ----------

    public async Task<SignatureRequest> StartMobileAsync(SigningProcess p, ProcessDocument d, Signer s, string companyName, CancellationToken ct)
    {
        var provider = await mobile.ResolveAsync(ct) ?? throw new ConflictException("Mobil imza sağlayıcısı tanımlı değil. Yöneticinize başvurun.");
        var phone = s.Phone ?? throw new BadRequestException("Mobil imza için cep telefonu gerekli.");
        if (!provider.IsSimulation && s.NationalId is null)
            throw new BadRequestException("Mobil imza için T.C. kimlik numarası kayıtlı olmalıdır.");
        if (await db.SignatureRequests.CountAsync(r => r.ProcessDocumentId == d.Id && r.CreatedAt > Now.AddMinutes(-10), ct) >= 5)
            throw new TooManyException("Bu belge için çok fazla imza isteği gönderildi. 10 dakika sonra tekrar deneyin.");

        var data = await PayloadAsync(d, companyName, ct);
        var start = await provider.StartAsync(new MobileSignInput(phone, s.NationalId, $"{companyName}: {d.Code} {d.Title}", data), ct);
        var req = new SignatureRequest
        {
            ProcessId = p.Id,
            ProcessDocumentId = d.Id,
            SignerRole = s.Role,
            SignerUserId = s.UserId,
            Method = SignatureMethod.MobileSignature,
            Provider = provider.Name,
            TransactionId = start.TransactionId,
            Status = start.Accepted ? SignatureRequestStatus.Pending : SignatureRequestStatus.Failed,
            Error = start.Error,
            Phone = phone,
            DataHash = Text.Sha256(data),
            CreatedAt = Now,
            Ip = s.Ip,
            UserAgent = Text.Clean(s.UserAgent, 300),
        };
        db.SignatureRequests.Add(req);
        await db.SaveChangesAsync(ct);
        return req;
    }

    public async Task<SignatureRequest> PollMobileAsync(SigningProcess p, ProcessDocument d, SignatureRequest req, Signer s, string companyName, CancellationToken ct)
    {
        if (req.Status != SignatureRequestStatus.Pending || req.TransactionId is null) return req;
        if (req.CreatedAt < Now.AddMinutes(-5))
        {
            req.Status = SignatureRequestStatus.Expired;
            req.Error = "Mobil imza onayı zaman aşımına uğradı.";
            await db.SaveChangesAsync(ct);
            return req;
        }
        var provider = await mobile.ResolveAsync(ct) ?? throw new ConflictException("Mobil imza sağlayıcısı tanımlı değil.");
        var data = await PayloadAsync(d, companyName, ct);
        if (Text.Sha256(data) != req.DataHash) throw new ConflictException("Belge içeriği değişmiş; imza isteği geçersiz.");
        var result = await provider.PollAsync(req.TransactionId, data, ct);
        if (result.Status == SignatureRequestStatus.Pending) return req;

        req.Status = result.Status;
        req.CompletedAt = Now;
        req.Error = result.Error;
        if (result.Status == SignatureRequestStatus.Signed)
        {
            var cms = Convert.FromBase64String(result.SignatureBase64 ?? "");
            var check = esign.Verify(cms, data, provider.IsSimulation ? null : s.NationalId, !provider.IsSimulation && options.RequireQualifiedCertificate);
            if (!check.Valid)
            {
                req.Status = SignatureRequestStatus.Failed;
                req.Error = check.Error;
            }
            else if (IsAlreadySigned(d, s.Role)) req.Error = null;
            else
            {
                RecordEvidence(p, d, s, SignatureMethod.MobileSignature, s.Role == SignerRole.Employee ? EmployeeStatement : EmployerStatement,
                    provider: provider.Name, txId: req.TransactionId, signature: result.SignatureBase64, cert: check.Certificate, simulated: provider.IsSimulation);
            }
        }
        await db.SaveChangesAsync(ct);
        if (req.Status == SignatureRequestStatus.Signed && s.Role == SignerRole.Employer) await TryCompleteAsync(p, ct);
        return req;
    }

    // ---------- E-imza (akıllı kart / USB token) ----------

    public async Task SubmitESignAsync(SigningProcess p, ProcessDocument d, Signer s, string companyName, string? signatureBase64, bool simulate, CancellationToken ct)
    {
        if (IsAlreadySigned(d, s.Role)) throw new ConflictException("Bu belge zaten imzalandı.");
        var data = await PayloadAsync(d, companyName, ct);
        byte[] cms;
        if (simulate)
        {
            if (!options.AllowSimulation) throw new ForbiddenException("Simülasyon bu ortamda kapalı.");
            cms = esign.SimulateSign(data, s.Name, s.NationalId);
        }
        else
        {
            if (string.IsNullOrWhiteSpace(signatureBase64) || signatureBase64.Length > 200_000) throw new BadRequestException("İmza verisi eksik veya çok büyük.");
            try { cms = Convert.FromBase64String(signatureBase64); }
            catch (FormatException) { throw new BadRequestException("İmza verisi base64 biçiminde olmalı."); }
        }
        var check = esign.Verify(cms, data, simulate ? null : s.NationalId, !simulate && options.RequireQualifiedCertificate);
        if (!check.Valid) throw new BadRequestException("E-imza doğrulanamadı: " + check.Error);
        db.SignatureRequests.Add(new SignatureRequest
        {
            ProcessId = p.Id, ProcessDocumentId = d.Id, SignerRole = s.Role, SignerUserId = s.UserId, Method = SignatureMethod.ESignature,
            Provider = simulate ? "Simülasyon" : "E-imza (CAdES)", Status = SignatureRequestStatus.Signed, DataHash = Text.Sha256(data),
            CreatedAt = Now, CompletedAt = Now, Ip = s.Ip, UserAgent = Text.Clean(s.UserAgent, 300),
        });
        RecordEvidence(p, d, s, SignatureMethod.ESignature, s.Role == SignerRole.Employee ? EmployeeStatement : EmployerStatement,
            provider: simulate ? "Simülasyon" : "E-imza (CAdES)", signature: Convert.ToBase64String(cms), cert: check.Certificate, simulated: simulate);
        await db.SaveChangesAsync(ct);
        if (s.Role == SignerRole.Employer) await TryCompleteAsync(p, ct);
    }

    public static bool IsAlreadySigned(ProcessDocument d, SignerRole role) =>
        role == SignerRole.Employee ? d.EmployeeSignedAt is not null : d.EmployerSignedAt is not null;

    public string? NationalIdOf(Employee e) => protector.Unprotect(e.NationalIdProtected);
    public string? NationalIdOf(User u) => protector.Unprotect(u.NationalIdProtected);

    private static string Slug(string s)
    {
        var map = new Dictionary<char, char> { ['ç'] = 'c', ['ğ'] = 'g', ['ı'] = 'i', ['ö'] = 'o', ['ş'] = 's', ['ü'] = 'u' };
        var chars = s.ToLowerInvariant().Select(c => map.GetValueOrDefault(c, c)).Select(c => char.IsAsciiLetterOrDigit(c) ? c : '-');
        return string.Join('-', new string(chars.ToArray()).Split('-', StringSplitOptions.RemoveEmptyEntries));
    }
}

/// <summary>SMS doğrulama kodları: 6 hane, 3 dakika, en çok 5 deneme; kodun kendisi saklanmaz.</summary>
public class OtpService(IAppDbContext db, ITokenService tokens, IMessageService messages, SigningOptions options, TimeProvider time)
{
    public const int MaxAttempts = 5;
    public const int MaxProcessFailures = 10;
    public const int ResendSeconds = 60;
    public const int MaxPerHour = 6;

    private DateTime Now => time.GetUtcNow().UtcDateTime;

    public async Task<OtpSent> IssueAsync(SigningProcess p, OtpPurpose purpose, ProcessDocument? doc, string companyShortName, string? ip, CancellationToken ct)
    {
        var recent = await db.OtpChallenges.Where(o => o.ProcessId == p.Id && o.CreatedAt > Now.AddHours(-1)).OrderByDescending(o => o.CreatedAt).ToListAsync(ct);
        var last = recent.FirstOrDefault(o => o.Purpose == purpose && o.ProcessDocumentId == doc?.Id);
        if (last is not null && last.CreatedAt > Now.AddSeconds(-ResendSeconds))
            throw new TooManyException($"Yeni kod için {ResendSeconds - (int)(Now - last.CreatedAt).TotalSeconds} saniye bekleyin.");
        if (recent.Count >= MaxPerHour) throw new TooManyException("Çok fazla kod istendi. Bir saat sonra tekrar deneyin.");

        if (!options.SmsEnabled && string.IsNullOrWhiteSpace(p.EmailSnapshot))
            throw new BadRequestException("Kayıtlı e-posta adresiniz yok; doğrulama kodu gönderilemiyor. İnsan kaynakları birimine başvurun.");
        var code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
        var challenge = new OtpChallenge
        {
            ProcessId = p.Id,
            ProcessDocumentId = doc?.Id,
            Purpose = purpose,
            CreatedAt = Now,
            ExpiresAt = Now.AddMinutes(options.OtpMinutes),
            SentTo = options.SmsEnabled ? Phone.Mask(p.PhoneSnapshot) : EmailMask.Mask(p.EmailSnapshot ?? ""),
            Ip = ip,
        };
        challenge.CodeHash = tokens.Hash($"{challenge.Id}:{code}");
        db.OtpChallenges.Add(challenge);
        await db.SaveChangesAsync(ct);

        var what = purpose switch
        {
            OtpPurpose.Access => "evrak ekranına giriş",
            OtpPurpose.Document => $"{doc?.Code} belgesini onay",
            _ => "tüm evrakları onaylama",
        };
        string Body(string c) => $"{companyShortName}: {what} kodunuz {c}. Kodu kimseyle paylaşmayın; şirket çalışanları dahil kimse bu kodu sizden istemez.";
        if (options.SmsEnabled)
            await messages.SendSmsAsync(new OutgoingSms(p.CompanyId, p.Id, p.PhoneSnapshot, Body(code), Body("******")), ct);
        else
        {
            // Kayda maskeli metin yazılır; asıl kod yalnız giden e-postada bulunur.
            var log = await messages.SendEmailAsync(new OutgoingEmail(p.CompanyId, p.Id, p.EmailSnapshot!, $"{companyShortName} doğrulama kodunuz: {code}", Body(code)), ct);
            if (log is null || log.Status == MessageStatus.Failed) throw new AppException("Doğrulama kodu e-postayla gönderilemedi. Lütfen daha sonra tekrar deneyin.");
            log.Subject = $"{companyShortName} doğrulama kodunuz: ******";
            log.Body = Body("******");
            await db.SaveChangesAsync(ct);
        }
        return new OtpSent(challenge.SentTo, options.OtpMinutes * 60, ResendSeconds, options.ExposeOtp ? code : null);
    }

    /// <summary>Kodu doğrular ve tüketir. Hatalı denemeler kodu ve sonunda süreci kilitler.</summary>
    public async Task<OtpChallenge> VerifyAsync(SigningProcess p, OtpPurpose purpose, Guid? docId, string? code, CancellationToken ct)
    {
        var c = await db.OtpChallenges.Where(o => o.ProcessId == p.Id && o.Purpose == purpose && o.ProcessDocumentId == docId && o.ConsumedAt == null)
            .OrderByDescending(o => o.CreatedAt).FirstOrDefaultAsync(ct) ?? throw new BadRequestException("Önce doğrulama kodu isteyin.");
        if (c.ExpiresAt < Now) throw new BadRequestException("Kodun süresi doldu. Yeni kod isteyin.");
        if (c.Attempts >= MaxAttempts) throw new BadRequestException("Çok fazla hatalı deneme. Yeni kod isteyin.");

        var clean = new string((code ?? "").Where(char.IsAsciiDigit).ToArray());
        var ok = clean.Length == 6 && CryptographicOperations.FixedTimeEquals(
            Encoding.ASCII.GetBytes(tokens.Hash($"{c.Id}:{clean}")), Encoding.ASCII.GetBytes(c.CodeHash));
        if (!ok)
        {
            c.Attempts++;
            p.FailedOtpCount++;
            if (p.FailedOtpCount >= MaxProcessFailures) p.LockedAt = Now;
            db.AuditLogs.Add(new AuditLog { CompanyId = p.CompanyId, CreatedAt = Now, Action = "sign.otp.failed", Entity = "SigningProcess", EntityId = p.Id.ToString(), Details = $"{purpose}, deneme {c.Attempts}" });
            await db.SaveChangesAsync(ct);
            throw new BadRequestException(p.LockedAt is null ? $"Kod hatalı. {MaxAttempts - c.Attempts} deneme hakkınız kaldı." : "Çok fazla hatalı deneme. Link kilitlendi; İK biriminden yeni link isteyin.");
        }
        c.ConsumedAt = Now;
        return c;
    }
}
