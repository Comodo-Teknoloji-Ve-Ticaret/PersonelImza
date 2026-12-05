using Microsoft.EntityFrameworkCore;
using PersonelImza.Domain;

namespace PersonelImza.Application;

/// <summary>İK panelinden imza süreçleri: gönderme, takip, hatırlatma, iptal, karşı imza, ıslak imza işaretleme.</summary>
public class ProcessService(IAppDbContext db, ITokenService tokens, IMessageService messages, SignatureEngine engine, IPasswordHasher hasher, IPdfService pdf,
    SigningOptions options, AccessGuard guard)
{
    public async Task<Paged<ProcessListItem>> ListAsync(ProcessStatus? status, string? search, int? page, int? size, CancellationToken ct)
    {
        var (p, s) = Paging.Clamp(page, size);
        var q = db.SigningProcesses.Where(x => x.CompanyId == guard.CompanyId);
        if (status is { } st) q = q.Where(x => x.Status == st);
        if (Text.Clean(search, 80) is { } term) q = q.Where(x => (x.Employee!.FirstName + " " + x.Employee.LastName).Contains(term));
        var total = await q.CountAsync(ct);
        var rows = await q.OrderByDescending(x => x.CreatedAt).Skip((p - 1) * s).Take(s).Include(x => x.Employee).Include(x => x.Documents).ToListAsync(ct);
        return new Paged<ProcessListItem>(rows.Select(r => ToListItem(r, guard.Now)).ToList(), total, p, s);
    }

    public static ProcessListItem ToListItem(SigningProcess r, DateTime now) => new(r.Id, r.EmployeeId, r.Employee?.FullName ?? "", r.Employee?.Position, r.PackageName,
        r.Status, r.Documents.Count, r.Documents.Count(d => d.Status == DocumentStatus.Completed), r.Documents.Count(d => d.EmployeeSignedAt != null),
        r.CreatedAt, r.ExpiresAt, r.CompletedAt, r.ExpiresAt < now && r.EmployeeCompletedAt == null, r.LockedAt != null);

    public async Task<ProcessDetail> GetAsync(Guid id, CancellationToken ct)
    {
        var p = await FindAsync(id, ct);
        var docIds = p.Documents.Select(d => d.Id).ToList();
        var evs = await db.SignatureEvidences.Where(e => docIds.Contains(e.ProcessDocumentId)).OrderBy(e => e.CreatedAt).ToListAsync(ct);
        var msgs = await db.MessageLogs.Where(m => m.ProcessId == id).OrderByDescending(m => m.CreatedAt).Take(50).ToListAsync(ct);
        var files = await db.ProcessFiles.Where(f => f.ProcessId == id)
            .Select(f => new { f.Id, f.ProcessDocumentId, f.Kind, f.FileName, f.ContentType, Size = f.Data.Length, f.Sha256, f.CreatedAt }).ToListAsync(ct);
        var hasPdf = files.Any(f => f.Kind == FileKind.Dossier);
        return new ProcessDetail(p.Id, EmployeeService.ToDto(p.Employee!, p), p.PackageName, p.Status, p.CreatedAt, p.ExpiresAt, p.OpenedAt, p.VerifiedAt,
            p.EmployeeCompletedAt, p.CompletedAt, p.CancelledAt, p.CancelReason, p.ExpiresAt < guard.Now && p.EmployeeCompletedAt == null, p.LockedAt != null,
            p.ReminderCount, hasPdf,
            p.Documents.OrderBy(d => d.Order).Select(d => new ProcessDocumentDto(d.Id, d.Order, d.Code, d.Title, d.VersionNo, d.Method, d.Source, d.RequiresEmployerSignature,
                d.Status, d.PageCount, d.ContentHash, d.EmployeeSignedAt, d.EmployerSignedAt, d.WetSignatureNote, d.RejectedAt, d.RejectReason,
                evs.Where(e => e.ProcessDocumentId == d.Id).Select(ToDto).ToList(),
                files.Where(f => f.ProcessDocumentId == d.Id).OrderBy(f => f.CreatedAt)
                    .Select(f => new FileDto(f.Id, f.Kind, f.FileName, f.ContentType, f.Size, f.Sha256, f.CreatedAt)).ToList())).ToList(),
            msgs.Select(MessageMap.ToDto).ToList(), files.Where(f => f.Kind == FileKind.HandSignature).OrderByDescending(f => f.CreatedAt).Select(f => (Guid?)f.Id).FirstOrDefault(),
            files.Where(f => f.Kind == FileKind.EmployerSignature).OrderByDescending(f => f.CreatedAt).Select(f => (Guid?)f.Id).FirstOrDefault(),
            EmployeeUploads.Required(p) ? await EmployeeUploads.ListAsync(db, p.Id, ct) : []);
    }

    public async Task<CreatedProcess> CreateAsync(CreateProcessRequest req, CancellationToken ct)
    {
        guard.RequireRole(UserRole.Owner, UserRole.HrManager);
        var company = await db.Companies.FirstAsync(c => c.Id == guard.CompanyId, ct);
        if (company.PlanEndsAt is { } end && end < guard.Now) throw new ForbiddenException("Abonelik süreniz doldu. Yeni süreç göndermek için aboneliği yenileyin.");
        var employee = await db.Employees.FirstOrDefaultAsync(e => e.Id == req.EmployeeId && e.CompanyId == guard.CompanyId && !e.IsArchived, ct)
                       ?? throw new NotFoundException("Personel bulunamadı.");
        var package = await db.DocumentPackages.Include(x => x.Items).ThenInclude(i => i.Template)
                          .FirstOrDefaultAsync(x => x.Id == req.PackageId && x.CompanyId == guard.CompanyId && x.IsActive, ct)
                      ?? throw new NotFoundException("Evrak seti bulunamadı.");
        var items = package.Items.Where(i => i.Template!.IsActive).OrderBy(i => i.Order).ToList();
        if (items.Count == 0) throw new BadRequestException("Evrak setinde etkin belge yok.");
        if (await db.SigningProcesses.AnyAsync(x => x.EmployeeId == employee.Id && x.CompletedAt == null && x.CancelledAt == null && x.ExpiresAt > guard.Now, ct))
            throw new ConflictException("Bu personelin devam eden bir evrak süreci var. Önce onu iptal edin veya tamamlanmasını bekleyin.");
        if (items.Any(i => i.Template!.Method is SignatureMethod.MobileSignature or SignatureMethod.ESignature) && employee.NationalIdProtected is null && !options.AllowSimulation)
            throw new BadRequestException("Sette mobil imza / e-imza gerektiren belge var. Personelin T.C. kimlik numarasını girin.");

        if (!options.SmsEnabled && string.IsNullOrWhiteSpace(employee.Email))
            throw new BadRequestException($"{employee.FullName} için e-posta adresi girilmemiş. Evraklar ve giriş kodu e-postayla gönderildiği için önce personelin e-posta adresini ekleyin.");
        var token = tokens.NewToken(24);
        var process = new SigningProcess
        {
            CompanyId = company.Id,
            EmployeeId = employee.Id,
            PackageId = package.Id,
            PackageName = package.Name,
            TokenHash = tokens.Hash(token),
            PhoneSnapshot = employee.Phone,
            EmailSnapshot = employee.Email,
            CreatedAt = guard.Now,
            CreatedById = guard.UserId,
            ExpiresAt = guard.Now.AddDays(company.LinkValidDays),
        };
        var templateIds = items.Select(i => i.TemplateId).ToList();
        // Yalnız güncel sürümler yüklenir (PDF sürümleri büyük olabilir).
        var versionKeys = await db.DocumentVersions.Where(v => templateIds.Contains(v.TemplateId)).Select(v => new { v.Id, v.TemplateId, v.Version }).ToListAsync(ct);
        var currentIds = versionKeys.Where(k => items.Any(i => i.TemplateId == k.TemplateId && i.Template!.CurrentVersion == k.Version)).Select(k => k.Id).ToList();
        var versions = await db.DocumentVersions.Where(v => currentIds.Contains(v.Id)).ToListAsync(ct);
        var stampBase = new IdentityStamp(company.Name, employee.FullName, engine.NationalIdOf(employee) ?? "—", employee.Position,
            employee.StartDate?.ToString("dd.MM.yyyy"), "", TimeZoneInfo.ConvertTimeFromUtc(guard.Now, DocumentService.Turkey).ToString("dd.MM.yyyy"));
        var values = DocumentService.Values(company, employee, guard.Now);
        foreach (var (item, idx) in items.Select((x, i) => (x, i)))
        {
            var t = item.Template!;
            var v = versions.First(x => x.TemplateId == t.Id && x.Version == t.CurrentVersion);
            var doc = new ProcessDocument
            {
                TemplateId = t.Id, VersionId = v.Id, VersionNo = v.Version, Order = idx, Code = t.Code, Title = t.Title, Method = t.Method,
                Source = t.Source, RequiresEmployerSignature = t.RequiresEmployerSignature,
            };
            if (t.Source == DocumentSource.Pdf && v.PdfData is { } original)
            {
                // Şirketin PDF'i: her sayfaya personelin adı, T.C. kimlik no'su ve görevi basılır; bu hali dondurulur ve imzalanır.
                var stamped = pdf.StampIdentity(original, stampBase with { DocumentCode = t.Code });
                doc.ContentHash = Text.Sha256(stamped);
                doc.PageCount = v.PageCount;
                db.ProcessFiles.Add(new ProcessFile
                {
                    ProcessId = process.Id, ProcessDocumentId = doc.Id, Kind = FileKind.DocumentPdf, FileName = $"{t.Code}-{Slug(employee.FullName)}.pdf",
                    ContentType = "application/pdf", Data = stamped, Sha256 = doc.ContentHash, CreatedAt = guard.Now, CreatedById = guard.UserId,
                });
            }
            else
            {
                doc.RenderedContent = DocumentText.Render(v.Content, values);
                // Personelin dolduracağı alanlar varsa kaynak saklanır; değerler girildikçe metin yeniden üretilir.
                if (FormFields.HasFields(doc.RenderedContent)) doc.SourceContent = doc.RenderedContent;
                doc.ContentHash = Text.Sha256(doc.RenderedContent);
                doc.PageCount = DocumentText.PageCount(doc.RenderedContent);
            }
            process.Documents.Add(doc);
        }
        db.SigningProcesses.Add(process);
        guard.Audit("process.created", "SigningProcess", process.Id, $"{employee.FullName}: {package.Name} ({items.Count} belge)");
        await db.SaveChangesAsync(ct);

        var link = Link(token);
        var sms = options.SmsEnabled && req.SendSms ? await SendInviteAsync(process, company, employee, link, ct) : null;
        if ((req.SendEmail || !options.SmsEnabled) && employee.Email is { } email)
        {
            var mail = await SendInviteEmailAsync(process, company, employee, link, ct);
            if (!options.SmsEnabled) sms = mail;
        }
        return new CreatedProcess(process.Id, link, sms is null ? null : MessageMap.ToDto(sms));
    }

    /// <summary>Aynı evrak setini birden çok personele gönderir; her personel için sonuç ayrı döner (biri hata verse diğerleri devam eder).</summary>
    public async Task<IReadOnlyList<BulkProcessResult>> BulkCreateAsync(BulkProcessRequest req, CancellationToken ct)
    {
        guard.RequireRole(UserRole.Owner, UserRole.HrManager);
        var ids = (req.EmployeeIds ?? []).Distinct().ToList();
        if (ids.Count == 0) throw new BadRequestException("En az bir personel seçin.");
        if (ids.Count > 200) throw new BadRequestException("Tek seferde en fazla 200 personele gönderilebilir.");
        var names = await db.Employees.Where(e => ids.Contains(e.Id) && e.CompanyId == guard.CompanyId)
            .Select(e => new { e.Id, Name = e.FirstName + " " + e.LastName }).ToDictionaryAsync(e => e.Id, e => e.Name, ct);
        var results = new List<BulkProcessResult>();
        foreach (var id in ids)
        {
            var name = names.GetValueOrDefault(id, "Bilinmeyen personel");
            try
            {
                var r = await CreateAsync(new CreateProcessRequest(id, req.PackageId, req.SendSms, req.SendEmail), ct);
                results.Add(new BulkProcessResult(id, name, true, r.Id, r.Sms is { Status: MessageStatus.Failed } ? "Süreç açıldı ama SMS gönderilemedi" : null));
            }
            catch (AppException ex)
            {
                results.Add(new BulkProcessResult(id, name, false, null, ex.Message));
            }
        }
        guard.Audit("process.bulk", "SigningProcess", null, $"{results.Count(r => r.Success)}/{results.Count} personele gönderildi");
        await db.SaveChangesAsync(ct);
        return results;
    }

    /// <summary>Yeni link üretir (eskisi geçersiz olur), süreyi uzatır, kilidi açar ve SMS gönderir.</summary>
    public async Task<CreatedProcess> RenewLinkAsync(Guid id, bool sendSms, CancellationToken ct)
    {
        guard.RequireRole(UserRole.Owner, UserRole.HrManager);
        var p = await FindAsync(id, ct);
        if (p.Status is ProcessStatus.Completed or ProcessStatus.Cancelled) throw new ConflictException("Tamamlanmış veya iptal edilmiş süreç için link üretilemez.");
        var company = await db.Companies.FirstAsync(c => c.Id == guard.CompanyId, ct);
        var token = tokens.NewToken(24);
        p.TokenHash = tokens.Hash(token);
        p.ExpiresAt = guard.Now.AddDays(company.LinkValidDays);
        p.LockedAt = null;
        p.FailedOtpCount = 0;
        p.SessionTokenHash = null;
        p.ReminderCount++;
        p.LastReminderAt = guard.Now;
        p.PhoneSnapshot = p.Employee!.Phone;
        p.EmailSnapshot = p.Employee.Email;
        guard.Audit("process.link.renewed", "SigningProcess", p.Id, p.Employee.FullName);
        await db.SaveChangesAsync(ct);
        var link = Link(token);
        MessageLog? sms = null;
        if (sendSms && options.SmsEnabled) sms = await SendInviteAsync(p, company, p.Employee, link, ct);
        else if (sendSms && p.EmailSnapshot is not null) sms = await SendInviteEmailAsync(p, company, p.Employee, link, ct);
        return new CreatedProcess(p.Id, link, sms is null ? null : MessageMap.ToDto(sms));
    }

    public async Task CancelAsync(Guid id, CancelRequest req, CancellationToken ct)
    {
        guard.RequireRole(UserRole.Owner, UserRole.HrManager);
        var p = await FindAsync(id, ct);
        if (p.Status is ProcessStatus.Completed or ProcessStatus.Cancelled) throw new ConflictException("Bu süreç zaten kapanmış.");
        p.Status = ProcessStatus.Cancelled;
        p.CancelledAt = guard.Now;
        p.CancelReason = Text.Clean(req.Reason, 300);
        p.SessionTokenHash = null;
        guard.Audit("process.cancelled", "SigningProcess", p.Id, p.CancelReason);
        await db.SaveChangesAsync(ct);
    }

    public const int MaxPhotos = 15;
    public const int MaxPhotoBytes = 10 * 1024 * 1024;

    /// <summary>
    /// Islak imzalı kâğıdın teslim alınması: İK kâğıdın fotoğraflarını yükler. Fotoğraflar olduğu gibi saklanır,
    /// ayrıca tek PDF'e çevrilir; ikisinin de SHA-256 özeti delil kaydına yazılır.
    /// </summary>
    public async Task<ProcessDetail> MarkWetSignatureAsync(Guid id, Guid docId, string? note, IReadOnlyList<UploadedFile> photos, CancellationToken ct)
    {
        guard.RequireRole(UserRole.Owner, UserRole.HrManager);
        var p = await FindAsync(id, ct);
        var d = p.Documents.FirstOrDefault(x => x.Id == docId) ?? throw new NotFoundException("Belge bulunamadı.");
        if (d.Method != SignatureMethod.WetSignature) throw new BadRequestException("Bu belge ıslak imzalı değil.");
        if (d.Status == DocumentStatus.Completed) throw new ConflictException("Bu belge zaten tamamlandı.");
        if (photos.Count == 0) throw new BadRequestException("Islak imzalı kâğıdın en az bir fotoğrafını yükleyin.");
        if (photos.Count > MaxPhotos) throw new BadRequestException($"En fazla {MaxPhotos} fotoğraf yüklenebilir.");
        foreach (var ph in photos)
        {
            if (ph.Data.Length > MaxPhotoBytes) throw new BadRequestException($"{ph.FileName}: fotoğraf en fazla 10 MB olabilir.");
            if (ImageType(ph.Data) is null) throw new BadRequestException($"{ph.FileName}: yalnız JPEG veya PNG fotoğraf yüklenebilir.");
        }
        var user = await db.Users.FirstAsync(u => u.Id == guard.UserId, ct);
        var slug = Slug(p.Employee!.FullName);
        var i = 0;
        foreach (var ph in photos)
        {
            var type = ImageType(ph.Data)!;
            db.ProcessFiles.Add(new ProcessFile
            {
                ProcessId = p.Id, ProcessDocumentId = d.Id, Kind = FileKind.WetPhoto, FileName = $"{d.Code}-{slug}-islak-imza-{++i}.{(type == "image/png" ? "png" : "jpg")}",
                ContentType = type, Data = ph.Data, Sha256 = Text.Sha256(ph.Data), CreatedAt = guard.Now, CreatedById = guard.UserId,
            });
        }
        var scan = pdf.ImagesToPdf(photos.Select(x => x.Data).ToList(), $"{d.Code} {d.Title} – ıslak imzalı nüsha ({p.Employee.FullName})");
        var scanHash = Text.Sha256(scan);
        db.ProcessFiles.Add(new ProcessFile
        {
            ProcessId = p.Id, ProcessDocumentId = d.Id, Kind = FileKind.WetScanPdf, FileName = $"{d.Code}-{slug}-islak-imzali.pdf",
            ContentType = "application/pdf", Data = scan, Sha256 = scanHash, CreatedAt = guard.Now, CreatedById = guard.UserId,
        });
        d.WetSignatureReceivedAt = guard.Now;
        d.WetSignatureNote = Text.Clean(note, 300) ?? $"{photos.Count} fotoğraf yüklendi.";
        d.EmployerSignedAt ??= guard.Now;
        engine.RecordEvidence(p, d, new Signer(SignerRole.Employer, user.FullName, user.Id, null, null, guard.Ip, guard.UserAgent), SignatureMethod.WetSignature,
            $"Islak imzalı belge teslim alındı; {photos.Count} fotoğraf, taranmış PDF SHA-256 {scanHash[..16]}…");
        d.Status = DocumentStatus.Completed;
        guard.Audit("process.wet.received", "SigningProcess", p.Id, $"{d.Code}: {photos.Count} fotoğraf · {d.WetSignatureNote}");
        await db.SaveChangesAsync(ct);
        await engine.TryCompleteAsync(p, ct);
        await db.SaveChangesAsync(ct);
        return await GetAsync(id, ct);
    }

    /// <summary>Sürece ait bir dosya (personele özel PDF, ıslak imza fotoğrafı veya taraması, onaylı dosya).</summary>
    public async Task<ProcessFile> FileAsync(Guid id, Guid fileId, CancellationToken ct)
    {
        var p = await FindAsync(id, ct);
        return await db.ProcessFiles.FirstOrDefaultAsync(f => f.Id == fileId && f.ProcessId == p.Id, ct) ?? throw new NotFoundException("Dosya bulunamadı.");
    }

    private static string? ImageType(byte[] b) =>
        b.Length > 4 && b[0] == 0xFF && b[1] == 0xD8 && b[2] == 0xFF ? "image/jpeg"
        : b.Length > 8 && b[0] == 0x89 && b[1] == 0x50 && b[2] == 0x4E && b[3] == 0x47 ? "image/png"
        : null;

    private static string Slug(string s)
    {
        var map = new Dictionary<char, char> { ['ç'] = 'c', ['ğ'] = 'g', ['ı'] = 'i', ['ö'] = 'o', ['ş'] = 's', ['ü'] = 'u' };
        var chars = s.ToLowerInvariant().Select(c => map.GetValueOrDefault(c, c)).Select(c => char.IsAsciiLetterOrDigit(c) ? c : '-');
        return string.Join('-', new string(chars.ToArray()).Split('-', StringSplitOptions.RemoveEmptyEntries));
    }

    // ---------- İşveren karşı imzası ----------

    private async Task<(SigningProcess P, ProcessDocument D, User U)> CountersignContextAsync(Guid id, Guid docId, CancellationToken ct)
    {
        guard.RequireRole(UserRole.Owner, UserRole.HrManager);
        var user = await db.Users.FirstAsync(u => u.Id == guard.UserId, ct);
        if (!user.CanCountersign) throw new ForbiddenException("İşveren adına imza yetkiniz yok. Şirket sahibi yetki verebilir.");
        var p = await FindAsync(id, ct);
        if (p.Status == ProcessStatus.Cancelled) throw new ConflictException("Süreç iptal edilmiş.");
        var d = p.Documents.FirstOrDefault(x => x.Id == docId) ?? throw new NotFoundException("Belge bulunamadı.");
        if (!d.RequiresEmployerSignature) throw new BadRequestException("Bu belge işveren imzası gerektirmiyor.");
        if (d.EmployerSignedAt is not null) throw new ConflictException("Bu belge işveren adına zaten imzalandı.");
        return (p, d, user);
    }

    private Signer EmployerSigner(User u) => new(SignerRole.Employer, string.IsNullOrEmpty(u.Title) ? u.FullName : $"{u.FullName} ({u.Title})",
        u.Id, u.Phone, engine.NationalIdOf(u), guard.Ip, guard.UserAgent);

    public async Task<ProcessDetail> CountersignApproveAsync(Guid id, Guid docId, CountersignApproval req, CancellationToken ct)
    {
        var (p, d, u) = await CountersignContextAsync(id, docId, ct);
        if (d.Method is SignatureMethod.MobileSignature or SignatureMethod.ESignature)
            throw new BadRequestException($"Bu belge işveren adına da {Methods.Label(d.Method)} ile imzalanmalı.");
        if (!hasher.Verify(u.PasswordHash, req.Password ?? "")) throw new BadRequestException("Şifre hatalı.");
        // İşveren imzası bir kez çizilir; sonraki belgelerde aynı imza kullanılır (yeniden çizilirse yenisi geçerli olur).
        var hasSignature = await db.ProcessFiles.AnyAsync(f => f.ProcessId == p.Id && f.Kind == FileKind.EmployerSignature, ct);
        if (!string.IsNullOrWhiteSpace(req.Signature))
        {
            var png = SigningService.ParseSignature(req.Signature);
            db.ProcessFiles.Add(new ProcessFile
            {
                ProcessId = p.Id, Kind = FileKind.EmployerSignature, FileName = "isveren-imzasi.png", ContentType = "image/png",
                Data = png, Sha256 = Text.Sha256(png), CreatedAt = guard.Now, CreatedById = u.Id,
            });
        }
        else if (!hasSignature) throw new BadRequestException("Lütfen imzanızı çizin.");
        engine.RecordEvidence(p, d, EmployerSigner(u), SignatureMethod.Approval, SignatureEngine.EmployerStatement);
        guard.Audit("process.countersigned", "SigningProcess", p.Id, d.Code);
        await db.SaveChangesAsync(ct);
        await engine.TryCompleteAsync(p, ct);
        await db.SaveChangesAsync(ct);
        return await GetAsync(id, ct);
    }

    public async Task<SignRequestStatusDto> CountersignMobileStartAsync(Guid id, Guid docId, CancellationToken ct)
    {
        var (p, d, u) = await CountersignContextAsync(id, docId, ct);
        if (d.Method != SignatureMethod.MobileSignature) throw new BadRequestException("Bu belge mobil imzalı değil.");
        var company = await db.Companies.FirstAsync(c => c.Id == p.CompanyId, ct);
        var req = await engine.StartMobileAsync(p, d, EmployerSigner(u), company.Name, ct);
        guard.Audit("process.countersign.mobile.started", "SigningProcess", p.Id, d.Code);
        await db.SaveChangesAsync(ct);
        return SigningService.Status(req);
    }

    public async Task<SignRequestStatusDto> CountersignMobileStatusAsync(Guid id, Guid docId, Guid requestId, CancellationToken ct)
    {
        guard.RequireRole(UserRole.Owner, UserRole.HrManager);
        var p = await FindAsync(id, ct);
        var d = p.Documents.FirstOrDefault(x => x.Id == docId) ?? throw new NotFoundException("Belge bulunamadı.");
        var req = await db.SignatureRequests.FirstOrDefaultAsync(r => r.Id == requestId && r.ProcessDocumentId == d.Id && r.SignerUserId == guard.UserId, ct)
                  ?? throw new NotFoundException("İmza isteği bulunamadı.");
        var u = await db.Users.FirstAsync(x => x.Id == guard.UserId, ct);
        var company = await db.Companies.FirstAsync(c => c.Id == p.CompanyId, ct);
        req = await engine.PollMobileAsync(p, d, req, EmployerSigner(u), company.Name, ct);
        return SigningService.Status(req);
    }

    public async Task<ESignData> CountersignESignDataAsync(Guid id, Guid docId, CancellationToken ct)
    {
        var (p, d, _) = await CountersignContextAsync(id, docId, ct);
        var company = await db.Companies.FirstAsync(c => c.Id == p.CompanyId, ct);
        return new ESignData(Convert.ToBase64String(await engine.PayloadAsync(d, company.Name, ct)), d.ContentHash, SignatureEngine.PayloadFileName(d));
    }

    public async Task<ProcessDetail> CountersignESignAsync(Guid id, Guid docId, ESignSubmit req, bool simulate, CancellationToken ct)
    {
        var (p, d, u) = await CountersignContextAsync(id, docId, ct);
        if (d.Method != SignatureMethod.ESignature) throw new BadRequestException("Bu belge e-imzalı değil.");
        var company = await db.Companies.FirstAsync(c => c.Id == p.CompanyId, ct);
        await engine.SubmitESignAsync(p, d, EmployerSigner(u), company.Name, req.SignatureBase64, simulate, ct);
        guard.Audit("process.countersigned", "SigningProcess", p.Id, $"{d.Code} (e-imza)");
        await db.SaveChangesAsync(ct);
        return await GetAsync(id, ct);
    }

    // ---------- PDF ----------

    public async Task<ProcessFile> PdfAsync(Guid id, CancellationToken ct)
    {
        var p = await FindAsync(id, ct);
        var file = await db.ProcessFiles.Where(f => f.ProcessId == p.Id && f.Kind == FileKind.Dossier).OrderByDescending(f => f.CreatedAt).FirstOrDefaultAsync(ct);
        if (file is not null) return file;
        // Tamamlanmamış süreç için o anki durumu gösteren taslak (kaydedilmez).
        return await engine.BuildPdfAsync(p, ct);
    }

    // ---------- Yardımcılar ----------

    private string Link(string token) => $"{options.PublicBaseUrl.TrimEnd('/')}/imza/{token}";

    /// <summary>SMS gönderilemezse süreç yine oluşur; hata giden mesajlar listesinde görünür, İK linki kopyalayıp başka yoldan iletebilir.</summary>
    private async Task<MessageLog?> SendInviteAsync(SigningProcess p, Company company, Employee e, string link, CancellationToken ct)
    {
        try
        {
            return await messages.SendSmsAsync(new OutgoingSms(company.Id, p.Id, p.PhoneSnapshot,
                $"{company.ShortName}: Merhaba {e.FirstName}, işe giriş evraklarınızı online onaylamak için: {link} Link {company.LinkValidDays} gün geçerlidir."), ct);
        }
        catch (AppException) { return null; }
    }

    private async Task<MessageLog?> SendInviteEmailAsync(SigningProcess p, Company company, Employee e, string link, CancellationToken ct) =>
        await messages.SendEmailAsync(new OutgoingEmail(company.Id, p.Id, p.EmailSnapshot ?? e.Email!, $"{company.Name} – işe giriş evraklarınız",
            $"Merhaba {e.FirstName},\n\n{company.Name} işe giriş evraklarınızı online onaylamanız için hazırladı.\n\n{link}\n\nLink {company.LinkValidDays} gün geçerlidir. " +
            (options.SmsEnabled ? "Giriş için telefonunuza SMS ile kod gönderilecektir." : "Giriş için bu e-posta adresine doğrulama kodu gönderilecektir.")), ct);

    private async Task<SigningProcess> FindAsync(Guid id, CancellationToken ct) =>
        await db.SigningProcesses.Include(x => x.Employee).Include(x => x.Documents).Include(x => x.Company)
            .FirstOrDefaultAsync(x => x.Id == id && x.CompanyId == guard.CompanyId, ct) ?? throw new NotFoundException("Süreç bulunamadı.");

    public static EvidenceDto ToDto(SignatureEvidence e) => new(e.Id, e.SignerRole, e.SignerName, e.Method, e.CreatedAt, e.Ip, e.UserAgent, e.ContentHash,
        e.Statement, e.ScrolledToEnd, e.ReadSeconds, e.Provider, e.ProviderTransactionId, e.CertificateSubject, e.CertificateSerial, e.CertificateIssuer, e.IsSimulated, e.IsRejection);
}

public static class MessageMap
{
    public static MessageDto ToDto(MessageLog m) => new(m.Id, m.Channel, m.Channel == MessageChannel.Sms ? Phone.Mask(m.To) : m.To, m.Subject, m.Body, m.Status, m.Provider, m.Error, m.CreatedAt);
}
