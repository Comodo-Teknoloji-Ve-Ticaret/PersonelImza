using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PersonelImza.Domain;

namespace PersonelImza.Application;

public class DashboardService(IAppDbContext db, AccessGuard guard)
{
    public async Task<DashboardDto> GetAsync(CancellationToken ct)
    {
        var cid = guard.CompanyId;
        var now = guard.Now;
        var monthStart = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var since = now.Date.AddDays(-29);
        var processes = db.SigningProcesses.Where(p => p.CompanyId == cid);

        var employees = await db.Employees.CountAsync(e => e.CompanyId == cid && !e.IsArchived, ct);
        var active = await processes.CountAsync(p => p.EmployeeCompletedAt == null && p.CancelledAt == null && p.ExpiresAt > now, ct);
        var awaitingEmployer = await processes.CountAsync(p => p.Status == ProcessStatus.AwaitingEmployer, ct);
        var rejected = await processes.CountAsync(p => p.Status == ProcessStatus.Rejected, ct);
        var completedMonth = await processes.CountAsync(p => p.CompletedAt >= monthStart, ct);
        var pages = await db.ProcessDocuments.Where(d => d.Process!.CompanyId == cid && d.EmployeeSignedAt != null).SumAsync(d => (int?)d.PageCount, ct) ?? 0;
        var expiring = await processes.CountAsync(p => p.EmployeeCompletedAt == null && p.CancelledAt == null && p.ExpiresAt > now && p.ExpiresAt < now.AddDays(2), ct);
        var recent = await processes.OrderByDescending(p => p.CreatedAt).Take(8).Include(p => p.Employee).Include(p => p.Documents).ToListAsync(ct);
        var series = await processes.Where(p => p.CreatedAt >= since || p.CompletedAt >= since).Select(p => new { p.CreatedAt, p.CompletedAt }).ToListAsync(ct);
        var days = Enumerable.Range(0, 30).Select(i => DateOnly.FromDateTime(since.AddDays(i)))
            .Select(d => new DailyCount(d, series.Count(x => x.CompletedAt is { } c && DateOnly.FromDateTime(c) == d), series.Count(x => DateOnly.FromDateTime(x.CreatedAt) == d)))
            .ToList();
        return new DashboardDto(employees, active, awaitingEmployer, rejected, completedMonth, pages, expiring, recent.Select(r => ProcessService.ToListItem(r, now)).ToList(), days);
    }
}

public class AuditService(IAppDbContext db, AccessGuard guard)
{
    public async Task<Paged<AuditDto>> ListAsync(string? action, int? page, int? size, CancellationToken ct)
    {
        guard.RequireRole(UserRole.Owner, UserRole.PlatformAdmin);
        var (p, s) = Paging.Clamp(page, size);
        var q = guard.IsPlatformAdmin ? db.AuditLogs.AsQueryable() : db.AuditLogs.Where(a => a.CompanyId == guard.CompanyId);
        if (Text.Clean(action, 64) is { } a) q = q.Where(x => x.Action.StartsWith(a));
        var total = await q.CountAsync(ct);
        var rows = await q.OrderByDescending(x => x.Id).Skip((p - 1) * s).Take(s)
            .Select(x => new AuditDto(x.Id, x.CreatedAt, x.UserName, x.Action, x.Entity, x.EntityId, x.Details, x.Ip)).ToListAsync(ct);
        return new Paged<AuditDto>(rows, total, p, s);
    }
}

public class MessageLogService(IAppDbContext db, AccessGuard guard)
{
    public async Task<Paged<MessageDto>> ListAsync(int? page, int? size, CancellationToken ct)
    {
        var (p, s) = Paging.Clamp(page, size);
        var q = guard.IsPlatformAdmin ? db.MessageLogs.IgnoreQueryFilters() : db.MessageLogs.Where(m => m.CompanyId == guard.CompanyId);
        var total = await q.CountAsync(ct);
        var rows = await q.OrderByDescending(m => m.CreatedAt).Skip((p - 1) * s).Take(s).ToListAsync(ct);
        return new Paged<MessageDto>(rows.Select(MessageMap.ToDto).ToList(), total, p, s);
    }
}

public class SettingsService(ISettingsStore store, IMobileSignatureGateway mobile, SigningOptions options, AccessGuard guard, IAppDbContext db)
{
    public Task<IReadOnlyList<SettingDto>> ListAsync(CancellationToken ct)
    {
        guard.RequireRole(UserRole.PlatformAdmin);
        return store.ListAsync(ct);
    }

