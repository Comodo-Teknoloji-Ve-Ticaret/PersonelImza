using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using PersonelImza.Application;
using PersonelImza.Domain;

namespace PersonelImza.Infrastructure.Persistence;

/// <summary>
/// Tüm tablolar "imza_" önekli (paylaşılan SQL Server veritabanında diğer uygulamalarla karışmaz).
/// Şirket verisi taşıyan tablolarda genel sorgu filtresi vardır: oturumdaki kullanıcı yalnız kendi şirketinin satırlarını görür.
/// Servisler ayrıca açıkça filtreler; bu ikinci savunma hattıdır.
/// </summary>
public class AppDbContext(DbContextOptions<AppDbContext> options, ICurrentUser? me = null) : DbContext(options), IAppDbContext, IDataProtectionKeyContext
{
    public const string Prefix = "imza_";
    public const string MigrationsTable = Prefix + "__EFMigrationsHistory";

    private Guid? TenantId => me?.CompanyId;

    public DbSet<Company> Companies => Set<Company>();
    public DbSet<User> Users => Set<User>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<DocumentTemplate> DocumentTemplates => Set<DocumentTemplate>();
    public DbSet<DocumentVersion> DocumentVersions => Set<DocumentVersion>();
    public DbSet<DocumentPackage> DocumentPackages => Set<DocumentPackage>();
    public DbSet<DocumentPackageItem> DocumentPackageItems => Set<DocumentPackageItem>();
    public DbSet<SigningProcess> SigningProcesses => Set<SigningProcess>();
    public DbSet<ProcessDocument> ProcessDocuments => Set<ProcessDocument>();
    public DbSet<SignatureEvidence> SignatureEvidences => Set<SignatureEvidence>();
    public DbSet<OtpChallenge> OtpChallenges => Set<OtpChallenge>();
    public DbSet<SignatureRequest> SignatureRequests => Set<SignatureRequest>();
    public DbSet<ProcessFile> ProcessFiles => Set<ProcessFile>();
    public DbSet<MessageLog> MessageLogs => Set<MessageLog>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<IntegrationSetting> IntegrationSettings => Set<IntegrationSetting>();
    public DbSet<DemoRequest> DemoRequests => Set<DemoRequest>();
    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

    private const int Max = 1_000_000; // SQL Server'da nvarchar(max)

