namespace ComodoPersonelImza.Domain.Entities;

public sealed class DocumentPageTemplate
{
    public int PageNumber { get; set; }
    public string Category { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string LegalReference { get; set; } = string.Empty;
    public string ContentTemplate { get; set; } = string.Empty;
    public string DeclarationText { get; set; } = "Bu sayfayı baştan sona okudum, anladım ve içeriğini tamamen kabul ediyorum.";
}

public sealed class OnboardingPackageTemplate
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public List<DocumentPageTemplate> Pages { get; set; } = [];
}

public sealed class PageApprovalRecord
{
    public int PageNumber { get; set; }
    public bool IsApproved { get; set; }
    public string? ApprovedAtUtc { get; set; }
    public string? IpAddress { get; set; }
    public string? DeclarationAccepted { get; set; }
}

public sealed class EmployeeOnboardingDossier
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..10];
    public string SigningToken { get; set; } = Guid.NewGuid().ToString("N")[..14];
    public string PackageId { get; set; } = string.Empty;
    public string PackageName { get; set; } = string.Empty;
    public string CompanyName { get; set; } = "Comodo Teknoloji ve Ticaret A.Ş.";
    public string EmployeeName { get; set; } = string.Empty;
    public string TcIdentityNo { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Position { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public string MonthlySalary { get; set; } = string.Empty;
    public string StartDate { get; set; } = string.Empty;
    public string Status { get; set; } = "pending"; // pending | in_progress | completed
    public int TotalPages { get; set; }
    public int ApprovedPagesCount { get; set; }
    public string CreatedAtUtc { get; set; } = DateTime.UtcNow.ToString("O");
    public string? CompletedAtUtc { get; set; }
    public string? SignatureDataUrl { get; set; }
    public string? VerificationHash { get; set; }
    public List<PageApprovalRecord> Approvals { get; set; } = [];
}
