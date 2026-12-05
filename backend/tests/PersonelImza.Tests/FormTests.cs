using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Mvc.Testing;

namespace PersonelImza.Tests;

/// <summary>Personelin doldurduğu alanlar ([[Etiket]]) ve tablo içeren hazır sözleşme seti.</summary>
public class FormTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private HttpClient Client() => factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true, BaseAddress = new Uri("https://localhost") });

    private static async Task<JsonNode> Ok(HttpResponseMessage res)
    {
        var text = await res.Content.ReadAsStringAsync();
        Assert.True(res.IsSuccessStatusCode, $"{(int)res.StatusCode} {res.RequestMessage?.RequestUri}: {text}");
        return JsonNode.Parse(text)!;
    }

    private static string S(JsonNode? n) => n!.GetValue<string>();

    [Fact]
    public async Task Franchise_set_fields_are_filled_once_then_locked_and_pdf_is_built()
    {
        var owner = Client();
        var login = await Ok(await owner.PostAsJsonAsync("/api/auth/login", new { userName = "ik@ornek.test", password = "Demo2026!guvenli" }));
        owner.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", S(login["auth"]!["accessToken"]));
        var pkg = (await Ok(await owner.GetAsync("/api/packages"))).AsArray().First(p => S(p!["name"]) == "Kurye franchise sözleşme seti")!;
        Assert.Equal(14, pkg["items"]!.AsArray().Count);

        var emp = await Ok(await owner.PostAsJsonAsync("/api/employees", new { firstName = "Kurye", lastName = "Deneme", phone = "05327770441" }));
        var created = await Ok(await owner.PostAsJsonAsync("/api/processes", new { employeeId = S(emp["id"]), packageId = S(pkg["id"]), sendSms = true, sendEmail = false }));
        var token = S(created["link"]).Split('/').Last();
        var c = Client();
        var otp = await Ok(await c.PostAsync($"/api/sign/{token}/otp", null));
        var session = await Ok(await c.PostAsJsonAsync($"/api/sign/{token}/verify", new { code = S(otp["devCode"]) }));
        c.DefaultRequestHeaders.Add("X-Sign-Session", S(session["sessionToken"]));

        var ov = await Ok(await c.GetAsync($"/api/sign/{token}/documents"));
        Assert.False(ov["formDone"]!.GetValue<bool>());
        var form = ov["form"]!.AsArray();
        var unvan = form.First(f => S(f!["label"]) == "Adı soyadı / unvanı")!;
        Assert.Equal("Kurye Deneme", S(unvan["value"]));            // sistemden ön dolduruldu
        Assert.True(unvan["documents"]!.AsArray().Count >= 5);        // tek sefer sorulur, 5+ belgede geçer
        Assert.True(form.First(f => S(f!["label"]) == "Adres")!["multiline"]!.GetValue<bool>());

        var first = ov["documents"]!.AsArray().First(d => S(d!["code"]) == "FRS-01")!;
        Assert.Contains("[[Vergi dairesi]]", S(first["content"]));
        // Alanlar doldurulmadan alan içeren belge onaylanamaz
        Assert.Equal(HttpStatusCode.BadRequest, (await c.PostAsJsonAsync($"/api/sign/{token}/documents/{S(first["id"])}/approve", new { readToEnd = true })).StatusCode);
        // Eksik alanla kaydedilemez
        Assert.Equal(HttpStatusCode.BadRequest, (await c.PostAsJsonAsync($"/api/sign/{token}/form", new { values = new Dictionary<string, string> { ["Vergi dairesi"] = "Düden" } })).StatusCode);

        Dictionary<string, string> Values(string vd) => form.ToDictionary(f => S(f!["label"]), f => S(f!["label"]) switch
        {
            "Vergi dairesi" => vd,
            "Adres" => "Kepez Mah. 1. Sk. No:3\nAntalya",
            _ when f!["isDate"]!.GetValue<bool>() => "04.12.2026",
            _ => f!["value"]?.GetValue<string>() ?? "12",
        });
        Assert.True(form.First(f => S(f!["label"]) == "Sözleşme tarihi")!["isDate"]!.GetValue<bool>());
        var badDate = Values("Düden"); badDate["Sözleşme tarihi"] = "yarın";
        Assert.Equal(HttpStatusCode.BadRequest, (await c.PostAsJsonAsync($"/api/sign/{token}/form", new { values = badDate })).StatusCode);
        // Zorunlu belgeler yüklenmeden form kaydedilemez.
        Assert.Equal(HttpStatusCode.BadRequest, (await c.PostAsJsonAsync($"/api/sign/{token}/form", new { values = Values("Düden") })).StatusCode);
        async Task<HttpResponseMessage> Upload(string key, byte[] data)
        {
            var body = new MultipartFormDataContent { { new ByteArrayContent(data), "file", "belge.png" } };
            return await c.PostAsync($"/api/sign/{token}/uploads/{key}", body);
        }
        Assert.Equal(HttpStatusCode.BadRequest, (await Upload("sabika", "merhaba"u8.ToArray())).StatusCode); // resim/PDF değil
        Assert.Equal(HttpStatusCode.NotFound, (await Upload("pasaport", TestImages.Png(40, 40))).StatusCode);
        foreach (var key in new[] { "sabika", "nufus", "ikametgah", "ehliyet", "kimlik", "kimlik" })
        {
            var o = await Ok(await Upload(key, TestImages.Png(40, 40)));
            Assert.False(o["formDone"]!.GetValue<bool>());
        }
        var saved = await Ok(await c.PostAsJsonAsync($"/api/sign/{token}/form", new { values = Values("Yanlış VD") }));
        Assert.All(saved["uploads"]!.AsArray(), u => Assert.NotNull(u!["fileId"]));
        saved = await Ok(await c.PostAsJsonAsync($"/api/sign/{token}/form", new { values = Values("Düden") })); // onaydan önce düzeltilebilir
        Assert.True(saved["formDone"]!.GetValue<bool>());
        first = saved["documents"]!.AsArray().First(d => S(d!["code"]) == "FRS-01")!;
        Assert.Contains("Vergi dairesi: Düden", S(first["content"]));
        Assert.DoesNotContain("[[", S(first["content"]));
        Assert.NotEqual(S(ov["documents"]!.AsArray().First(d => S(d!["code"]) == "FRS-01")!["contentHash"]), S(first["contentHash"]));

        foreach (var d in saved["documents"]!.AsArray())
            await Ok(await c.PostAsJsonAsync($"/api/sign/{token}/documents/{S(d!["id"])}/approve", new { readToEnd = true, readSeconds = 5 }));
        Assert.Equal(HttpStatusCode.Conflict, (await c.PostAsJsonAsync($"/api/sign/{token}/form", new { values = Values("Başka") })).StatusCode);

        var final = await Ok(await c.PostAsync($"/api/sign/{token}/complete/otp", null));
        var done = await Ok(await c.PostAsJsonAsync($"/api/sign/{token}/complete", new { code = S(final["devCode"]), signature = TestImages.SignatureDataUrl }));
        Assert.NotNull(done["employeeCompletedAt"]);
        Assert.Contains("arasında 04.12.2026 tarihinde imzalanmıştır", S(done["documents"]!.AsArray().First(d => S(d!["code"]) == "FRS-01")!["content"]));

        // İşveren karşı onayı: ilk belgede imza çizmek zorunlu, sonrakilerde aynı imza kullanılır
        var pid = S(created["id"]);
        var awaiting = (await Ok(await owner.GetAsync($"/api/processes/{pid}")))["documents"]!.AsArray().Where(d => S(d!["status"]) == "AwaitingEmployer").Select(d => S(d!["id"])).ToList();
        Assert.Equal(8, awaiting.Count);
        Assert.Equal(HttpStatusCode.BadRequest, (await owner.PostAsJsonAsync($"/api/processes/{pid}/documents/{awaiting[0]}/countersign/approve", new { password = "Demo2026!guvenli" })).StatusCode);
        var detail = await Ok(await owner.PostAsJsonAsync($"/api/processes/{pid}/documents/{awaiting[0]}/countersign/approve", new { password = "Demo2026!guvenli", signature = TestImages.SignatureDataUrl }));
        Assert.NotNull(detail["employerSignatureFileId"]);
        foreach (var id in awaiting.Skip(1))
            detail = await Ok(await owner.PostAsJsonAsync($"/api/processes/{pid}/documents/{id}/countersign/approve", new { password = "Demo2026!guvenli" }));
        Assert.Equal("Completed", S(detail["status"]));
        Assert.True(detail["hasPdf"]!.GetValue<bool>());
        var uploads = detail["uploads"]!.AsArray();
        Assert.Equal(5, uploads.Count);
        var kimlik = await owner.GetAsync($"/api/processes/{pid}/files/{S(uploads.First(u => S(u!["key"]) == "kimlik")!["fileId"])}");
        Assert.Equal("image/png", kimlik.Content.Headers.ContentType!.MediaType);
    }
}