    protected override void ConfigureConventions(ModelConfigurationBuilder b)
    {
        b.Properties<DateTime>().HaveConversion<UtcConverter>();
        b.Properties<DateTime?>().HaveConversion<NullableUtcConverter>();
        b.Properties<string>().HaveMaxLength(500);
    }

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Company>(e =>
        {
            e.ToTable(Prefix + "companies");
            e.Property(x => x.Name).HasMaxLength(200);
            e.Property(x => x.ShortName).HasMaxLength(40);
            e.Property(x => x.TaxNumber).HasMaxLength(11);
            e.Property(x => x.TaxOffice).HasMaxLength(80);
            e.Property(x => x.Phone).HasMaxLength(20);
            e.Property(x => x.Email).HasMaxLength(254);
            e.Property(x => x.PlanName).HasMaxLength(40);
        });
        b.Entity<User>(e =>
        {
            e.ToTable(Prefix + "users");
            e.Property(x => x.UserName).HasMaxLength(254);
            e.HasIndex(x => x.UserName).IsUnique();
            e.Property(x => x.FullName).HasMaxLength(120);
            e.Property(x => x.Phone).HasMaxLength(20);
            e.Property(x => x.Title).HasMaxLength(80);
            e.Property(x => x.PasswordHash).HasMaxLength(200);
            e.Property(x => x.SecurityStamp).HasMaxLength(64);
            e.Property(x => x.NationalIdProtected).HasMaxLength(1000);
            e.Property(x => x.TwoFactorSecretProtected).HasMaxLength(1000);
            e.Property(x => x.Role).HasConversion<string>().HasMaxLength(20);
            e.HasOne(x => x.Company).WithMany().HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);
        });
        b.Entity<RefreshToken>(e =>
        {
            e.ToTable(Prefix + "refresh_tokens");
            e.Property(x => x.TokenHash).HasMaxLength(64);
            e.HasIndex(x => x.TokenHash).IsUnique();
            e.HasIndex(x => x.FamilyId);
            e.Property(x => x.CreatedIp).HasMaxLength(64);
            e.Property(x => x.UserAgent).HasMaxLength(300);
            e.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<Employee>(e =>
        {
            e.ToTable(Prefix + "employees");
            e.Property(x => x.FirstName).HasMaxLength(60);
            e.Property(x => x.LastName).HasMaxLength(60);
            e.Property(x => x.NationalIdProtected).HasMaxLength(1000);
            e.Property(x => x.NationalIdHash).HasMaxLength(64);
            e.Property(x => x.NationalIdLast2).HasMaxLength(2);
            e.Property(x => x.Phone).HasMaxLength(20);
            e.Property(x => x.Email).HasMaxLength(254);
            e.Property(x => x.Position).HasMaxLength(100);
            e.Property(x => x.Department).HasMaxLength(100);
            e.Ignore(x => x.FullName);
            e.HasIndex(x => new { x.CompanyId, x.IsArchived, x.CreatedAt });
            e.HasIndex(x => new { x.CompanyId, x.NationalIdHash });
            e.HasOne<Company>().WithMany().HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);
            e.HasQueryFilter(x => x.CompanyId == TenantId);
        });
        b.Entity<DocumentTemplate>(e =>
        {
            e.ToTable(Prefix + "document_templates");
            e.Property(x => x.Code).HasMaxLength(20);
            e.Property(x => x.Title).HasMaxLength(200);
            e.Property(x => x.Category).HasMaxLength(60);
            e.Property(x => x.LegalNote).HasMaxLength(400);
            e.Property(x => x.Method).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Source).HasConversion<string>().HasMaxLength(10);
            e.HasIndex(x => new { x.CompanyId, x.Code }).IsUnique();
            e.HasOne<Company>().WithMany().HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);
            e.HasQueryFilter(x => x.CompanyId == TenantId);
        });
        b.Entity<DocumentVersion>(e =>
        {
            e.ToTable(Prefix + "document_versions");
            e.Property(x => x.Content).HasMaxLength(Max);
            e.Property(x => x.ContentHash).HasMaxLength(64);
            e.Property(x => x.PdfFileName).HasMaxLength(200);
            e.HasIndex(x => new { x.TemplateId, x.Version }).IsUnique();
            e.HasOne(x => x.Template).WithMany(t => t.Versions).HasForeignKey(x => x.TemplateId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<DocumentPackage>(e =>
        {
            e.ToTable(Prefix + "document_packages");
            e.Property(x => x.Name).HasMaxLength(120);
            e.Property(x => x.Description).HasMaxLength(400);
            e.HasOne<Company>().WithMany().HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);
            e.HasQueryFilter(x => x.CompanyId == TenantId);
        });
        b.Entity<DocumentPackageItem>(e =>
        {
            e.ToTable(Prefix + "document_package_items");
            e.HasKey(x => new { x.PackageId, x.TemplateId });
            e.HasOne(x => x.Package).WithMany(p => p.Items).HasForeignKey(x => x.PackageId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Template).WithMany().HasForeignKey(x => x.TemplateId).OnDelete(DeleteBehavior.NoAction);
        });
        b.Entity<SigningProcess>(e =>
        {
            e.ToTable(Prefix + "signing_processes");
            e.Property(x => x.PackageName).HasMaxLength(120);
            e.Property(x => x.TokenHash).HasMaxLength(64);
            e.HasIndex(x => x.TokenHash).IsUnique();
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.PhoneSnapshot).HasMaxLength(20);
            e.Property(x => x.EmailSnapshot).HasMaxLength(254);
            e.Property(x => x.CancelReason).HasMaxLength(300);
            e.Property(x => x.SessionTokenHash).HasMaxLength(64);
            e.HasIndex(x => new { x.CompanyId, x.CreatedAt });
            e.HasIndex(x => new { x.CompanyId, x.Status });
            e.HasIndex(x => x.EmployeeId);
            e.HasOne(x => x.Company).WithMany().HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Employee).WithMany().HasForeignKey(x => x.EmployeeId).OnDelete(DeleteBehavior.Restrict);
            e.HasQueryFilter(x => x.CompanyId == TenantId);
        });
        b.Entity<ProcessDocument>(e =>
        {
            e.ToTable(Prefix + "process_documents");
            e.Property(x => x.Code).HasMaxLength(20);
            e.Property(x => x.Title).HasMaxLength(200);
            e.Property(x => x.Method).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Source).HasConversion<string>().HasMaxLength(10);
            e.Property(x => x.RenderedContent).HasMaxLength(Max);
            e.Property(x => x.ContentHash).HasMaxLength(64);
            e.Property(x => x.WetSignatureNote).HasMaxLength(300);
            e.Property(x => x.RejectReason).HasMaxLength(500);
            e.HasIndex(x => new { x.ProcessId, x.Order });
            e.HasOne(x => x.Process).WithMany(p => p.Documents).HasForeignKey(x => x.ProcessId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<DocumentVersion>().WithMany().HasForeignKey(x => x.VersionId).OnDelete(DeleteBehavior.NoAction);
        });
        b.Entity<SignatureEvidence>(e =>
        {
            e.ToTable(Prefix + "signature_evidences");
            e.Property(x => x.SignerRole).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Method).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.SignerName).HasMaxLength(200);
            e.Property(x => x.Ip).HasMaxLength(64);
            e.Property(x => x.UserAgent).HasMaxLength(300);
            e.Property(x => x.ContentHash).HasMaxLength(64);
            e.Property(x => x.Statement).HasMaxLength(400);
            e.Property(x => x.Provider).HasMaxLength(60);
            e.Property(x => x.ProviderTransactionId).HasMaxLength(120);
            e.Property(x => x.SignatureValue).HasMaxLength(Max);
            e.Property(x => x.CertificateSubject).HasMaxLength(400);
            e.Property(x => x.CertificateSerial).HasMaxLength(100);
            e.Property(x => x.CertificateIssuer).HasMaxLength(400);
            e.HasIndex(x => x.ProcessId);
            e.HasIndex(x => x.ProcessDocumentId);
            e.HasOne(x => x.ProcessDocument).WithMany(d => d.Evidences).HasForeignKey(x => x.ProcessDocumentId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<OtpChallenge>(e =>
        {
            e.ToTable(Prefix + "otp_challenges");
            e.Property(x => x.Purpose).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.CodeHash).HasMaxLength(64);
            e.Property(x => x.SentTo).HasMaxLength(40);
            e.Property(x => x.Ip).HasMaxLength(64);
            e.HasIndex(x => new { x.ProcessId, x.CreatedAt });
            e.HasOne<SigningProcess>().WithMany().HasForeignKey(x => x.ProcessId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<SignatureRequest>(e =>
        {
            e.ToTable(Prefix + "signature_requests");
            e.Property(x => x.SignerRole).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Method).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Provider).HasMaxLength(60);
            e.Property(x => x.TransactionId).HasMaxLength(120);
            e.Property(x => x.Phone).HasMaxLength(20);
            e.Property(x => x.DataHash).HasMaxLength(64);
            e.Property(x => x.Error).HasMaxLength(400);
            e.Property(x => x.Ip).HasMaxLength(64);
            e.Property(x => x.UserAgent).HasMaxLength(300);
            e.HasIndex(x => new { x.ProcessDocumentId, x.CreatedAt });
            e.HasOne<ProcessDocument>().WithMany().HasForeignKey(x => x.ProcessDocumentId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<ProcessFile>(e =>
        {
            e.ToTable(Prefix + "process_files");
            e.Property(x => x.Kind).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.FileName).HasMaxLength(200);
            e.Property(x => x.ContentType).HasMaxLength(60);
            e.Property(x => x.Sha256).HasMaxLength(64);
            e.HasIndex(x => x.ProcessId);
            e.HasIndex(x => new { x.ProcessDocumentId, x.Kind });
            e.HasOne<SigningProcess>().WithMany().HasForeignKey(x => x.ProcessId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<MessageLog>(e =>
        {
            e.ToTable(Prefix + "message_logs");
            e.Property(x => x.Channel).HasConversion<string>().HasMaxLength(10);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.To).HasMaxLength(254);
            e.Property(x => x.Subject).HasMaxLength(250);
            e.Property(x => x.Body).HasMaxLength(4000);
            e.Property(x => x.Provider).HasMaxLength(40);
            e.Property(x => x.ProviderMessageId).HasMaxLength(120);
            e.Property(x => x.Error).HasMaxLength(400);
            e.HasIndex(x => new { x.CompanyId, x.CreatedAt });
            e.HasIndex(x => x.ProcessId);
        });
        b.Entity<AuditLog>(e =>
        {
            e.ToTable(Prefix + "audit_logs");
            e.Property(x => x.Action).HasMaxLength(64);
            e.Property(x => x.UserName).HasMaxLength(254);
            e.Property(x => x.Entity).HasMaxLength(64);
            e.Property(x => x.EntityId).HasMaxLength(64);
            e.Property(x => x.Details).HasMaxLength(2000);
            e.Property(x => x.Ip).HasMaxLength(64);
            e.HasIndex(x => new { x.CompanyId, x.Id });
            e.HasIndex(x => x.CreatedAt);
        });
        b.Entity<IntegrationSetting>(e =>
        {
            e.ToTable(Prefix + "integration_settings");
            e.HasKey(x => x.Key);
            e.Property(x => x.Key).HasMaxLength(64);
            e.Property(x => x.Value).HasMaxLength(4000);
        });
        b.Entity<DemoRequest>(e =>
        {
            e.ToTable(Prefix + "demo_requests");
            e.Property(x => x.FullName).HasMaxLength(120);
            e.Property(x => x.CompanyName).HasMaxLength(200);
            e.Property(x => x.Phone).HasMaxLength(20);
            e.Property(x => x.Email).HasMaxLength(254);
            e.Property(x => x.EmployeeCount).HasMaxLength(30);
            e.Property(x => x.Message).HasMaxLength(1000);
            e.Property(x => x.Source).HasMaxLength(200);
            e.Property(x => x.Notes).HasMaxLength(1000);
            e.Property(x => x.Ip).HasMaxLength(64);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            e.HasIndex(x => x.CreatedAt);
        });
        b.Entity<DataProtectionKey>(e =>
        {
            e.ToTable(Prefix + "data_protection_keys");
            e.Property(x => x.FriendlyName).HasMaxLength(200);
            e.Property(x => x.Xml).HasMaxLength(10000);
        });
    }

    private class UtcConverter() : ValueConverter<DateTime, DateTime>(
        v => v.Kind == DateTimeKind.Utc ? v : v.ToUniversalTime(), v => DateTime.SpecifyKind(v, DateTimeKind.Utc));

    private class NullableUtcConverter() : ValueConverter<DateTime?, DateTime?>(
        v => v == null ? v : v.Value.Kind == DateTimeKind.Utc ? v : v.Value.ToUniversalTime(),
        v => v == null ? v : DateTime.SpecifyKind(v.Value, DateTimeKind.Utc));
}

/// <summary>dotnet ef migrations için (SQL Server).</summary>
public class DesignTimeFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer("Server=.;Database=design;Trusted_Connection=True;TrustServerCertificate=True", s => s.MigrationsHistoryTable(AppDbContext.MigrationsTable))
            .Options);
}
