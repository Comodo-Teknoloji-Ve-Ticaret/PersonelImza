using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using PersonelImza.Application;
using PersonelImza.Domain;
using PersonelImza.Infrastructure.Documents;
using PersonelImza.Infrastructure.Messaging;
using PersonelImza.Infrastructure.Persistence;
using PersonelImza.Infrastructure.Security;
using PersonelImza.Infrastructure.Signing;

namespace PersonelImza.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        var provider = config["Database:Provider"] ?? "SqlServer";
        var cs = config.GetConnectionString("Db") ?? throw new InvalidOperationException("ConnectionStrings:Db tanımlı değil (ortam değişkeni ConnectionStrings__Db).");
        services.AddDbContext<AppDbContext>(o =>
        {
            if (provider == "Sqlite") o.UseSqlite(cs);
            else o.UseSqlServer(cs, sql => sql.MigrationsHistoryTable(AppDbContext.MigrationsTable).EnableRetryOnFailure(3));
        });
        services.AddScoped<IAppDbContext>(sp => sp.GetRequiredService<AppDbContext>());

        // Şifreleme anahtarları veritabanında: sunucu değişse de şifreli kişisel veriler çözülebilir.
        services.AddDataProtection().SetApplicationName("PersonelImza").PersistKeysToDbContext<AppDbContext>();

        services.AddSingleton(TimeProvider.System);
        services.AddSingleton(config.GetSection("Jwt").Get<JwtOptions>() ?? new JwtOptions());
        services.AddSingleton(config.GetSection("Security").Get<SecurityOptions>() ?? new SecurityOptions());
        services.AddSingleton(config.GetSection("Signing").Get<SigningOptions>() ?? new SigningOptions());
        services.AddSingleton(config.GetSection("ESign").Get<ESignOptions>() ?? new ESignOptions());
        services.AddSingleton<IPasswordHasher, PasswordHasher>();
        services.AddSingleton<ITokenService, TokenService>();
        services.AddSingleton<ISecretProtector, SecretProtector>();
        services.AddSingleton<ITwoFactorService, TwoFactorService>();
        services.AddSingleton<IESignatureService, ESignatureService>();
        services.AddSingleton<IPdfService, PdfService>();
        services.AddSingleton<IExcelService, ExcelService>();
        services.AddHostedService<ReminderWorker>();
        services.AddSingleton<SimulatedMobileSignatureProvider>();
        services.AddScoped<IMobileSignatureGateway, MobileSignatureGateway>();
        services.AddScoped<ISettingsStore, SettingsStore>();
        services.AddScoped<IMessageService, MessageService>();
        services.AddScoped<Seeder>();
        services.AddHttpClient("sms", c => c.Timeout = TimeSpan.FromSeconds(20));
        services.AddHttpClient("mobilesign", c => c.Timeout = TimeSpan.FromSeconds(30));
        return services;
    }
}

public class SeedOptions
{
    public string AdminEmail { get; set; } = "";
    public string AdminPassword { get; set; } = "";
    public string AdminName { get; set; } = "Platform Yöneticisi";
    public bool Demo { get; set; }
    public string DemoOwnerEmail { get; set; } = "ik@ornek.test";
    public string DemoPassword { get; set; } = "";
}

