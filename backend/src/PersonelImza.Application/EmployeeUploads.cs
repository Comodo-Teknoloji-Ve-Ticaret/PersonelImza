using Microsoft.EntityFrameworkCore;
using PersonelImza.Domain;

namespace PersonelImza.Application;

/// <summary>Personelin form adımında yüklediği zorunlu belgeler (sabıka kaydı, kimlik vb.).</summary>
public static class EmployeeUploads
{
    /// <summary>Doldurulacak alanı olan evrak setlerinde belgeler zorunludur.</summary>
    public static bool Required(SigningProcess p) => p.Documents.Any(d => d.SourceContent is not null);

    public static async Task<List<UploadDto>> ListAsync(IAppDbContext db, Guid processId, CancellationToken ct)
    {
        var files = await db.ProcessFiles.Where(f => f.ProcessId == processId && f.Kind == FileKind.EmployeeUpload)
            .Select(f => new { f.Id, f.FileName, f.ContentType, Size = f.Data.Length, f.CreatedAt }).ToListAsync(ct);
        return RequiredUploads.All.Select(i =>
        {
            var f = files.Where(x => RequiredUploads.KeyOf(x.FileName) == i.Key).OrderByDescending(x => x.CreatedAt).FirstOrDefault();
            return new UploadDto(i.Key, i.Label, f?.Id, f?.FileName, f?.ContentType, f?.Size ?? 0, f?.CreatedAt);
        }).ToList();
    }

    public static async Task<List<string>> MissingAsync(IAppDbContext db, SigningProcess p, CancellationToken ct) =>
        !Required(p) ? [] : (await ListAsync(db, p.Id, ct)).Where(u => u.FileId is null).Select(u => u.Label).ToList();
}
