using Microsoft.EntityFrameworkCore;
using PersonelImza.Domain;

namespace PersonelImza.Application;

/// <summary>Excel'den toplu personel yükleme: önce önizleme (dryRun), sonra kayıt.</summary>
public class EmployeeImportService(IAppDbContext db, IExcelService excel, EmployeeService employees, AccessGuard guard)
{
    public const int MaxRows = 2000;

    public byte[] Template() => excel.EmployeeTemplate();

    public async Task<ImportResult> ImportAsync(UploadedFile file, bool dryRun, CancellationToken ct)
    {
        guard.RequireRole(UserRole.Owner, UserRole.HrManager);
        if (file.Data.Length > 5 * 1024 * 1024) throw new BadRequestException("Excel dosyası en fazla 5 MB olabilir.");
        IReadOnlyList<ImportRow> rows;
        try { rows = excel.ReadEmployees(file.Data); }
        catch (BadRequestException) { throw; }
        catch (Exception) { throw new BadRequestException("Dosya okunamadı. Şablondaki gibi .xlsx dosyası yükleyin."); }
        if (rows.Count == 0) throw new BadRequestException("Dosyada personel satırı yok.");
        if (rows.Count > MaxRows) throw new BadRequestException($"Tek seferde en fazla {MaxRows} personel yüklenebilir.");

        var existingPhones = (await db.Employees.Where(e => e.CompanyId == guard.CompanyId && !e.IsArchived).Select(e => e.Phone).ToListAsync(ct)).ToHashSet();
        var seenPhones = new HashSet<string>();
        var seenTc = new HashSet<string>();
        var results = new List<ImportRowResult>();
        var valid = new List<EmployeeRequest>();
        foreach (var r in rows)
        {
            var name = $"{r.FirstName} {r.LastName}".Trim();
            string? error = null;
            var phone = Phone.Normalize(r.Phone);
            if (string.IsNullOrWhiteSpace(r.FirstName) || string.IsNullOrWhiteSpace(r.LastName)) error = "Ad ve soyad zorunlu.";
            else if (phone is null) error = "Cep telefonu geçersiz.";
            else if (!string.IsNullOrWhiteSpace(r.NationalId) && !NationalId.IsValid(r.NationalId.Trim())) error = "T.C. kimlik no geçersiz.";
            else if (!seenPhones.Add(phone)) error = "Bu telefon dosyada birden fazla kez geçiyor.";
            else if (existingPhones.Contains(phone)) error = "Bu telefonla kayıtlı personel zaten var.";
            else if (!string.IsNullOrWhiteSpace(r.NationalId) && !seenTc.Add(r.NationalId.Trim())) error = "Bu T.C. kimlik no dosyada birden fazla kez geçiyor.";
            if (error is null)
            {
                try { if (!string.IsNullOrWhiteSpace(r.Email)) Text.Email(r.Email); }
                catch (BadRequestException) { error = "E-posta geçersiz."; }
            }
            results.Add(new ImportRowResult(r.Row, name.Length > 0 ? name : "—", phone is null ? r.Phone : Phone.Display(phone), error));
            if (error is null) valid.Add(new EmployeeRequest(r.FirstName, r.LastName, r.NationalId?.Trim(), r.Phone, r.Email, r.Position, r.Department, r.StartDate));
        }
        if (dryRun) return new ImportResult(rows.Count, valid.Count, 0, true, results);

        var created = 0;
        for (var i = 0; i < valid.Count; i++)
        {
            try { await employees.CreateAsync(valid[i], ct); created++; }
            catch (AppException ex)
            {
                // Örn. aynı T.C. kimlik no ile kayıtlı personel: satır atlanır, sebebi raporlanır.
                var idx = results.FindIndex(x => x.Error is null && x.Name == $"{valid[i].FirstName} {valid[i].LastName}".Trim());
                if (idx >= 0) results[idx] = results[idx] with { Error = ex.Message };
            }
        }
        guard.Audit("employee.imported", "Employee", null, $"{created}/{rows.Count} satır yüklendi ({file.FileName})");
        await db.SaveChangesAsync(ct);
        return new ImportResult(rows.Count, valid.Count, created, false, results);
    }
}

/// <summary>
/// Otomatik hatırlatma: linki gönderildikten 48 saat sonra hâlâ bitirmemiş personele yeni linkle SMS gider (en fazla 2 kez, 48 saat arayla).
/// Güvenlik gereği link anahtarı saklanmadığı için hatırlatmada yeni link üretilir; son 2 saatte işlem yapan personele dokunulmaz.
/// </summary>
public class ReminderService(IAppDbContext db, ITokenService tokens, IMessageService messages, SigningOptions options, TimeProvider time)
{
    public const int MaxAutoReminders = 2;
    public static readonly TimeSpan Interval = TimeSpan.FromHours(48);

