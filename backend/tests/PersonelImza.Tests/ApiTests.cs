using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using PersonelImza.Application;

namespace PersonelImza.Tests;

/// <summary>Her test sınıfı kendi geçici SQLite veritabanıyla gerçek API'yi ayağa kaldırır (demo verisiyle).</summary>
public class ApiFactory : WebApplicationFactory<Program>
{
    private readonly string _db = Path.Combine(Path.GetTempPath(), $"personelimza-test-{Guid.NewGuid():N}.db");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:Db", $"Data Source={_db}");
        builder.UseSetting("RateLimit:AuthPerMinute", "1000");
        builder.UseSetting("RateLimit:OtpPerMinute", "1000");
        builder.UseSetting("RateLimit:SignPerMinute", "5000");
        builder.UseSetting("RateLimit:LeadPerMinute", "1000");
        builder.UseSetting("Reminders:Enabled", "false");
        builder.UseSetting("Signing:SmsEnabled", SmsEnabled ? "true" : "false");
    }

    protected virtual bool SmsEnabled => true;

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        foreach (var f in new[] { _db, _db + "-wal", _db + "-shm" }) try { File.Delete(f); } catch { /* yok say */ }
    }
}

public class ApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string AdminEmail = "admin@personelimza.test";
    private const string AdminPw = "Admin2026!guvenli";
    private const string OwnerEmail = "ik@ornek.test";
    private const string DemoPw = "Demo2026!guvenli";

    private HttpClient Client() => factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true, BaseAddress = new Uri("https://localhost") });

    private async Task<HttpClient> LoginAsync(string email, string pw)
    {
        var c = Client();
        var res = await c.PostAsJsonAsync("/api/auth/login", new { userName = email, password = pw });
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var body = await res.Content.ReadFromJsonAsync<JsonObject>();
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body!["auth"]!["accessToken"]!.GetValue<string>());
        c.DefaultRequestHeaders.Add("X-Requested-With", "personelimza");
        return c;
    }

    private static async Task<JsonObject> Json(HttpResponseMessage res, HttpStatusCode expected = HttpStatusCode.OK)
    {
        var text = await res.Content.ReadAsStringAsync();
        Assert.True(res.StatusCode == expected, $"{(int)res.StatusCode} {res.RequestMessage?.RequestUri}: {text}");
        return string.IsNullOrEmpty(text) ? [] : JsonNode.Parse(text)!.AsObject();
    }

    private static string S(JsonNode? n) => n!.GetValue<string>();

    /// <summary>Yeni personel + standart set ile süreç başlatır, linkteki anahtarı döndürür.</summary>
    private static async Task<(string ProcessId, string Token)> StartProcessAsync(HttpClient owner, string first)
    {
        var tc = ValidTc(Random.Shared.Next(10000000, 99999999));
        var emp = await Json(await owner.PostAsJsonAsync("/api/employees", new
        {
            firstName = first, lastName = "Test", nationalId = tc, phone = $"0532{Random.Shared.Next(1000000, 9999999)}", email = "t@ornek.test",
            position = "Uzman", department = "Satış", startDate = "2027-01-04",
        }));
        var packages = JsonNode.Parse(await owner.GetStringAsync("/api/packages"))!.AsArray();
        var created = await Json(await owner.PostAsJsonAsync("/api/processes", new { employeeId = S(emp["id"]), packageId = S(packages[0]!["id"]), sendSms = true, sendEmail = false }));
        var link = S(created["link"]);
        Assert.Contains("/imza/", link);
        return (S(created["id"]), link[(link.LastIndexOf('/') + 1)..]);
    }

    private async Task<HttpClient> SignSessionAsync(string token)
    {
        var c = Client();
        var otp = await Json(await c.PostAsync($"/api/sign/{token}/otp", null));
        var session = await Json(await c.PostAsJsonAsync($"/api/sign/{token}/verify", new { code = S(otp["devCode"]) }));
        c.DefaultRequestHeaders.Add("X-Sign-Session", S(session["sessionToken"]));
        return c;
    }

    /// <summary>Personel tarafında her belgeyi kendi yöntemiyle imzalar ve son onayı verir.</summary>
    private static async Task<JsonObject> SignAllAsync(HttpClient c, string token)
    {
        var overview = await Json(await c.GetAsync($"/api/sign/{token}/documents"));
        foreach (var d in overview["documents"]!.AsArray())
        {
            var id = S(d!["id"]);
            switch (S(d["method"]))
            {
                case "Approval":
                case "WetSignature":
                    await Json(await c.PostAsJsonAsync($"/api/sign/{token}/documents/{id}/approve", new { readToEnd = true, readSeconds = 12 }));
                    break;
                case "SmsOtp":
                    var otp = await Json(await c.PostAsync($"/api/sign/{token}/documents/{id}/otp", null));
                    await Json(await c.PostAsJsonAsync($"/api/sign/{token}/documents/{id}/approve", new { readToEnd = true, code = S(otp["devCode"]) }));
                    break;
                case "MobileSignature":
                    var start = await Json(await c.PostAsync($"/api/sign/{token}/documents/{id}/mobile", null));
                    Assert.Equal("Pending", S(start["status"]));
                    JsonObject st;
                    var tries = 0;
                    do
                    {
                        await Task.Delay(1000);
                        st = await Json(await c.GetAsync($"/api/sign/{token}/documents/{id}/mobile/{S(start["requestId"])}"));
                    } while (S(st["status"]) == "Pending" && ++tries < 10);
                    Assert.Equal("Signed", S(st["status"]));
                    break;
                case "ESignature":
                    await Json(await c.PostAsync($"/api/sign/{token}/documents/{id}/esign/simulate", null));
                    break;
            }
        }
        var final = await Json(await c.PostAsync($"/api/sign/{token}/complete/otp", null));
        // İmza çizilmeden son onay verilemez
        await Json(await c.PostAsJsonAsync($"/api/sign/{token}/complete", new { code = S(final["devCode"]) }), HttpStatusCode.BadRequest);
        return await Json(await c.PostAsJsonAsync($"/api/sign/{token}/complete", new { code = S(final["devCode"]), signature = TestImages.SignatureDataUrl }));
    }

    [Fact]
    public async Task Unauthenticated_requests_are_rejected_and_headers_set()
    {
        var c = Client();
        Assert.Equal(HttpStatusCode.Unauthorized, (await c.GetAsync("/api/employees")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await c.GetAsync("/api/platform/companies")).StatusCode);
        var health = await c.GetAsync("/api/health");
        Assert.Equal(HttpStatusCode.OK, health.StatusCode);
        Assert.Equal("DENY", health.Headers.GetValues("X-Frame-Options").Single());
        Assert.Contains("frame-ancestors 'none'", health.Headers.GetValues("Content-Security-Policy").Single());
        Assert.False(health.Headers.Contains("Server"));
        Assert.Equal(HttpStatusCode.NotFound, (await c.GetAsync("/api/yok-boyle-bir-sey")).StatusCode);
    }

    [Fact]
    public async Task Wrong_password_is_generic_and_locks_after_five_attempts()
    {
        var owner = await LoginAsync(AdminEmail, AdminPw);
        var company = await CreateCompanyAsync(owner, "kilit");
        var c = Client();
        for (var i = 0; i < 5; i++)
        {
            var res = await c.PostAsJsonAsync("/api/auth/login", new { userName = company.Email, password = "yanlis-sifre-123" });
            Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
        }
        var locked = await c.PostAsJsonAsync("/api/auth/login", new { userName = company.Email, password = company.Password });
        Assert.Equal(HttpStatusCode.Unauthorized, locked.StatusCode);
        Assert.Contains("kilitli", await locked.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Full_signing_flow_with_employer_countersign_produces_pdf()
    {
        var owner = await LoginAsync(OwnerEmail, DemoPw);
        var (pid, token) = await StartProcessAsync(owner, "Akış");

        var anon = Client();
        var intro = await Json(await anon.GetAsync($"/api/sign/{token}"));
        Assert.Equal("Akış", S(intro["employeeFirstName"]));
        Assert.Equal(14, intro["documentCount"]!.GetValue<int>());
        Assert.Equal(HttpStatusCode.Unauthorized, (await anon.GetAsync($"/api/sign/{token}/documents")).StatusCode);

        var c = await SignSessionAsync(token);
        var done = await SignAllAsync(c, token);
        Assert.NotNull(done["documents"]);

        var detail = await Json(await owner.GetAsync($"/api/processes/{pid}"));
        Assert.Equal("AwaitingEmployer", S(detail["status"]));
        var awaiting = detail["documents"]!.AsArray().Where(d => S(d!["status"]) == "AwaitingEmployer").ToList();
        Assert.Equal(2, awaiting.Count); // İş sözleşmesi + rekabet yasağı

        foreach (var d in awaiting)
        {
            var docId = S(d!["id"]);
            var start = await Json(await owner.PostAsync($"/api/processes/{pid}/documents/{docId}/countersign/mobile", null));
            JsonObject st;
            var tries = 0;
            do
            {
                await Task.Delay(1000);
                st = await Json(await owner.GetAsync($"/api/processes/{pid}/documents/{docId}/countersign/mobile/{S(start["requestId"])}"));
            } while (S(st["status"]) == "Pending" && ++tries < 10);
            Assert.Equal("Signed", S(st["status"]));
        }

        detail = await Json(await owner.GetAsync($"/api/processes/{pid}"));
        Assert.Equal("Completed", S(detail["status"]));
        Assert.True(detail["hasPdf"]!.GetValue<bool>());
        Assert.NotNull(detail["handSignatureFileId"]);
        var sigPng = await owner.GetByteArrayAsync($"/api/processes/{pid}/files/{S(detail["handSignatureFileId"])}");
        Assert.Equal(0x89, sigPng[0]);
        var evidence = detail["documents"]![0]!["evidences"]!.AsArray();
        Assert.Contains(evidence, e => S(e!["signerRole"]) == "Employer" && e["isSimulated"]!.GetValue<bool>());

        var pdf = await owner.GetAsync($"/api/processes/{pid}/pdf");
        Assert.Equal("application/pdf", pdf.Content.Headers.ContentType?.MediaType);
        var bytes = await pdf.Content.ReadAsByteArrayAsync();
        Assert.Equal("%PDF", Encoding.ASCII.GetString(bytes, 0, 4));
        if (Environment.GetEnvironmentVariable("PDF_OUT") is { Length: > 0 } outPath) await File.WriteAllBytesAsync(outPath, bytes);

        var employeePdf = await c.GetAsync($"/api/sign/{token}/pdf");
        Assert.Equal(HttpStatusCode.OK, employeePdf.StatusCode);

        // Doğrulama kodları mesaj kayıtlarında maskeli
        var messages = detail["messages"]!.AsArray();
        Assert.Contains(messages, m => S(m!["body"]).Contains("******"));
        Assert.DoesNotContain(messages, m => System.Text.RegularExpressions.Regex.IsMatch(S(m!["body"]), @"kodunuz \d{6}"));
    }

    [Fact]
    public async Task Otp_brute_force_is_limited_and_locks_the_link()
    {
        var owner = await LoginAsync(OwnerEmail, DemoPw);
        var (pid, token) = await StartProcessAsync(owner, "Kaba");
        var c = Client();
        await Json(await c.PostAsync($"/api/sign/{token}/otp", null));
        for (var i = 0; i < 5; i++)
            await Json(await c.PostAsJsonAsync($"/api/sign/{token}/verify", new { code = "000000" }), HttpStatusCode.BadRequest);
        var exhausted = await c.PostAsJsonAsync($"/api/sign/{token}/verify", new { code = "000000" });
        Assert.Contains("Yeni kod", await exhausted.Content.ReadAsStringAsync());

        // Yeni kod için 60 sn beklemek gerekir
        Assert.Equal((HttpStatusCode)429, (await c.PostAsync($"/api/sign/{token}/otp", null)).StatusCode);

        // İK yeni link üretince kilit ve sayaçlar sıfırlanır, eski link geçersizleşir
        var renewed = await Json(await owner.PostAsync($"/api/processes/{pid}/renew?sms=false", null));
        Assert.Equal(HttpStatusCode.NotFound, (await c.GetAsync($"/api/sign/{token}")).StatusCode);
        Assert.NotNull(renewed["link"]);
    }

    [Fact]
    public async Task Companies_cannot_see_each_others_data()
    {
        var admin = await LoginAsync(AdminEmail, AdminPw);
        var other = await CreateCompanyAsync(admin, "izole");
        var otherOwner = await LoginAsync(other.Email, other.Password);

        var demoOwner = await LoginAsync(OwnerEmail, DemoPw);
        var (pid, _) = await StartProcessAsync(demoOwner, "Gizli");
        var demoEmployees = await Json(await demoOwner.GetAsync("/api/employees"));
        var demoEmpId = S(demoEmployees["items"]![0]!["id"]);

        Assert.Equal(HttpStatusCode.NotFound, (await otherOwner.GetAsync($"/api/processes/{pid}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await otherOwner.GetAsync($"/api/employees/{demoEmpId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await otherOwner.GetAsync($"/api/processes/{pid}/pdf")).StatusCode);
        var list = await Json(await otherOwner.GetAsync("/api/employees"));
        Assert.Equal(0, list["total"]!.GetValue<int>());
        Assert.Equal(14, JsonNode.Parse(await otherOwner.GetStringAsync("/api/templates"))!.AsArray().Count); // kütüphane kuruldu

        // Platform yöneticisi şirket verisine erişemez (KVKK: veri sorumlusu müşteridir)
        Assert.Equal(HttpStatusCode.Forbidden, (await admin.GetAsync("/api/employees")).StatusCode);
        // Şirket sahibi platform uçlarına erişemez
        Assert.Equal(HttpStatusCode.Forbidden, (await demoOwner.GetAsync("/api/platform/companies")).StatusCode);
    }

    [Fact]
    public async Task Viewer_can_read_but_cannot_write()
    {
        var owner = await LoginAsync(OwnerEmail, DemoPw);
        var email = $"izleyici{Guid.NewGuid():N}"[..20] + "@ornek.test";
        await Json(await owner.PostAsJsonAsync("/api/users", new { userName = email, fullName = "İzleyici", role = "Viewer", canCountersign = false, password = "Izleyici2026!x" }));
        var viewer = await LoginAsync(email, "Izleyici2026!x");
        Assert.Equal(HttpStatusCode.OK, (await viewer.GetAsync("/api/employees")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await viewer.PostAsJsonAsync("/api/employees", new { firstName = "A", lastName = "B", phone = "05321112233" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await viewer.GetAsync("/api/users")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await owner.PostAsJsonAsync("/api/users", new { userName = "x@ornek.test", fullName = "X", role = "PlatformAdmin", password = "Platform2026!x" })).StatusCode);
    }

    [Fact]
    public async Task Refresh_token_rotates_and_reuse_revokes_family()
    {
        var c = Client();
        c.DefaultRequestHeaders.Add("X-Requested-With", "personelimza");
        var login = await c.PostAsJsonAsync("/api/auth/login", new { userName = OwnerEmail, password = DemoPw });
        var oldCookie = login.Headers.GetValues("Set-Cookie").Single().Split(';')[0];
        Assert.StartsWith("pi_rt=", oldCookie);
        var first = await c.PostAsync("/api/auth/refresh", null);
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);

        // Aynı (eski) çerezle tekrar: zincir iptal
        var thief = Client();
        thief.DefaultRequestHeaders.Add("X-Requested-With", "personelimza");
        thief.DefaultRequestHeaders.Add("Cookie", oldCookie);
        Assert.Equal(HttpStatusCode.Unauthorized, (await thief.PostAsync("/api/auth/refresh", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await c.PostAsync("/api/auth/refresh", null)).StatusCode);

        // CSRF başlığı olmadan yenileme yapılamaz
        var noCsrf = Client();
        Assert.Equal(HttpStatusCode.Forbidden, (await noCsrf.PostAsync("/api/auth/refresh", null)).StatusCode);
    }

    [Fact]
    public async Task Two_factor_login_requires_totp_code()
    {
        var admin = await LoginAsync(AdminEmail, AdminPw);
        var co = await CreateCompanyAsync(admin, "ikiadim");
        var owner = await LoginAsync(co.Email, co.Password);
        var setup = await Json(await owner.PostAsync("/api/me/2fa/setup", null));
        var secret = S(setup["secret"]);
        await Json(await owner.PostAsJsonAsync("/api/me/2fa/enable", new { code = Totp(secret) }), HttpStatusCode.NoContent);

        var c = Client();
        var step1 = await Json(await c.PostAsJsonAsync("/api/auth/login", new { userName = co.Email, password = co.Password }));
        Assert.True(step1["requiresTwoFactor"]!.GetValue<bool>());
        Assert.Null(step1["auth"]);
        Assert.Equal(HttpStatusCode.Unauthorized, (await c.PostAsJsonAsync("/api/auth/login/2fa", new { challengeToken = S(step1["challengeToken"]), code = "123456" })).StatusCode);
        var ok = await Json(await c.PostAsJsonAsync("/api/auth/login/2fa", new { challengeToken = S(step1["challengeToken"]), code = Totp(secret) }));
        Assert.NotNull(ok["accessToken"]);
    }

    [Fact]
    public void ESignature_rejects_tampered_content()
    {
        using var scope = factory.Services.CreateScope();
        var es = scope.ServiceProvider.GetRequiredService<IESignatureService>();
        var data = Encoding.UTF8.GetBytes("İş sözleşmesi metni");
        var cms = es.SimulateSign(data, "Ayşe Demir", "10000000146");
        var ok = es.Verify(cms, data, "10000000146", requireQualified: false);
        Assert.True(ok.Valid, ok.Error);
        Assert.Equal("10000000146", ok.Certificate!.NationalId);
        Assert.False(es.Verify(cms, Encoding.UTF8.GetBytes("İş sözleşmesi metni (değiştirildi)"), null, false).Valid);
        Assert.False(es.Verify(cms, data, "10000000078", false).Valid);   // başka kişinin kimliği
        Assert.False(es.Verify(cms, data, null, requireQualified: true).Valid); // öz-imzalı sertifika NES değildir
    }

    [Fact]
    public async Task Demo_request_requires_consent_and_ignores_bots()
    {
        var c = Client();
        await Json(await c.PostAsJsonAsync("/api/public/demo-request", new { fullName = "Ali", companyName = "Ali AŞ", phone = "05321234567", consent = false }), HttpStatusCode.BadRequest);
        await Json(await c.PostAsJsonAsync("/api/public/demo-request", new { fullName = "Bot", companyName = "Bot", phone = "05321234567", consent = true, website = "http://spam" }), HttpStatusCode.Accepted);
        await Json(await c.PostAsJsonAsync("/api/public/demo-request", new { fullName = "Ali Veli", companyName = "Veli Lojistik", phone = "05321234567", consent = true, employeeCount = "50-249" }), HttpStatusCode.Accepted);
        var admin = await LoginAsync(AdminEmail, AdminPw);
        var leads = JsonNode.Parse(await admin.GetStringAsync("/api/platform/leads"))!.AsArray();
        Assert.Contains(leads, l => S(l!["companyName"]) == "Veli Lojistik");
        Assert.DoesNotContain(leads, l => S(l!["companyName"]) == "Bot");
    }

    // ---------- yardımcılar ----------

    private record NewCompany(string Email, string Password);

    private static async Task<NewCompany> CreateCompanyAsync(HttpClient admin, string tag)
    {
        var email = $"{tag}{Guid.NewGuid():N}"[..20] + "@firma.test";
        const string pw = "Sahip2026!guvenli";
        await Json(await admin.PostAsJsonAsync("/api/platform/companies", new
        {
            company = new { name = $"{tag} Ltd. Şti.", shortName = tag.ToUpperInvariant(), isActive = true, linkValidDays = 7 },
            ownerEmail = email, ownerName = "Sahip Kişi", ownerPassword = pw, installLibrary = true,
        }));
        return new NewCompany(email, pw);
    }

    private static string ValidTc(int nineDigitsSeed)
    {
        var d = (nineDigitsSeed.ToString("D8") + "1").Select(c => c - '0').ToArray(); // 9 hane, ilk hane sıfır değil
        if (d[0] == 0) d[0] = 1;
        var odd = d[0] + d[2] + d[4] + d[6] + d[8];
        var even = d[1] + d[3] + d[5] + d[7];
        var d10 = ((odd * 7 - even) % 10 + 10) % 10;
        var d11 = (d.Sum() + d10) % 10;
        return string.Concat(d) + d10 + d11;
    }

    private static string Totp(string secret)
    {
        const string alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";
        var bytes = new List<byte>();
        int buffer = 0, bits = 0;
        foreach (var ch in secret)
        {
            buffer = (buffer << 5) | alphabet.IndexOf(ch);
            bits += 5;
            if (bits >= 8) { bytes.Add((byte)((buffer >> (bits - 8)) & 0xFF)); bits -= 8; }
        }
        var msg = BitConverter.GetBytes(DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 30);
        if (BitConverter.IsLittleEndian) Array.Reverse(msg);
        var hash = HMACSHA1.HashData(bytes.ToArray(), msg);
        var o = hash[^1] & 0x0F;
        var bin = ((hash[o] & 0x7F) << 24) | (hash[o + 1] << 16) | (hash[o + 2] << 8) | hash[o + 3];
        return (bin % 1_000_000).ToString("D6");
    }
}
