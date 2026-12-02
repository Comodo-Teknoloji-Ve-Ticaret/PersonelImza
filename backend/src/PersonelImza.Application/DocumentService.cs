using Microsoft.EntityFrameworkCore;
using PersonelImza.Domain;

namespace PersonelImza.Application;

/// <summary>Belge şablonları (sürümlü) ve evrak setleri.</summary>
public class DocumentService(IAppDbContext db, IPdfService pdf, AccessGuard guard)
{
    public const int MaxContentLength = 200_000;
    public const int MaxPdfBytes = 20 * 1024 * 1024;

    public IReadOnlyList<FieldInfo> Fields() => DocumentText.Fields.Select(f => new FieldInfo(f.Key, f.Label)).ToList();

    public async Task<IReadOnlyList<TemplateListItem>> ListTemplatesAsync(bool includeInactive, CancellationToken ct)
    {
        var rows = await db.DocumentTemplates.Where(t => t.CompanyId == guard.CompanyId && (includeInactive || t.IsActive))
            .OrderBy(t => t.Code).ToListAsync(ct);
        var ids = rows.Select(r => r.Id).ToList();
        var pages = await PageCountsAsync(rows.ToDictionary(r => r.Id, r => r.CurrentVersion), ct);
        return rows.Select(t => new TemplateListItem(t.Id, t.Code, t.Title, t.Category, t.Method, t.Source, t.RequiresEmployerSignature, t.LegalNote, t.IsActive,
            t.CurrentVersion, pages.GetValueOrDefault(t.Id), t.UpdatedAt)).ToList();
    }

    public async Task<TemplateDto> GetTemplateAsync(Guid id, CancellationToken ct)
    {
        var t = await FindTemplateAsync(id, ct);
        // PDF baytları liste için yüklenmez.
        var versions = await db.DocumentVersions.Where(v => v.TemplateId == id).OrderByDescending(v => v.Version)
            .Select(v => new { v.Version, v.Content, v.ContentHash, v.PageCount, v.PdfFileName, v.CreatedAt }).ToListAsync(ct);
        var cur = versions.First(v => v.Version == t.CurrentVersion);
        int Pages(string content, int stored) => t.Source == DocumentSource.Pdf ? stored : DocumentText.PageCount(content);
        return new TemplateDto(t.Id, t.Code, t.Title, t.Category, t.Method, t.Source, t.RequiresEmployerSignature, t.LegalNote, t.IsActive, t.CurrentVersion,
            cur.Content, cur.ContentHash, Pages(cur.Content, cur.PageCount), cur.PdfFileName,
            versions.Select(v => new VersionInfo(v.Version, v.ContentHash, Pages(v.Content, v.PageCount), v.PdfFileName, v.CreatedAt)).ToList());
    }

    public async Task<TemplateDto> CreateTemplateAsync(TemplateRequest req, CancellationToken ct)
    {
        guard.RequireRole(UserRole.Owner, UserRole.HrManager);
        var t = new DocumentTemplate { CompanyId = guard.CompanyId, CreatedAt = guard.Now, CurrentVersion = 1 };
        await ApplyAsync(t, req, ct);
        var content = ValidateContent(req.Content);
        t.Versions.Add(new DocumentVersion { Version = 1, Content = content, ContentHash = Text.Sha256(content), CreatedAt = guard.Now, CreatedById = guard.UserId });
        db.DocumentTemplates.Add(t);
        guard.Audit("template.created", "DocumentTemplate", t.Id, $"{t.Code} {t.Title}");
        await db.SaveChangesAsync(ct);
        return await GetTemplateAsync(t.Id, ct);
    }

    public async Task<TemplateDto> UpdateTemplateAsync(Guid id, TemplateRequest req, CancellationToken ct)
    {
        guard.RequireRole(UserRole.Owner, UserRole.HrManager);
        var t = await FindTemplateAsync(id, ct);
        await ApplyAsync(t, req, ct);
        if (t.Source == DocumentSource.Pdf)
        {
            // PDF belgede metin yoktur; yeni sürüm dosya yüklenerek açılır.
            guard.Audit("template.updated", "DocumentTemplate", t.Id, $"{t.Code} (bilgiler)");
            await db.SaveChangesAsync(ct);
            return await GetTemplateAsync(t.Id, ct);
        }
        var content = ValidateContent(req.Content);
        var hash = Text.Sha256(content);
        var current = await db.DocumentVersions.FirstAsync(v => v.TemplateId == id && v.Version == t.CurrentVersion, ct);
        if (current.ContentHash != hash)
        {
            // Metin değişti: eski sürüm korunur, yeni sürüm açılır.
            t.CurrentVersion++;
            db.DocumentVersions.Add(new DocumentVersion { TemplateId = t.Id, Version = t.CurrentVersion, Content = content, ContentHash = hash, CreatedAt = guard.Now, CreatedById = guard.UserId });
        }
        guard.Audit("template.updated", "DocumentTemplate", t.Id, $"{t.Code} v{t.CurrentVersion}");
        await db.SaveChangesAsync(ct);
        return await GetTemplateAsync(t.Id, ct);
    }