    public async Task SaveAsync(SettingsSaveRequest req, CancellationToken ct)
    {
        guard.RequireRole(UserRole.PlatformAdmin);
        await store.SaveAsync(req.Values, guard.UserId, ct);
        guard.Audit("settings.updated", "Settings", null, string.Join(", ", req.Values.Keys));
        await db.SaveChangesAsync(ct);
    }

    public async Task<SetupStatus> StatusAsync(CancellationToken ct)
    {
        var s = await store.LoadAsync(ct);
        var provider = await mobile.ResolveAsync(ct);
        var smsOk = s.Sms.Provider is "Netgsm" or "IletiMerkezi";
        return new SetupStatus(smsOk, smsOk ? s.Sms.Provider : options.AllowSimulation ? "Simülasyon" : "Tanımsız",
            provider is { IsSimulation: false }, provider?.Name ?? "Tanımsız", !string.IsNullOrWhiteSpace(s.Smtp.Host), options.AllowSimulation, options.SmsEnabled);
    }
}

public class DemoRequestService(IAppDbContext db, IMessageService messages, AccessGuard guard, ICurrentUser me, TimeProvider time)
{
    public async Task CreateAsync(DemoRequestCreate req, CancellationToken ct)
    {
        // Bal küpü: insanlar görmez, botlar doldurur. Sessizce kabul edilmiş gibi davran.
        if (!string.IsNullOrEmpty(req.Website)) return;
        if (!req.Consent) throw new BadRequestException("Sizinle iletişime geçebilmemiz için onay kutusunu işaretleyin.");
        var now = time.GetUtcNow().UtcDateTime;
        if (await db.DemoRequests.CountAsync(d => d.Ip == me.Ip && d.CreatedAt > now.AddHours(-1), ct) >= 5)
            throw new TooManyException("Çok fazla talep gönderildi. Lütfen daha sonra tekrar deneyin.");
        var r = new DemoRequest
        {
            CreatedAt = now,
            FullName = Text.Required(req.FullName, 120, "Ad soyad"),
            CompanyName = Text.Required(req.CompanyName, 200, "Şirket adı"),
            Phone = Text.PhoneRequired(req.Phone),
            Email = Text.Email(req.Email),
            EmployeeCount = Text.Clean(req.EmployeeCount, 30),
            Message = Text.Clean(req.Message, 1000),
            Source = Text.Clean(req.Source, 200),
            Ip = me.Ip,
            ConsentAt = now,
        };
        db.DemoRequests.Add(r);
        db.AuditLogs.Add(new AuditLog { CreatedAt = now, Action = "lead.created", Entity = "DemoRequest", EntityId = r.Id.ToString(), Details = r.CompanyName, Ip = me.Ip });
        await db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<DemoRequestDto>> ListAsync(CancellationToken ct)
    {
        guard.RequireRole(UserRole.PlatformAdmin);
        return await db.DemoRequests.OrderByDescending(d => d.CreatedAt).Take(500)
            .Select(d => new DemoRequestDto(d.Id, d.CreatedAt, d.FullName, d.CompanyName, d.Phone, d.Email, d.EmployeeCount, d.Message, d.Source, d.Status, d.Notes))
            .ToListAsync(ct);
    }

    public async Task UpdateAsync(Guid id, DemoRequestUpdate req, CancellationToken ct)
    {
        guard.RequireRole(UserRole.PlatformAdmin);
        var r = await db.DemoRequests.FirstOrDefaultAsync(d => d.Id == id, ct) ?? throw new NotFoundException();
        r.Status = req.Status;
        r.Notes = Text.Clean(req.Notes, 1000);
        guard.Audit("lead.updated", "DemoRequest", id, $"{r.CompanyName}: {r.Status}");
        await db.SaveChangesAsync(ct);
    }
}

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<AccessGuard>();
        services.AddScoped<AuthService>();
        services.AddScoped<UserService>();
        services.AddScoped<CompanyService>();
        services.AddScoped<EmployeeService>();
        services.AddScoped<DocumentService>();
        services.AddScoped<OtpService>();
        services.AddScoped<SignatureEngine>();
        services.AddScoped<ProcessService>();
        services.AddScoped<SigningService>();
        services.AddScoped<DashboardService>();
        services.AddScoped<AuditService>();
        services.AddScoped<MessageLogService>();
        services.AddScoped<SettingsService>();
        services.AddScoped<DemoRequestService>();
        services.AddScoped<EmployeeImportService>();
        services.AddScoped<ReminderService>();
        services.AddScoped<ReportService>();
        return services;
    }
}
