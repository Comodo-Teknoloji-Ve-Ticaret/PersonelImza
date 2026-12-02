using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PersonelImza.Application;
using PersonelImza.Infrastructure.Persistence;

namespace PersonelImza.Tests;

/// <summary>Toplu gönderim, Excel yükleme, reddetme, otomatik hatırlatma ve raporlar.</summary>
public class FeatureTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private HttpClient Client() => factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true, BaseAddress = new Uri("https://localhost") });

    private async Task<HttpClient> OwnerAsync()
    {
        var c = Client();
        var body = await (await c.PostAsJsonAsync("/api/auth/login", new { userName = "ik@ornek.test", password = "Demo2026!guvenli" })).Content.ReadFromJsonAsync<JsonObject>();
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body!["auth"]!["accessToken"]!.GetValue<string>());
        return c;
    }

    private static async Task<JsonNode> Ok(HttpResponseMessage res)
    {
        var text = await res.Content.ReadAsStringAsync();
        Assert.True(res.IsSuccessStatusCode, $"{(int)res.StatusCode} {res.RequestMessage?.RequestUri}: {text}");
        return string.IsNullOrEmpty(text) ? new JsonObject() : JsonNode.Parse(text)!;
    }

    private static string S(JsonNode? n) => n!.GetValue<string>();

    private static async Task<string> DefaultPackageAsync(HttpClient c) =>
        S(JsonNode.Parse(await c.GetStringAsync("/api/packages"))!.AsArray().First(p => p!["isDefault"]!.GetValue<bool>())!["id"]);

    [Fact]
    public async Task Excel_import_previews_then_creates_and_bulk_send_reports_each_result()
    {
        var owner = await OwnerAsync();
        var template = await owner.GetByteArrayAsync("/api/employees/import/template");
        using var wb = new XLWorkbook(new MemoryStream(template));
        var ws = wb.Worksheet(1);
        object[][] rows =
        [
            ["Ece", "Yükle", "10000000146", "0532 111 22 01", "ece@x.com", "Kasiyer", "Mağaza", new DateTime(2027, 2, 1)],
            ["Ali", "Yükle", "", "05321112202", "", "Depo", "", ""],
            ["Hatalı", "Telefon", "", "123", "", "", "", ""],
            ["Çift", "Kayıt", "", "0532 111 22 02", "", "", "", ""],
            ["Yanlış", "Tc", "12345678901", "05321112203", "", "", "", ""],
        ];
        ws.Row(2).Clear();
        for (var r = 0; r < rows.Length; r++)
            for (var c = 0; c < rows[r].Length; c++) ws.Cell(r + 2, c + 1).Value = XLCellValue.FromObject(rows[r][c]);
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        MultipartFormDataContent Form() => new() { { new ByteArrayContent(ms.ToArray()), "file", "personel.xlsx" } };

        var preview = await Ok(await owner.PostAsync("/api/employees/import?dryRun=true", Form()));
        Assert.Equal(5, preview["total"]!.GetValue<int>());
        Assert.Equal(2, preview["valid"]!.GetValue<int>());
        Assert.Equal(0, preview["created"]!.GetValue<int>());
        var errs = preview["rows"]!.AsArray().Where(r => r!["error"] is not null).Select(r => S(r!["error"])).ToList();
        Assert.Contains(errs, e => e.Contains("telefon", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(errs, e => e.Contains("birden fazla"));
        Assert.Contains(errs, e => e.Contains("T.C."));

        var done = await Ok(await owner.PostAsync("/api/employees/import?dryRun=false", Form()));
        Assert.Equal(2, done["created"]!.GetValue<int>());

        var list = await Ok(await owner.GetAsync("/api/employees?search=Yükle"));
        var ids = list["items"]!.AsArray().Select(e => S(e!["id"])).ToList();
        Assert.Equal(2, ids.Count);

        var pkg = await DefaultPackageAsync(owner);
        var first = await Ok(await owner.PostAsJsonAsync("/api/processes/bulk", new { employeeIds = ids, packageId = pkg, sendSms = true, sendEmail = false }));
        Assert.All(first.AsArray(), r => Assert.True(r!["success"]!.GetValue<bool>()));
        // Aynı kişilere tekrar: devam eden süreç olduğu için ikisi de hata, ama istek başarılı ve sebep yazılı
        var again = await Ok(await owner.PostAsJsonAsync("/api/processes/bulk", new { employeeIds = ids, packageId = pkg, sendSms = true, sendEmail = false }));
        Assert.All(again.AsArray(), r => { Assert.False(r!["success"]!.GetValue<bool>()); Assert.Contains("devam eden", S(r["error"])); });
    }

    [Fact]
    public async Task Employee_can_reject_with_reason_then_change_mind()
    {
        var owner = await OwnerAsync();
        var emp = await Ok(await owner.PostAsJsonAsync("/api/employees", new { firstName = "Rıza", lastName = "Ret", phone = "05327770001" }));
        var created = await Ok(await owner.PostAsJsonAsync("/api/processes", new { employeeId = S(emp["id"]), packageId = await DefaultPackageAsync(owner), sendSms = true, sendEmail = false }));
        var token = S(created["link"]).Split('/').Last();
        var c = Client();
        var otp = await Ok(await c.PostAsync($"/api/sign/{token}/otp", null));
        var session = await Ok(await c.PostAsJsonAsync($"/api/sign/{token}/verify", new { code = S(otp["devCode"]) }));
        c.DefaultRequestHeaders.Add("X-Sign-Session", S(session["sessionToken"]));
        var docs = (await Ok(await c.GetAsync($"/api/sign/{token}/documents")))["documents"]!.AsArray();
        var kvkk = docs.First(d => S(d!["method"]) == "Approval")!;
        var docId = S(kvkk["id"]);

        Assert.Equal(HttpStatusCode.BadRequest, (await c.PostAsJsonAsync($"/api/sign/{token}/documents/{docId}/reject", new { reason = "" })).StatusCode);
        var rejected = await Ok(await c.PostAsJsonAsync($"/api/sign/{token}/documents/{docId}/reject", new { reason = "Fotoğraf kullanımına izin vermiyorum." }));
        Assert.Equal("Rejected", S(rejected["status"]));
        Assert.False(rejected["canComplete"]!.GetValue<bool>());

        var detail = await Ok(await owner.GetAsync($"/api/processes/{S(created["id"])}"));
        Assert.Equal("Rejected", S(detail["status"]));
        var d = detail["documents"]!.AsArray().First(x => S(x!["id"]) == docId)!;
        Assert.Equal("Fotoğraf kullanımına izin vermiyorum.", S(d["rejectReason"]));
        Assert.Contains(d["evidences"]!.AsArray(), e => e!["isRejection"]!.GetValue<bool>());
        var dash = await Ok(await owner.GetAsync("/api/dashboard"));
        Assert.True(dash["rejected"]!.GetValue<int>() >= 1);

        // Fikrini değiştirip onaylar: ret kaydı delil olarak kalır, süreç devam eder
        var approved = await Ok(await c.PostAsJsonAsync($"/api/sign/{token}/documents/{docId}/approve", new { readToEnd = true, readSeconds = 20 }));
        Assert.Equal("InProgress", S(approved["status"]));
        detail = await Ok(await owner.GetAsync($"/api/processes/{S(created["id"])}"));
        Assert.Equal(2, detail["documents"]!.AsArray().First(x => S(x!["id"]) == docId)!["evidences"]!.AsArray().Count);
    }

    [Fact]
    public async Task Auto_reminder_sends_new_link_after_48_hours_at_most_twice_and_reports_export()
    {
        var owner = await OwnerAsync();
        var emp = await Ok(await owner.PostAsJsonAsync("/api/employees", new { firstName = "Hatice", lastName = "Hatır", phone = "05327770002" }));
        var created = await Ok(await owner.PostAsJsonAsync("/api/processes", new { employeeId = S(emp["id"]), packageId = await DefaultPackageAsync(owner), sendSms = true, sendEmail = false }));
        var pid = Guid.Parse(S(created["id"]));
        var oldToken = S(created["link"]).Split('/').Last();

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var reminders = scope.ServiceProvider.GetRequiredService<ReminderService>();
            var p = await db.SigningProcesses.IgnoreQueryFilters().FirstAsync(x => x.Id == pid);
            await reminders.RunAsync(CancellationToken.None);
            await db.Entry(p).ReloadAsync();
            Assert.Equal(0, p.AutoReminderCount); // yeni gönderilmiş sürece hatırlatma gitmez
            p.CreatedAt = DateTime.UtcNow.AddHours(-49);
            await db.SaveChangesAsync();
            await reminders.RunAsync(CancellationToken.None);
            await db.Entry(p).ReloadAsync();
            Assert.Equal(1, p.AutoReminderCount);
            p.LastReminderAt = DateTime.UtcNow.AddHours(-49);
            await db.SaveChangesAsync();
            await reminders.RunAsync(CancellationToken.None);
            p.LastReminderAt = DateTime.UtcNow.AddHours(-49);
            await db.SaveChangesAsync();
            await reminders.RunAsync(CancellationToken.None);
            await db.Entry(p).ReloadAsync();
            Assert.Equal(2, p.AutoReminderCount); // en fazla 2
        }
        Assert.Equal(HttpStatusCode.NotFound, (await Client().GetAsync($"/api/sign/{oldToken}")).StatusCode); // eski link yenilendi
        var detail = await Ok(await owner.GetAsync($"/api/processes/{pid}"));
        Assert.Contains(detail["messages"]!.AsArray(), m => S(m!["body"]).Contains("Hatırlatma"));

        var report = await Ok(await owner.GetAsync("/api/reports"));
        Assert.True(report["sent"]!.GetValue<int>() >= 1);
        Assert.Contains(report["pendingList"]!.AsArray(), r => S(r!["employeeName"]) == "Hatice Hatır" && r["reminders"]!.GetValue<int>() >= 2);
        var xlsx = await owner.GetAsync("/api/reports/export");
        Assert.Equal("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", xlsx.Content.Headers.ContentType?.MediaType);
        using var wb = new XLWorkbook(new MemoryStream(await xlsx.Content.ReadAsByteArrayAsync()));
        Assert.Equal(["Özet", "Bekleyenler", "Belgeler"], wb.Worksheets.Select(w => w.Name).ToArray());
    }
}