    public async Task<int> RunAsync(CancellationToken ct)
    {
        var now = time.GetUtcNow().UtcDateTime;
        var due = await db.SigningProcesses.IgnoreQueryFilters().Include(p => p.Company).Include(p => p.Employee)
            .Where(p => p.EmployeeCompletedAt == null && p.CancelledAt == null && p.LockedAt == null && p.Status != ProcessStatus.Rejected
                        && p.ExpiresAt > now.AddHours(12) && p.AutoReminderCount < MaxAutoReminders && p.Company!.AutoReminders && p.Company.IsActive
                        && (p.LastReminderAt ?? p.CreatedAt) < now - Interval
                        && (p.SessionExpiresAt == null || p.SessionExpiresAt < now.AddHours(-2)))
            .OrderBy(p => p.CreatedAt).Take(200).ToListAsync(ct);
        var sent = 0;
        foreach (var p in due)
        {
            var token = tokens.NewToken(24);
            p.TokenHash = tokens.Hash(token);
            p.SessionTokenHash = null;
            p.AutoReminderCount++;
            p.ReminderCount++;
            p.LastReminderAt = now;
            var link = $"{options.PublicBaseUrl.TrimEnd('/')}/imza/{token}";
            var left = (int)Math.Ceiling((p.ExpiresAt - now).TotalDays);
            db.AuditLogs.Add(new AuditLog { CompanyId = p.CompanyId, CreatedAt = now, Action = "process.reminder.auto", Entity = "SigningProcess", EntityId = p.Id.ToString(), Details = $"{p.AutoReminderCount}. hatırlatma" });
            await db.SaveChangesAsync(ct);
            try
            {
                var text = $"{p.Company!.ShortName}: Hatırlatma - işe giriş evraklarınız onayınızı bekliyor: {link} Link {left} gün daha geçerlidir.";
                if (options.SmsEnabled) await messages.SendSmsAsync(new OutgoingSms(p.CompanyId, p.Id, p.PhoneSnapshot, text), ct);
                else if (p.EmailSnapshot is { } to) await messages.SendEmailAsync(new OutgoingEmail(p.CompanyId, p.Id, to, $"{p.Company.Name} – hatırlatma: evraklarınız onayınızı bekliyor", text), ct);
                sent++;
            }
            catch (AppException) { /* mesaj kaydında hata görünür; sonraki çalıştırmada yeniden denenmez */ }
        }
        return sent;
    }
}

public class ReportService(IAppDbContext db, AccessGuard guard)
{
    public async Task<ReportDto> GetAsync(DateOnly? from, DateOnly? to, CancellationToken ct)
    {
        var now = guard.Now;
        var start = (from ?? DateOnly.FromDateTime(now.AddDays(-30))).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var end = (to ?? DateOnly.FromDateTime(now)).ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc);
        if (end < start) throw new BadRequestException("Bitiş tarihi başlangıçtan önce olamaz.");

        var procs = await db.SigningProcesses.Where(p => p.CompanyId == guard.CompanyId && p.CreatedAt >= start && p.CreatedAt <= end)
            .Include(p => p.Employee).Include(p => p.Documents).ToListAsync(ct);
        var docIds = procs.SelectMany(p => p.Documents).Select(d => d.Id).ToList();
        var reads = await db.SignatureEvidences.Where(e => docIds.Contains(e.ProcessDocumentId) && e.SignerRole == SignerRole.Employee && !e.IsRejection && e.ReadSeconds != null)
            .Select(e => new { e.ProcessDocumentId, e.ReadSeconds }).ToListAsync(ct);
        var readByDoc = reads.ToDictionary(r => r.ProcessDocumentId, r => r.ReadSeconds!.Value);

        var completed = procs.Where(p => p.CompletedAt != null).ToList();
        var pending = procs.Where(p => p.CompletedAt == null && p.CancelledAt == null)
            .OrderByDescending(p => p.Status == ProcessStatus.Rejected).ThenBy(p => p.CreatedAt)
            .Select(p =>
            {
                var rej = p.Documents.FirstOrDefault(d => d.Status == DocumentStatus.Rejected);
                return new PendingRow(p.Id, p.Employee!.FullName, p.Employee.Position, Phone.Display(p.PhoneSnapshot), p.Status,
                    p.Documents.Count(d => d.EmployeeSignedAt != null), p.Documents.Count, (int)(now - p.CreatedAt).TotalDays, p.CreatedAt, p.ExpiresAt,
                    p.OpenedAt != null, p.ReminderCount, rej is null ? null : $"{rej.Code}: {rej.RejectReason}");
            }).ToList();
        var docStats = procs.SelectMany(p => p.Documents).GroupBy(d => new { d.Code, d.Title })
            .Select(g => new DocStat(g.Key.Code, g.Key.Title, g.Count(), g.Count(d => d.EmployeeSignedAt != null), g.Count(d => d.Status == DocumentStatus.Rejected),
                g.Where(d => readByDoc.ContainsKey(d.Id)).Select(d => (double)readByDoc[d.Id]).DefaultIfEmpty().Average() is var avg && avg > 0 ? Math.Round(avg) : null))
            .OrderBy(x => x.Code).ToList();
        return new ReportDto(start, end, procs.Count, completed.Count, procs.Count(p => p.Status == ProcessStatus.Rejected),
            pending.Count(p => p.Status is not ProcessStatus.AwaitingEmployer), procs.Count(p => p.Status == ProcessStatus.AwaitingEmployer),
            completed.Count == 0 ? null : Math.Round(completed.Average(p => (p.CompletedAt!.Value - p.CreatedAt).TotalHours), 1),
            pending, docStats);
    }
}
