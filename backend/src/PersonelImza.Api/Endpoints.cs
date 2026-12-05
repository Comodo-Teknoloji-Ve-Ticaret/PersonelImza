using PersonelImza.Application;
using PersonelImza.Domain;

namespace PersonelImza.Api;

public static class Endpoints
{
    private const string SessionHeader = "X-Sign-Session";

    public static void MapApi(this WebApplication app)
    {
        var api = app.MapGroup("/api");
        api.MapGet("/health", () => Results.Ok(new { status = "ok" })).AllowAnonymous();

        // ---------- Kimlik ----------
        var auth = api.MapGroup("/auth").RequireRateLimiting("auth");
        auth.MapPost("/login", async (LoginRequest req, AuthService s, HttpContext http, CancellationToken ct) =>
        {
            var res = await s.LoginAsync(req, ct);
            if (res.Auth is { } a) RefreshCookie.Set(http, a.RefreshToken, a.RefreshTokenExpiresAt);
            return Results.Ok(res with { Auth = res.Auth is null ? null : res.Auth with { RefreshToken = "" } });
        }).AllowAnonymous();
        auth.MapPost("/login/2fa", async (TwoFactorLoginRequest req, AuthService s, HttpContext http, CancellationToken ct) =>
        {
            var a = await s.LoginTwoFactorAsync(req, ct);
            RefreshCookie.Set(http, a.RefreshToken, a.RefreshTokenExpiresAt);
            return Results.Ok(a with { RefreshToken = "" });
        }).AllowAnonymous();
        auth.MapPost("/refresh", async (AuthService s, HttpContext http, CancellationToken ct) =>
        {
            RefreshCookie.RequireCsrfHeader(http);
            try
            {
                var a = await s.RefreshAsync(http.Request.Cookies[RefreshCookie.Name], ct);
                RefreshCookie.Set(http, a.RefreshToken, a.RefreshTokenExpiresAt);
                return Results.Ok(a with { RefreshToken = "" });
            }
            catch (UnauthorizedException)
            {
                RefreshCookie.Clear(http);
                throw;
            }
        }).AllowAnonymous();
        auth.MapPost("/logout", async (AuthService s, HttpContext http, CancellationToken ct) =>
        {
            RefreshCookie.RequireCsrfHeader(http);
            await s.LogoutAsync(http.Request.Cookies[RefreshCookie.Name], ct);
            RefreshCookie.Clear(http);
            return Results.NoContent();
        }).AllowAnonymous();
        var me = api.MapGroup("/me");
        me.MapGet("", (AuthService s, CancellationToken ct) => s.MeAsync(ct));
        me.MapPost("/password", async (ChangePasswordRequest req, AuthService s, CancellationToken ct) => { await s.ChangePasswordAsync(req, ct); return Results.NoContent(); });
        me.MapPost("/2fa/setup", (AuthService s, CancellationToken ct) => s.BeginTwoFactorAsync(ct));
        me.MapPost("/2fa/enable", async (TwoFactorCodeRequest req, AuthService s, CancellationToken ct) => { await s.EnableTwoFactorAsync(req, ct); return Results.NoContent(); });
        me.MapPost("/2fa/disable", async (TwoFactorCodeRequest req, AuthService s, CancellationToken ct) => { await s.DisableTwoFactorAsync(req, ct); return Results.NoContent(); });

        // ---------- Platform (Comodo) ----------
        var platform = api.MapGroup("/platform").RequireAuthorization(Policies.Platform);
        platform.MapGet("/companies", (CompanyService s, CancellationToken ct) => s.ListAsync(ct));
        platform.MapPost("/companies", (CreateCompanyRequest req, CompanyService s, CancellationToken ct) => s.CreateAsync(req, ct));
        platform.MapPut("/companies/{id:guid}", (Guid id, CompanyRequest req, CompanyService s, CancellationToken ct) => s.UpdateAsync(id, req, ct));
        platform.MapGet("/companies/{id:guid}/users", (Guid id, UserService s, CancellationToken ct) => s.ListAsync(id, ct));
        platform.MapPost("/companies/{id:guid}/users", (Guid id, CreateUserRequest req, UserService s, CancellationToken ct) => s.CreateAsync(id, req, ct));
        platform.MapGet("/admins", (UserService s, CancellationToken ct) => s.ListAsync(null, ct));
        platform.MapPost("/admins", (CreateUserRequest req, UserService s, CancellationToken ct) => s.CreateAsync(null, req, ct));
        platform.MapGet("/settings", (SettingsService s, CancellationToken ct) => s.ListAsync(ct));
        platform.MapPut("/settings", async (SettingsSaveRequest req, SettingsService s, CancellationToken ct) => { await s.SaveAsync(req, ct); return Results.NoContent(); });
        platform.MapGet("/leads", (DemoRequestService s, CancellationToken ct) => s.ListAsync(ct));
        platform.MapPut("/leads/{id:guid}", async (Guid id, DemoRequestUpdate req, DemoRequestService s, CancellationToken ct) => { await s.UpdateAsync(id, req, ct); return Results.NoContent(); });
        platform.MapGet("/messages", (MessageLogService s, int? page, int? pageSize, CancellationToken ct) => s.ListAsync(page, pageSize, ct));

        // ---------- Kullanıcılar (şirket sahibi veya platform) ----------
        var users = api.MapGroup("/users").RequireAuthorization(Policies.Owners);
        users.MapGet("", (UserService s, CancellationToken ct) => s.ListAsync(null, ct));
        users.MapPost("", (CreateUserRequest req, UserService s, CancellationToken ct) => s.CreateAsync(null, req, ct));
        users.MapPut("/{id:guid}", (Guid id, UpdateUserRequest req, UserService s, CancellationToken ct) => s.UpdateAsync(id, req, ct));
        users.MapPost("/{id:guid}/password", async (Guid id, ResetPasswordRequest req, UserService s, CancellationToken ct) => { await s.ResetPasswordAsync(id, req, ct); return Results.NoContent(); });
        users.MapPost("/{id:guid}/unlock", async (Guid id, UserService s, CancellationToken ct) => { await s.UnlockAsync(id, ct); return Results.NoContent(); });
        api.MapGet("/audit", (AuditService s, string? action, int? page, int? pageSize, CancellationToken ct) => s.ListAsync(action, page, pageSize, ct)).RequireAuthorization(Policies.Owners);

        // ---------- Şirket verisi ----------
        var read = api.MapGroup("").RequireAuthorization(Policies.CompanyRead);
        var write = api.MapGroup("").RequireAuthorization(Policies.CompanyWrite);

        read.MapGet("/company", (CompanyService s, CancellationToken ct) => s.ProfileAsync(ct));
        api.MapPut("/company", (CompanyProfileRequest req, CompanyService s, CancellationToken ct) => s.UpdateProfileAsync(req, ct)).RequireAuthorization(Policies.CompanyAdmin);
        read.MapGet("/dashboard", (DashboardService s, CancellationToken ct) => s.GetAsync(ct));
        read.MapGet("/setup-status", (SettingsService s, CancellationToken ct) => s.StatusAsync(ct));
        read.MapGet("/messages", (MessageLogService s, int? page, int? pageSize, CancellationToken ct) => s.ListAsync(page, pageSize, ct));

        read.MapGet("/employees", (EmployeeService s, string? search, bool? archived, int? page, int? pageSize, CancellationToken ct) =>
            s.ListAsync(search, archived ?? false, page, pageSize, ct));
        read.MapGet("/employees/{id:guid}", (Guid id, EmployeeService s, CancellationToken ct) => s.GetAsync(id, ct));
        read.MapGet("/employees/{id:guid}/uploads", (Guid id, EmployeeService s, CancellationToken ct) => s.UploadsAsync(id, ct));
        write.MapGet("/employees/import/template", (EmployeeImportService s) =>
            Results.File(s.Template(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "personel-yukleme-sablonu.xlsx"));
        write.MapPost("/employees/import", async (HttpRequest http, bool? dryRun, EmployeeImportService s, CancellationToken ct) =>
            Results.Ok(await s.ImportAsync(await SingleFileAsync(await ReadFormAsync(http, ct), ct), dryRun ?? true, ct)))
            .WithMetadata(new Microsoft.AspNetCore.Mvc.RequestSizeLimitAttribute(MaxUpload));
        read.MapGet("/reports", (DateOnly? from, DateOnly? to, ReportService s, CancellationToken ct) => s.GetAsync(from, to, ct));
        read.MapGet("/reports/export", async (DateOnly? from, DateOnly? to, ReportService s, IExcelService excel, CancellationToken ct) =>
            Results.File(excel.ProcessReport(await s.GetAsync(from, to, ct)), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                $"personel-imza-rapor-{DateTime.UtcNow:yyyyMMdd}.xlsx"));
        write.MapPost("/employees", (EmployeeRequest req, EmployeeService s, CancellationToken ct) => s.CreateAsync(req, ct));
        write.MapPut("/employees/{id:guid}", (Guid id, EmployeeRequest req, EmployeeService s, CancellationToken ct) => s.UpdateAsync(id, req, ct));
        write.MapPost("/employees/{id:guid}/archive", async (Guid id, EmployeeService s, CancellationToken ct) => { await s.SetArchivedAsync(id, true, ct); return Results.NoContent(); });
        write.MapPost("/employees/{id:guid}/restore", async (Guid id, EmployeeService s, CancellationToken ct) => { await s.SetArchivedAsync(id, false, ct); return Results.NoContent(); });

        read.MapGet("/templates", (DocumentService s, bool? all, CancellationToken ct) => s.ListTemplatesAsync(all ?? false, ct));
        read.MapGet("/templates/fields", (DocumentService s) => s.Fields());
        read.MapGet("/templates/{id:guid}", (Guid id, DocumentService s, CancellationToken ct) => s.GetTemplateAsync(id, ct));
        write.MapPost("/templates", (TemplateRequest req, DocumentService s, CancellationToken ct) => s.CreateTemplateAsync(req, ct));
        write.MapPut("/templates/{id:guid}", (Guid id, TemplateRequest req, DocumentService s, CancellationToken ct) => s.UpdateTemplateAsync(id, req, ct));
        write.MapPost("/templates/pdf", async (HttpRequest http, DocumentService s, CancellationToken ct) =>
        {
            var form = await ReadFormAsync(http, ct);
            var file = await SingleFileAsync(form, ct);
            var f = form.Form;
            var req = new TemplateRequest(f["code"], f["title"], f["category"], Enum.TryParse<SignatureMethod>(f["method"], out var m) ? m : SignatureMethod.Approval,
                f["requiresEmployerSignature"] == "true", f["legalNote"], f["isActive"] != "false", null);
            return Results.Ok(await s.CreatePdfTemplateAsync(req, file, ct));
        }).WithMetadata(new Microsoft.AspNetCore.Mvc.RequestSizeLimitAttribute(MaxUpload));
        write.MapPost("/templates/{id:guid}/pdf", async (Guid id, HttpRequest http, DocumentService s, CancellationToken ct) =>
            Results.Ok(await s.UploadPdfVersionAsync(id, await SingleFileAsync(await ReadFormAsync(http, ct), ct), ct)))
            .WithMetadata(new Microsoft.AspNetCore.Mvc.RequestSizeLimitAttribute(MaxUpload));
        read.MapGet("/templates/{id:guid}/file", async (Guid id, bool? preview, DocumentService s, CancellationToken ct) =>
        {
            var (data, name) = await s.PdfFileAsync(id, preview ?? false, ct);
            return Results.File(data, "application/pdf", name);
        });
        write.MapPost("/templates/preview", async (PreviewRequest req, DocumentService s, CancellationToken ct) => Results.Ok(new { content = await s.PreviewAsync(req, ct) }));
        api.MapPost("/templates/library", async (DocumentService s, CancellationToken ct) => { await s.InstallLibraryAsync(ct); return Results.NoContent(); }).RequireAuthorization(Policies.CompanyAdmin);

        read.MapGet("/packages", (DocumentService s, CancellationToken ct) => s.ListPackagesAsync(ct));
        write.MapPost("/packages", (PackageRequest req, DocumentService s, CancellationToken ct) => s.SavePackageAsync(null, req, ct));
        write.MapPut("/packages/{id:guid}", (Guid id, PackageRequest req, DocumentService s, CancellationToken ct) => s.SavePackageAsync(id, req, ct));
        write.MapDelete("/packages/{id:guid}", async (Guid id, DocumentService s, CancellationToken ct) => { await s.DeletePackageAsync(id, ct); return Results.NoContent(); });

        read.MapGet("/processes", (ProcessService s, ProcessStatus? status, string? search, int? page, int? pageSize, CancellationToken ct) =>
            s.ListAsync(status, search, page, pageSize, ct));
        read.MapGet("/processes/{id:guid}", (Guid id, ProcessService s, CancellationToken ct) => s.GetAsync(id, ct));
        read.MapGet("/processes/{id:guid}/pdf", async (Guid id, ProcessService s, CancellationToken ct) =>
        {
            var f = await s.PdfAsync(id, ct);
            return Results.File(f.Data, f.ContentType, f.FileName);
        });
        write.MapPost("/processes/bulk", (BulkProcessRequest req, ProcessService s, CancellationToken ct) => s.BulkCreateAsync(req, ct));
        write.MapPost("/processes", (CreateProcessRequest req, ProcessService s, CancellationToken ct) => s.CreateAsync(req, ct));
        write.MapPost("/processes/{id:guid}/renew", (Guid id, bool? sms, ProcessService s, CancellationToken ct) => s.RenewLinkAsync(id, sms ?? true, ct));
        write.MapPost("/processes/{id:guid}/cancel", async (Guid id, CancelRequest req, ProcessService s, CancellationToken ct) => { await s.CancelAsync(id, req, ct); return Results.NoContent(); });
        write.MapPost("/processes/{id:guid}/documents/{docId:guid}/wet", async (Guid id, Guid docId, HttpRequest http, ProcessService s, CancellationToken ct) =>
        {
            var form = await ReadFormAsync(http, ct);
            var photos = new List<UploadedFile>();
            foreach (var f in form.Form.Files) photos.Add(await ToUploadAsync(f, ct));
            return Results.Ok(await s.MarkWetSignatureAsync(id, docId, form.Form["note"], photos, ct));
        }).WithMetadata(new Microsoft.AspNetCore.Mvc.RequestSizeLimitAttribute(MaxUpload * 4));
        read.MapGet("/processes/{id:guid}/files/{fileId:guid}", async (Guid id, Guid fileId, ProcessService s, CancellationToken ct) =>
        {
            var f = await s.FileAsync(id, fileId, ct);
            return Results.File(f.Data, f.ContentType, f.FileName);
        });
        var cs = write.MapGroup("/processes/{id:guid}/documents/{docId:guid}/countersign");
        cs.MapPost("/approve", (Guid id, Guid docId, CountersignApproval req, ProcessService s, CancellationToken ct) => s.CountersignApproveAsync(id, docId, req, ct));
        cs.MapPost("/mobile", (Guid id, Guid docId, ProcessService s, CancellationToken ct) => s.CountersignMobileStartAsync(id, docId, ct));
        cs.MapGet("/mobile/{requestId:guid}", (Guid id, Guid docId, Guid requestId, ProcessService s, CancellationToken ct) => s.CountersignMobileStatusAsync(id, docId, requestId, ct));
        cs.MapGet("/esign", (Guid id, Guid docId, ProcessService s, CancellationToken ct) => s.CountersignESignDataAsync(id, docId, ct));
        cs.MapPost("/esign", (Guid id, Guid docId, ESignSubmit req, ProcessService s, CancellationToken ct) => s.CountersignESignAsync(id, docId, req, false, ct));
        cs.MapPost("/esign/simulate", (Guid id, Guid docId, ProcessService s, CancellationToken ct) => s.CountersignESignAsync(id, docId, new ESignSubmit(null), true, ct));

        // ---------- Personel imza ekranı (linkle, oturumsuz) ----------
        var sign = api.MapGroup("/sign/{token}").AllowAnonymous().RequireRateLimiting("sign");
        sign.MapGet("", (string token, SigningService s, CancellationToken ct) => s.IntroAsync(token, ct));
        sign.MapPost("/otp", (string token, SigningService s, CancellationToken ct) => s.SendAccessCodeAsync(token, ct)).RequireRateLimiting("otp");
        sign.MapPost("/verify", (string token, VerifyRequest req, SigningService s, CancellationToken ct) => s.VerifyAccessAsync(token, req, ct));
        sign.MapGet("/documents", (string token, HttpContext h, SigningService s, CancellationToken ct) => s.OverviewAsync(token, Session(h), ct));
        sign.MapPost("/documents/{docId:guid}/otp", (string token, Guid docId, HttpContext h, SigningService s, CancellationToken ct) =>
            s.SendDocumentCodeAsync(token, Session(h), docId, ct)).RequireRateLimiting("otp");
        sign.MapPost("/form", (string token, FormRequest req, HttpContext h, SigningService s, CancellationToken ct) =>
            s.SaveFormAsync(token, Session(h), req, ct));
        sign.MapPost("/uploads/{key}", async (string token, string key, HttpRequest http, HttpContext h, SigningService s, CancellationToken ct) =>
            Results.Ok(await s.UploadAsync(token, Session(h), key, await SingleFileAsync(await ReadFormAsync(http, ct), ct), ct)))
            .WithMetadata(new Microsoft.AspNetCore.Mvc.RequestSizeLimitAttribute(MaxUpload));
        sign.MapPost("/documents/{docId:guid}/approve", (string token, Guid docId, ApproveRequest req, HttpContext h, SigningService s, CancellationToken ct) =>
            s.ApproveAsync(token, Session(h), docId, req, ct));
        sign.MapPost("/documents/{docId:guid}/reject", (string token, Guid docId, RejectRequest req, HttpContext h, SigningService s, CancellationToken ct) =>
            s.RejectAsync(token, Session(h), docId, req, ct));
        sign.MapPost("/documents/{docId:guid}/mobile", (string token, Guid docId, HttpContext h, SigningService s, CancellationToken ct) =>
            s.StartMobileAsync(token, Session(h), docId, ct));
        sign.MapGet("/documents/{docId:guid}/mobile/{requestId:guid}", (string token, Guid docId, Guid requestId, HttpContext h, SigningService s, CancellationToken ct) =>
            s.MobileStatusAsync(token, Session(h), docId, requestId, ct));
        sign.MapGet("/documents/{docId:guid}/file", async (string token, Guid docId, HttpContext h, SigningService s, CancellationToken ct) =>
        {
            var (data, name) = await s.DocumentFileAsync(token, Session(h), docId, ct);
            return Results.File(data, "application/pdf", name);
        });
        sign.MapGet("/documents/{docId:guid}/esign", (string token, Guid docId, HttpContext h, SigningService s, CancellationToken ct) =>
            s.ESignDataAsync(token, Session(h), docId, ct));
        sign.MapPost("/documents/{docId:guid}/esign", (string token, Guid docId, ESignSubmit req, HttpContext h, SigningService s, CancellationToken ct) =>
            s.SubmitESignAsync(token, Session(h), docId, req, false, ct));
        sign.MapPost("/documents/{docId:guid}/esign/simulate", (string token, Guid docId, HttpContext h, SigningService s, CancellationToken ct) =>
            s.SubmitESignAsync(token, Session(h), docId, new ESignSubmit(null), true, ct));
        sign.MapPost("/complete/otp", (string token, HttpContext h, SigningService s, CancellationToken ct) => s.SendCompleteCodeAsync(token, Session(h), ct)).RequireRateLimiting("otp");
        sign.MapPost("/complete", (string token, CompleteRequest req, HttpContext h, SigningService s, CancellationToken ct) => s.CompleteAsync(token, Session(h), req, ct));
        sign.MapGet("/pdf", async (string token, HttpContext h, SigningService s, CancellationToken ct) =>
        {
            // PDF bağlantıyla indirilir; oturum anahtarı başlık yerine sorgu dizesinden de kabul edilir.
            var f = await s.PdfAsync(token, Session(h) ?? h.Request.Query["session"], ct);
            return Results.File(f.Data, f.ContentType, f.FileName);
        });

        // ---------- Tanıtım sitesi ----------
        api.MapPost("/public/demo-request", async (DemoRequestCreate req, DemoRequestService s, CancellationToken ct) =>
        {
            await s.CreateAsync(req, ct);
            return Results.Accepted();
        }).AllowAnonymous().RequireRateLimiting("lead");
    }

    private const long MaxUpload = 25L * 1024 * 1024;

    private record FormData(IFormCollection Form);

    /// <summary>
    /// Çok parçalı form elle okunur (oturum çerezle değil Bearer başlıkla taşındığından CSRF riski yoktur;
    /// form bağlama otomatik antiforgery istediği için kullanılmaz).
    /// </summary>
    private static async Task<FormData> ReadFormAsync(HttpRequest http, CancellationToken ct)
    {
        if (!http.HasFormContentType) throw new BadRequestException("Dosya yükleme formu bekleniyor.");
        return new FormData(await http.ReadFormAsync(ct));
    }

    private static async Task<UploadedFile> SingleFileAsync(FormData form, CancellationToken ct)
    {
        var f = form.Form.Files.GetFile("file") ?? form.Form.Files.FirstOrDefault() ?? throw new BadRequestException("Dosya seçilmedi.");
        return await ToUploadAsync(f, ct);
    }

    private static async Task<UploadedFile> ToUploadAsync(IFormFile f, CancellationToken ct)
    {
        using var ms = new MemoryStream();
        await f.CopyToAsync(ms, ct);
        return new UploadedFile(f.FileName, f.ContentType, ms.ToArray());
    }

    private static string? Session(HttpContext h)
    {
        var v = h.Request.Headers[SessionHeader].ToString();
        return string.IsNullOrEmpty(v) ? null : v;
    }
}