/// <summary>İlk platform yöneticisi ve (isteğe bağlı) demo şirketi. Her açılışta çalışır, var olanı ellemez.</summary>
public class Seeder(AppDbContext db, IPasswordHasher hasher, ISecretProtector protector, IConfiguration config, TimeProvider time, ILogger<Seeder> log)
{
    public async Task RunAsync(CancellationToken ct)
    {
        var o = config.GetSection("Seed").Get<SeedOptions>() ?? new SeedOptions();
        var now = time.GetUtcNow().UtcDateTime;
        if (!string.IsNullOrWhiteSpace(o.AdminEmail) && !await db.Users.AnyAsync(u => u.Role == UserRole.PlatformAdmin, ct))
        {
            if (o.AdminPassword.Length < PasswordPolicy.MinLength)
                log.LogWarning("Seed:AdminPassword tanımlı değil veya kısa; platform yöneticisi oluşturulmadı.");
            else
            {
                db.Users.Add(new User { UserName = o.AdminEmail.ToLowerInvariant(), FullName = o.AdminName, Role = UserRole.PlatformAdmin, PasswordHash = hasher.Hash(o.AdminPassword), CreatedAt = now });
                await db.SaveChangesAsync(ct);
                log.LogInformation("Platform yöneticisi oluşturuldu: {Email}", o.AdminEmail);
            }
        }

        if (!o.Demo || o.DemoPassword.Length < PasswordPolicy.MinLength) return;
        if (await db.Companies.AnyAsync(ct))
        {
            // Mevcut demo şirketine sonradan eklenen hazır set (kurye franchise sözleşmeleri) bir kez kurulur.
            var demo = await db.Companies.FirstOrDefaultAsync(c => c.ShortName == "ORNEKGIDA", ct);
            if (demo is not null && !await db.DocumentPackages.IgnoreQueryFilters().AnyAsync(p => p.CompanyId == demo.Id && p.Name == FranchiseLibrary.PackageName, ct))
            {
                InstallFranchise(demo.Id, now);
                await db.SaveChangesAsync(ct);
            }
            return;
        }

        var company = new Company
        {
            Name = "Örnek Gıda Sanayi ve Ticaret Ltd. Şti.", ShortName = "ORNEKGIDA", TaxNumber = "1234567890", TaxOffice = "Antalya Kurumlar",
            Address = "Örnek Mah. Deneme Cad. No:1 Muratpaşa / Antalya", Phone = "02420000000", Email = "ik@ornek.test", PlanName = "Demo", CreatedAt = now,
        };
        db.Companies.Add(company);
        db.Users.Add(new User
        {
            CompanyId = company.Id, UserName = o.DemoOwnerEmail, FullName = "Elif Yönetici", Title = "Genel Müdür", Role = UserRole.Owner, CanCountersign = true,
            Phone = "905320000001", NationalIdProtected = protector.Protect("10000000146"), PasswordHash = hasher.Hash(o.DemoPassword), CreatedAt = now,
        });
        db.Users.Add(new User
        {
            CompanyId = company.Id, UserName = "uzman@ornek.test", FullName = "Mert İK Uzmanı", Title = "İK Uzmanı", Role = UserRole.HrManager,
            PasswordHash = hasher.Hash(o.DemoPassword), CreatedAt = now,
        });
        CompanyService.InstallLibrary(db, company.Id, now, null);
        InstallFranchise(company.Id, now);
        var people = new (string F, string L, string Tc, string Ph, string Pos, string Dep)[]
        {
            ("Ayşe", "Demir", "10000000078", "905330000204", "Satış Temsilcisi", "Satış"),
            ("Can", "Yılmaz", "10000000214", "905440000927", "Üretim Operatörü", "Üretim"),
            ("Zeynep", "Arslan", "10000000382", "905050000350", "Muhasebe Uzmanı", "Finans"),
        };
        foreach (var p in people)
        {
            db.Employees.Add(new Employee
            {
                CompanyId = company.Id, FirstName = p.F, LastName = p.L, NationalIdProtected = protector.Protect(p.Tc),
                NationalIdHash = protector.Fingerprint(company.Id + ":" + p.Tc), NationalIdLast2 = p.Tc[9..], Phone = p.Ph,
                Email = $"{p.F.ToLowerInvariant().Replace('ş', 's').Replace('ı', 'i')}@ornek.test", Position = p.Pos, Department = p.Dep,
                StartDate = DateOnly.FromDateTime(now.AddDays(7)), CreatedAt = now, UpdatedAt = now,
            });
        }
        await db.SaveChangesAsync(ct);
        log.LogInformation("Demo şirketi oluşturuldu: {Owner}", o.DemoOwnerEmail);
    }

    private void InstallFranchise(Guid companyId, DateTime now) =>
        CompanyService.InstallSet(db, companyId, now, null, FranchiseLibrary.All, FranchiseLibrary.PackageName,
            "Franchise sözleşmesi, ekleri, KVKK metinleri, talimatlar, taşıt kiralama ve KKD tutanağı. Personel boş alanları doldurur.", isDefault: false);
}