    // ---------- PDF belgeler ----------

    /// <summary>Şirketin kendi PDF'iyle yeni belge. Personele gönderilirken her sayfaya ad soyad ve T.C. kimlik no basılır.</summary>
    public async Task<TemplateDto> CreatePdfTemplateAsync(TemplateRequest req, UploadedFile file, CancellationToken ct)
    {
        guard.RequireRole(UserRole.Owner, UserRole.HrManager);
        var (data, pages) = ValidatePdf(file);
        var t = new DocumentTemplate { CompanyId = guard.CompanyId, CreatedAt = guard.Now, CurrentVersion = 1, Source = DocumentSource.Pdf };
        await ApplyAsync(t, req, ct);
        t.Versions.Add(NewPdfVersion(1, file, data, pages));
        db.DocumentTemplates.Add(t);
        guard.Audit("template.created", "DocumentTemplate", t.Id, $"{t.Code} {t.Title} (PDF, {pages} sayfa)");
        await db.SaveChangesAsync(ct);
        return await GetTemplateAsync(t.Id, ct);
    }

    public async Task<TemplateDto> UploadPdfVersionAsync(Guid id, UploadedFile file, CancellationToken ct)
    {
        guard.RequireRole(UserRole.Owner, UserRole.HrManager);
        var t = await FindTemplateAsync(id, ct);
        if (t.Source != DocumentSource.Pdf) throw new BadRequestException("Bu belge metin tabanlı; PDF yüklenemez.");
        var (data, pages) = ValidatePdf(file);
        var hash = Text.Sha256(data);
        var currentHash = await db.DocumentVersions.Where(v => v.TemplateId == id && v.Version == t.CurrentVersion).Select(v => v.ContentHash).FirstAsync(ct);
        if (currentHash == hash) throw new ConflictException("Yüklenen dosya mevcut sürümle aynı.");
        t.CurrentVersion++;
        t.UpdatedAt = guard.Now;
        var v = NewPdfVersion(t.CurrentVersion, file, data, pages);
        v.TemplateId = t.Id;
        db.DocumentVersions.Add(v);
        guard.Audit("template.pdf.uploaded", "DocumentTemplate", t.Id, $"{t.Code} v{t.CurrentVersion} ({pages} sayfa)");
        await db.SaveChangesAsync(ct);
        return await GetTemplateAsync(t.Id, ct);
    }

    /// <summary>Şablon PDF'i; önizlemede örnek personelin bilgileri basılmış olarak döner.</summary>
    public async Task<(byte[] Data, string FileName)> PdfFileAsync(Guid id, bool preview, CancellationToken ct)
    {
        var t = await FindTemplateAsync(id, ct);
        if (t.Source != DocumentSource.Pdf) throw new NotFoundException("Bu belgenin PDF'i yok.");
        var v = await db.DocumentVersions.FirstAsync(x => x.TemplateId == id && x.Version == t.CurrentVersion, ct);
        if (!preview) return (v.PdfData!, v.PdfFileName ?? $"{t.Code}.pdf");
        var company = await db.Companies.FirstAsync(c => c.Id == guard.CompanyId, ct);
        var stamp = new IdentityStamp(company.Name, SampleEmployee.FullName, "12345678950", SampleEmployee.Position, SampleEmployee.StartDate?.ToString("dd.MM.yyyy"),
            t.Code, TimeZoneInfo.ConvertTimeFromUtc(guard.Now, Turkey).ToString("dd.MM.yyyy"));
        return (pdf.StampIdentity(v.PdfData!, stamp), $"{t.Code}-onizleme.pdf");
    }

    private (byte[] Data, int Pages) ValidatePdf(UploadedFile file)
    {
        if (file.Data.Length == 0) throw new BadRequestException("Dosya boş.");
        if (file.Data.Length > MaxPdfBytes) throw new BadRequestException("PDF en fazla 20 MB olabilir.");
        if (file.Data.Length < 5 || System.Text.Encoding.ASCII.GetString(file.Data, 0, 5) != "%PDF-") throw new BadRequestException("Dosya PDF değil.");
        return (file.Data, pdf.Inspect(file.Data));
    }

