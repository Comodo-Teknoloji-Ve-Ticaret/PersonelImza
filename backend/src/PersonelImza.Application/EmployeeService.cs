using Microsoft.EntityFrameworkCore;
using PersonelImza.Domain;

namespace PersonelImza.Application;

public class EmployeeService(IAppDbContext db, ISecretProtector protector, AccessGuard guard)
{
    public static EmployeeDto ToDto(Employee e, SigningProcess? last = null) =>
        new(e.Id, e.FirstName, e.LastName, e.FullName, NationalId.Mask(e.NationalIdLast2), e.Phone, Domain.Phone.Display(e.Phone), e.Email,
            e.Position, e.Department, e.StartDate, e.IsArchived, e.CreatedAt, last?.Status, last?.Id);

    public async Task<Paged<EmployeeDto>> ListAsync(string? search, bool archived, int? page, int? size, CancellationToken ct)
    {
        var (p, s) = Paging.Clamp(page, size);
        var q = db.Employees.Where(e => e.CompanyId == guard.CompanyId && e.IsArchived == archived);
        if (Text.Clean(search, 80) is { } term)
        {
            var phone = Phone.Normalize(term);
            q = q.Where(e => (e.FirstName + " " + e.LastName).Contains(term) || (e.Position != null && e.Position.Contains(term)) ||
                             (e.Department != null && e.Department.Contains(term)) || (phone != null && e.Phone == phone));
        }
        var total = await q.CountAsync(ct);
        var rows = await q.OrderByDescending(e => e.CreatedAt).Skip((p - 1) * s).Take(s).ToListAsync(ct);
        var ids = rows.Select(r => r.Id).ToList();
        var lasts = (await db.SigningProcesses.Where(x => ids.Contains(x.EmployeeId)).ToListAsync(ct))
            .GroupBy(x => x.EmployeeId).ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.CreatedAt).First());
        return new Paged<EmployeeDto>(rows.Select(r => ToDto(r, lasts.GetValueOrDefault(r.Id))).ToList(), total, p, s);
    }

    public async Task<EmployeeDto> GetAsync(Guid id, CancellationToken ct) => ToDto(await FindAsync(id, ct));

    public async Task<EmployeeDto> CreateAsync(EmployeeRequest req, CancellationToken ct)
    {
        guard.RequireRole(UserRole.Owner, UserRole.HrManager);
        var e = new Employee { CompanyId = guard.CompanyId, CreatedAt = guard.Now };
        await ApplyAsync(e, req, ct);
        db.Employees.Add(e);
        guard.Audit("employee.created", "Employee", e.Id, e.FullName);
        await db.SaveChangesAsync(ct);
        return ToDto(e);
    }

    public async Task<EmployeeDto> UpdateAsync(Guid id, EmployeeRequest req, CancellationToken ct)
    {
        guard.RequireRole(UserRole.Owner, UserRole.HrManager);
        var e = await FindAsync(id, ct);
        await ApplyAsync(e, req, ct);
        guard.Audit("employee.updated", "Employee", e.Id, e.FullName);
        await db.SaveChangesAsync(ct);
        return ToDto(e);
    }

    public async Task SetArchivedAsync(Guid id, bool archived, CancellationToken ct)
    {
        guard.RequireRole(UserRole.Owner, UserRole.HrManager);
        var e = await FindAsync(id, ct);
        e.IsArchived = archived;
        e.UpdatedAt = guard.Now;
        guard.Audit(archived ? "employee.archived" : "employee.restored", "Employee", e.Id, e.FullName);
        await db.SaveChangesAsync(ct);
    }

    private async Task ApplyAsync(Employee e, EmployeeRequest r, CancellationToken ct)
    {
        e.FirstName = Text.Required(r.FirstName, 60, "Ad");
        e.LastName = Text.Required(r.LastName, 60, "Soyad");
        e.Phone = Text.PhoneRequired(r.Phone);
        e.Email = Text.Email(r.Email);
        e.Position = Text.Clean(r.Position, 100);
        e.Department = Text.Clean(r.Department, 100);
        e.StartDate = r.StartDate;
        e.UpdatedAt = guard.Now;
        if (Text.Clean(r.NationalId, 11) is { } tc)
        {
            if (!NationalId.IsValid(tc)) throw new BadRequestException("T.C. kimlik numarası geçersiz.", new Dictionary<string, string[]> { ["nationalId"] = ["Geçersiz numara."] });
            var fp = protector.Fingerprint(guard.CompanyId + ":" + tc);
            if (await db.Employees.AnyAsync(x => x.CompanyId == guard.CompanyId && x.NationalIdHash == fp && x.Id != e.Id, ct))
                throw new ConflictException("Bu T.C. kimlik numarasıyla kayıtlı bir personel zaten var.");
            e.NationalIdProtected = protector.Protect(tc);
            e.NationalIdHash = fp;
            e.NationalIdLast2 = tc[9..];
        }
    }

    private async Task<Employee> FindAsync(Guid id, CancellationToken ct) =>
        await db.Employees.FirstOrDefaultAsync(e => e.Id == id && e.CompanyId == guard.CompanyId, ct) ?? throw new NotFoundException("Personel bulunamadı.");
}
