using ComodoPersonelImza.Domain.Entities;

namespace ComodoPersonelImza.Application.Interfaces;

public sealed record CreateDossierRequest(
    string PackageId,
    string CompanyName,
    string EmployeeName,
    string TcIdentityNo,
    string Phone,
    string Email,
    string Position,
    string Department,
    string MonthlySalary,
    string StartDate
);

public sealed record ApprovePageRequest(int PageNumber, string? IpAddress);
public sealed record CompleteSigningRequest(string SignatureDataUrl, string? IpAddress);

public interface IPersonelImzaService
{
    IReadOnlyList<OnboardingPackageTemplate> GetPackages();
    IReadOnlyList<EmployeeOnboardingDossier> GetDossiers();
    EmployeeOnboardingDossier? GetDossierById(string id);
    EmployeeOnboardingDossier? GetDossierByToken(string token);
    EmployeeOnboardingDossier CreateDossier(CreateDossierRequest request);
    EmployeeOnboardingDossier? ApprovePage(string token, ApprovePageRequest request);
    EmployeeOnboardingDossier? ApproveAllPages(string token, string? ipAddress);
    EmployeeOnboardingDossier? CompleteDossier(string token, CompleteSigningRequest request);
}