    private DocumentVersion NewPdfVersion(int version, UploadedFile file, byte[] data, int pages) => new()
    {
        Version = version,
        Content = "",
        ContentHash = Text.Sha256(data),
        PdfData = data,
        PdfFileName = Text.Clean(Path.GetFileName(file.FileName), 200) ?? "belge.pdf",
        PageCount = pages,
        CreatedAt = guard.Now,
        CreatedById = guard.UserId,
    };

    /// <summary>Şablonların güncel sürümlerinin sayfa sayısı (PDF baytları yüklenmeden).</summary>
    private async Task<Dictionary<Guid, int>> PageCountsAsync(Dictionary<Guid, int> currentVersions, CancellationToken ct)
    {
        var ids = currentVersions.Keys.ToList();
        var rows = await db.DocumentVersions.Where(v => ids.Contains(v.TemplateId))
            .Select(v => new { v.TemplateId, v.Version, v.Content, v.PageCount, IsPdf = v.PdfData != null }).ToListAsync(ct);
        return rows.Where(v => currentVersions[v.TemplateId] == v.Version)
            .ToDictionary(v => v.TemplateId, v => v.IsPdf ? v.PageCount : DocumentText.PageCount(v.Content));
    }

    public async Task<string> PreviewAsync(PreviewRequest req, CancellationToken ct)
    {
        var content = ValidateContent(req.Content);
        var company = await db.Companies.FirstAsync(c => c.Id == guard.CompanyId, ct);
        Employee? e = req.EmployeeId is { } eid ? await db.Employees.FirstOrDefaultAsync(x => x.Id == eid && x.CompanyId == guard.CompanyId, ct) : null;
        return DocumentText.Render(content, Values(company, e ?? SampleEmployee, guard.Now));
    }

    public async Task InstallLibraryAsync(CancellationToken ct)
    {
        guard.RequireRole(UserRole.Owner);
        var existing = await db.DocumentTemplates.Where(t => t.CompanyId == guard.CompanyId).Select(t => t.Code).ToListAsync(ct);
        if (existing.Count > 0) throw new ConflictException("Kütüphane yalnız boş şirkete kurulabilir. Tek tek yeni belge ekleyebilirsiniz.");
        CompanyService.InstallLibrary(db, guard.CompanyId, guard.Now, guard.UserId);
        guard.Audit("template.library.installed", "Company", guard.CompanyId);
        await db.SaveChangesAsync(ct);
    }

    // ---------- Evrak setleri ----------

    public async Task<IReadOnlyList<PackageDto>> ListPackagesAsync(CancellationToken ct)
    {
        var rows = await db.DocumentPackages.Where(p => p.CompanyId == guard.CompanyId)
            .Include(p => p.Items).ThenInclude(i => i.Template).OrderByDescending(p => p.IsDefault).ThenBy(p => p.Name).ToListAsync(ct);
        var current = rows.SelectMany(r => r.Items).Select(i => i.Template!).DistinctBy(t => t.Id).ToDictionary(t => t.Id, t => t.CurrentVersion);
        var pages = await PageCountsAsync(current, ct);
        return rows.Select(p => new PackageDto(p.Id, p.Name, p.Description, p.IsDefault, p.IsActive,
            p.Items.OrderBy(i => i.Order).Select(i => new PackageItemDto(i.TemplateId, i.Template!.Code, i.Template.Title, i.Template.Method, i.Order)).ToList(),
            p.Items.Sum(i => pages.GetValueOrDefault(i.TemplateId)))).ToList();
    }

    public async Task<PackageDto> SavePackageAsync(Guid? id, PackageRequest req, CancellationToken ct)
    {
        guard.RequireRole(UserRole.Owner, UserRole.HrManager);
        var ids = (req.TemplateIds ?? []).Distinct().ToList();
        if (ids.Count == 0) throw new BadRequestException("Sete en az bir belge ekleyin.");
        var valid = await db.DocumentTemplates.CountAsync(t => ids.Contains(t.Id) && t.CompanyId == guard.CompanyId, ct);
        if (valid != ids.Count) throw new BadRequestException("Sette geçersiz belge var.");

        DocumentPackage p;
        if (id is { } pid)
        {
            p = await db.DocumentPackages.Include(x => x.Items).FirstOrDefaultAsync(x => x.Id == pid && x.CompanyId == guard.CompanyId, ct)
                ?? throw new NotFoundException("Evrak seti bulunamadı.");
            db.DocumentPackageItems.RemoveRange(p.Items);
            p.Items = [];
        }
        else
        {
            p = new DocumentPackage { CompanyId = guard.CompanyId, CreatedAt = guard.Now };
            db.DocumentPackages.Add(p);
        }
        p.Name = Text.Required(req.Name, 120, "Set adı");
        p.Description = Text.Clean(req.Description, 400);
        p.IsActive = req.IsActive;
        p.UpdatedAt = guard.Now;
        if (req.IsDefault && !p.IsDefault)
            await db.DocumentPackages.Where(x => x.CompanyId == guard.CompanyId && x.IsDefault).ExecuteUpdateAsync(s => s.SetProperty(x => x.IsDefault, false), ct);
        p.IsDefault = req.IsDefault;
        for (var i = 0; i < ids.Count; i++) p.Items.Add(new DocumentPackageItem { PackageId = p.Id, TemplateId = ids[i], Order = i });
        guard.Audit(id is null ? "package.created" : "package.updated", "DocumentPackage", p.Id, $"{p.Name} ({ids.Count} belge)");
        await db.SaveChangesAsync(ct);
        return (await ListPackagesAsync(ct)).First(x => x.Id == p.Id);
    }

