using System.Security.Cryptography;
using System.Text;
using ComodoPersonelImza.Application.Interfaces;
using ComodoPersonelImza.Domain.Entities;

namespace ComodoPersonelImza.Infrastructure.Services;

public sealed class InMemoryPersonelImzaService : IPersonelImzaService
{
    private readonly List<OnboardingPackageTemplate> _packages = [];
    private readonly List<EmployeeOnboardingDossier> _dossiers = [];
    private readonly object _sync = new();

    public InMemoryPersonelImzaService()
    {
        var pages30 = Enumerable.Range(1, 30).Select(i => new DocumentPageTemplate
        {
            PageNumber = i,
            Category = i <= 6 ? "İş Sözleşmesi" : i <= 14 ? "İSG & Güvenlik" : i <= 20 ? "KVKK & Gizlilik" : i <= 25 ? "Zimmet & İç Yönetmelik" : "Özlük & Beyan",
            Title = $"Sayfa {i} — İşe Giriş Resmi Evrak ve Taahhütname Maddesi #{i}",
            LegalReference = "4857 Sayılı İş Kanunu / 6331 Sayılı İSG Kanunu / 6698 Sayılı KVKK",
            ContentTemplate = "İşbu evrak sayfası personel tarafından okunmuş ve dijital olarak onaylanmıştır."
        }).ToList();

        _packages.Add(new OnboardingPackageTemplate
        {
            Id = "pkg_30_tam",
            Name = "30 Sayfalık Tam Kapsamlı İşe Giriş & Özlük Dosyası Paketi",
            Description = "Belirsiz Süreli İş Sözleşmesi, İSG Talimatnamesi, KVKK Açık Rıza, Zimmet, Gizlilik ve İç Yönetmelik (30 Sayfa)",
            Pages = pages30
        });
    }

    public IReadOnlyList<OnboardingPackageTemplate> GetPackages() => _packages;
    public IReadOnlyList<EmployeeOnboardingDossier> GetDossiers() => _dossiers.OrderByDescending(d => d.CreatedAtUtc).ToList();
    public EmployeeOnboardingDossier? GetDossierById(string id) => _dossiers.FirstOrDefault(d => d.Id == id);
    public EmployeeOnboardingDossier? GetDossierByToken(string token) => _dossiers.FirstOrDefault(d => d.SigningToken == token);

    public EmployeeOnboardingDossier CreateDossier(CreateDossierRequest request)
    {
        lock (_sync)
        {
            var pkg = _packages.FirstOrDefault(p => p.Id == request.PackageId) ?? _packages[0];
            var dossier = new EmployeeOnboardingDossier
            {
                PackageId = pkg.Id,
                PackageName = pkg.Name,
                CompanyName = string.IsNullOrWhiteSpace(request.CompanyName) ? "Comodo Teknoloji ve Ticaret A.Ş." : request.CompanyName,
                EmployeeName = request.EmployeeName,
                TcIdentityNo = request.TcIdentityNo,
                Phone = request.Phone,
                Email = request.Email,
                Position = request.Position,
                Department = request.Department,
                MonthlySalary = request.MonthlySalary,
                StartDate = request.StartDate,
                TotalPages = pkg.Pages.Count,
                ApprovedPagesCount = 0,
                Status = "pending",
                Approvals = pkg.Pages.Select(p => new PageApprovalRecord
                {
                    PageNumber = p.PageNumber,
                    IsApproved = false
                }).ToList()
            };
            _dossiers.Add(dossier);
            return dossier;
        }
    }

    public EmployeeOnboardingDossier? ApprovePage(string token, ApprovePageRequest request)
    {
        lock (_sync)
        {
            var d = GetDossierByToken(token);
            if (d is null) return null;
            var rec = d.Approvals.FirstOrDefault(a => a.PageNumber == request.PageNumber);
            if (rec is not null)
            {
                rec.IsApproved = true;
                rec.ApprovedAtUtc = DateTime.UtcNow.ToString("O");
                rec.IpAddress = request.IpAddress ?? "192.168.1.10";
                rec.DeclarationAccepted = "Okudum, anladım, onaylıyorum.";
            }
            d.ApprovedPagesCount = d.Approvals.Count(a => a.IsApproved);
            if (d.Status == "pending" && d.ApprovedPagesCount > 0)
                d.Status = "in_progress";
            return d;
        }
    }

    public EmployeeOnboardingDossier? ApproveAllPages(string token, string? ipAddress)
    {
        lock (_sync)
        {
            var d = GetDossierByToken(token);
            if (d is null) return null;
            var now = DateTime.UtcNow.ToString("O");
            foreach (var rec in d.Approvals)
            {
                if (!rec.IsApproved)
                {
                    rec.IsApproved = true;
                    rec.ApprovedAtUtc = now;
                    rec.IpAddress = ipAddress ?? "192.168.1.10";
                    rec.DeclarationAccepted = "Okudum, anladım, onaylıyorum.";
                }
            }
            d.ApprovedPagesCount = d.Approvals.Count;
            if (d.Status == "pending")
                d.Status = "in_progress";
            return d;
        }
    }

    public EmployeeOnboardingDossier? CompleteDossier(string token, CompleteSigningRequest request)
    {
        lock (_sync)
        {
            var d = ApproveAllPages(token, request.IpAddress);
            if (d is null) return null;
            d.SignatureDataUrl = request.SignatureDataUrl;
            d.CompletedAtUtc = DateTime.UtcNow.ToString("O");
            d.Status = "completed";
            var rawHashInput = $"{d.Id}|{d.EmployeeName}|{d.TcIdentityNo}|{d.CompletedAtUtc}|{d.TotalPages}";
            var hashBytes = SHA256.HashData(Encoding.UTF8.GetBytes(rawHashInput));
            d.VerificationHash = "TR-IMZA-" + Convert.ToHexString(hashBytes)[..16];
            return d;
        }
    }
}
