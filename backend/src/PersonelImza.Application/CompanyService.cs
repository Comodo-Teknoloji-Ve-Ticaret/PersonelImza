using Microsoft.EntityFrameworkCore;
using PersonelImza.Domain;

namespace PersonelImza.Application;

/// <summary>Müşteri şirketleri (platform yöneticisi) ve şirketin kendi profili (şirket sahibi).</summary>
public class CompanyService(IAppDbContext db, IPasswordHasher hasher, AccessGuard guard)
{
    public async Task<IReadOnlyList<CompanyDto>> ListAsync(CancellationToken ct)
    {
        guard.RequireRole(UserRole.PlatformAdmin);
        var rows = await db.Companies.OrderBy(c => c.Name).ToListAsync(ct);
        var users = await db.Users.Where(u => u.CompanyId != null).GroupBy(u => u.CompanyId).Select(g => new { g.Key, N = g.Count() }).ToDictionaryAsync(x => x.Key!.Value, x => x.N, ct);
        var procs = await db.SigningProcesses.IgnoreQueryFilters().GroupBy(p => p.CompanyId).Select(g => new { g.Key, N = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.N, ct);
        return rows.Select(c => ToDto(c, users.GetValueOrDefault(c.Id), procs.GetValueOrDefault(c.Id))).ToList();
    }

    public async Task<CompanyDto> CreateAsync(CreateCompanyRequest req, CancellationToken ct)
    {
        guard.RequireRole(UserRole.PlatformAdmin);
        var company = new Company { CreatedAt = guard.Now };
        Apply(company, req.Company, platform: true);
        var email = UserService.NormalizeEmail(req.OwnerEmail);
        if (await db.Users.AnyAsync(u => u.UserName == email, ct)) throw new ConflictException("Bu e-posta ile kayıtlı bir kullanıcı var.");
        PasswordPolicy.Validate(req.OwnerPassword);
        db.Companies.Add(company);
        db.Users.Add(new User
        {
            CompanyId = company.Id,
            UserName = email,
            FullName = Text.Required(req.OwnerName, 120, "Yetkili adı"),
            Role = UserRole.Owner,
            CanCountersign = true,
            PasswordHash = hasher.Hash(req.OwnerPassword!),
            MustChangePassword = true,
            CreatedAt = guard.Now,
        });
        if (req.InstallLibrary) InstallLibrary(db, company.Id, guard.Now, guard.UserId);
        guard.Audit("company.created", "Company", company.Id, company.Name, company.Id);
        await db.SaveChangesAsync(ct);
        return ToDto(company, 1, 0);
    }

    public async Task<CompanyDto> UpdateAsync(Guid id, CompanyRequest req, CancellationToken ct)
    {
        guard.RequireRole(UserRole.PlatformAdmin);
        var company = await db.Companies.FirstOrDefaultAsync(c => c.Id == id, ct) ?? throw new NotFoundException("Şirket bulunamadı.");
        var deactivated = company.IsActive && !req.IsActive;
        Apply(company, req, platform: true);
        if (deactivated)
        {
            // Pasife alınan şirketin açık oturumları anında kapanır.
            await db.Users.Where(u => u.CompanyId == id).ExecuteUpdateAsync(s => s.SetProperty(u => u.SecurityStamp, Guid.NewGuid().ToString("N")), ct);
        }
        guard.Audit("company.updated", "Company", id, $"{company.Name}: aktif={company.IsActive}, plan={company.PlanName}", id);
        await db.SaveChangesAsync(ct);
        return ToDto(company, 0, 0);
    }

    public async Task<CompanyDto> ProfileAsync(CancellationToken ct)
    {
        var c = await db.Companies.FirstOrDefaultAsync(x => x.Id == guard.CompanyId, ct) ?? throw new NotFoundException();
        return ToDto(c, 0, 0);
    }

    public async Task<CompanyDto> UpdateProfileAsync(CompanyProfileRequest req, CancellationToken ct)
    {
        guard.RequireRole(UserRole.Owner);
        var c = await db.Companies.FirstOrDefaultAsync(x => x.Id == guard.CompanyId, ct) ?? throw new NotFoundException();
        if (req.AutoReminders is { } ar) c.AutoReminders = ar;
        Apply(c, new CompanyRequest(req.Name, req.ShortName, req.TaxNumber, req.TaxOffice, req.Address, req.Phone, req.Email, req.LinkValidDays,
            c.PlanName, c.PlanEndsAt, c.IsActive), platform: false);
        guard.Audit("company.profile.updated", "Company", c.Id, c.Name);
        await db.SaveChangesAsync(ct);
        return ToDto(c, 0, 0);
    }

    private static void Apply(Company c, CompanyRequest r, bool platform)
    {
        c.Name = Text.Required(r.Name, 200, "Ticari unvan");
        c.ShortName = Text.Clean(r.ShortName, 40) ?? c.Name.Split(' ')[0];
        c.TaxNumber = Text.Clean(r.TaxNumber, 11);
        if (c.TaxNumber is not null && (c.TaxNumber.Length is < 10 or > 11 || !c.TaxNumber.All(char.IsAsciiDigit)))
            throw new BadRequestException("Vergi numarası 10, T.C. kimlik no 11 haneli olmalıdır.");
        c.TaxOffice = Text.Clean(r.TaxOffice, 80);
        c.Address = Text.Clean(r.Address, 400);
        c.Phone = Text.Clean(r.Phone, 20);
        c.Email = Text.Email(r.Email);
        c.LinkValidDays = Math.Clamp(r.LinkValidDays ?? c.LinkValidDays, 1, 30);
        if (platform)
        {
            c.PlanName = Text.Clean(r.PlanName, 40) ?? c.PlanName;
            c.PlanEndsAt = r.PlanEndsAt;
            c.IsActive = r.IsActive;
        }
    }

    /// <summary>Örnek belge kütüphanesini ve varsayılan evrak setini şirkete kurar.</summary>
    public static void InstallLibrary(IAppDbContext db, Guid companyId, DateTime now, Guid? userId) =>
        InstallSet(db, companyId, now, userId, TemplateLibrary.All, "Standart işe giriş seti", "Yeni personel için tüm temel evraklar.", isDefault: true);

    public static void InstallSet(IAppDbContext db, Guid companyId, DateTime now, Guid? userId, IReadOnlyList<LibraryTemplate> templates,
        string name, string description, bool isDefault)
    {
        var package = new DocumentPackage
        {
            CompanyId = companyId,
            Name = name,
            Description = description,
            IsDefault = isDefault,
            CreatedAt = now,
            UpdatedAt = now,
        };
        var order = 0;
        foreach (var t in templates)
        {
            var template = new DocumentTemplate
            {
                CompanyId = companyId,
                Code = t.Code,
                Title = t.Title,
                Category = t.Category,
                Method = t.Method,
                RequiresEmployerSignature = t.RequiresEmployerSignature,
                LegalNote = t.LegalNote ?? TemplateLibrary.Disclaimer,
                CurrentVersion = 1,
                CreatedAt = now,
                UpdatedAt = now,
            };
            var content = t.Content.Trim();
            template.Versions.Add(new DocumentVersion { Version = 1, Content = content, ContentHash = Text.Sha256(content), CreatedAt = now, CreatedById = userId });
            db.DocumentTemplates.Add(template);
            package.Items.Add(new DocumentPackageItem { TemplateId = template.Id, Order = order++ });
        }
        db.DocumentPackages.Add(package);
    }

    private static CompanyDto ToDto(Company c, int users, int processes) =>
        new(c.Id, c.Name, c.ShortName, c.TaxNumber, c.TaxOffice, c.Address, c.Phone, c.Email, c.IsActive, c.LinkValidDays, c.AutoReminders, c.PlanName, c.PlanEndsAt, c.CreatedAt, users, processes);
}