    public async Task DeletePackageAsync(Guid id, CancellationToken ct)
    {
        guard.RequireRole(UserRole.Owner, UserRole.HrManager);
        var p = await db.DocumentPackages.FirstOrDefaultAsync(x => x.Id == id && x.CompanyId == guard.CompanyId, ct) ?? throw new NotFoundException();
        p.IsActive = false;
        p.IsDefault = false;
        guard.Audit("package.archived", "DocumentPackage", p.Id, p.Name);
        await db.SaveChangesAsync(ct);
    }

    // ---------- Yardımcılar ----------

    private static readonly Employee SampleEmployee = new()
    {
        FirstName = "Ayşe", LastName = "Örnek", NationalIdLast2 = "46", Phone = "905321234567",
        Position = "Satış Temsilcisi", Department = "Satış", StartDate = DateOnly.FromDateTime(DateTime.Today.AddDays(7)),
    };

    public static Dictionary<string, string> Values(Company c, Employee e, DateTime now) => new()
    {
        ["ad_soyad"] = e.FullName,
        ["tckn"] = NationalId.Mask(e.NationalIdLast2),
        ["telefon"] = Phone.Display(e.Phone),
        ["pozisyon"] = e.Position ?? "",
        ["departman"] = e.Department ?? "",
        ["ise_baslama"] = e.StartDate?.ToString("dd.MM.yyyy") ?? "",
        ["sirket_unvani"] = c.Name,
        ["sirket_adresi"] = c.Address ?? "",
        ["vergi_no"] = c.TaxNumber ?? "",
        ["bugun"] = TimeZoneInfo.ConvertTimeFromUtc(now, Turkey).ToString("dd.MM.yyyy"),
    };

    public static readonly TimeZoneInfo Turkey = TryZone("Europe/Istanbul") ?? TryZone("Turkey Standard Time") ?? TimeZoneInfo.CreateCustomTimeZone("TR", TimeSpan.FromHours(3), "TR", "TR");

    private static TimeZoneInfo? TryZone(string id)
    {
        try { return TimeZoneInfo.FindSystemTimeZoneById(id); }
        catch (Exception) { return null; }
    }

    private static string ValidateContent(string? content)
    {
        var c = (content ?? "").Replace("\r\n", "\n").Trim();
        if (c.Length < 20) throw new BadRequestException("Belge metni çok kısa.");
        if (c.Length > MaxContentLength) throw new BadRequestException("Belge metni çok uzun.");
        var unknown = DocumentText.UnknownFields(c).Distinct().ToList();
        if (unknown.Count > 0) throw new BadRequestException($"Tanımsız alan: {string.Join(", ", unknown.Select(u => "{{" + u + "}}"))}");
        return c;
    }

    private async Task ApplyAsync(DocumentTemplate t, TemplateRequest r, CancellationToken ct)
    {
        if (!Enum.IsDefined(r.Method)) throw new BadRequestException("Geçersiz imza yöntemi.");
        var code = Text.Required(r.Code, 20, "Belge kodu").ToUpperInvariant();
        if (await db.DocumentTemplates.AnyAsync(x => x.CompanyId == guard.CompanyId && x.Code == code && x.Id != t.Id, ct))
            throw new ConflictException($"{code} kodlu bir belge zaten var.");
        t.Code = code;
        t.Title = Text.Required(r.Title, 200, "Belge adı");
        t.Category = Text.Clean(r.Category, 60);
        t.Method = r.Method;
        t.RequiresEmployerSignature = r.RequiresEmployerSignature;
        t.LegalNote = Text.Clean(r.LegalNote, 400);
        t.IsActive = r.IsActive;
        t.UpdatedAt = guard.Now;
    }

    private async Task<DocumentTemplate> FindTemplateAsync(Guid id, CancellationToken ct) =>
        await db.DocumentTemplates.FirstOrDefaultAsync(t => t.Id == id && t.CompanyId == guard.CompanyId, ct) ?? throw new NotFoundException("Belge bulunamadı.");
}
