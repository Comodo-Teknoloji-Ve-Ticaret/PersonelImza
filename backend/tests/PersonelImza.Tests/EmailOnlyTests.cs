using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Mvc.Testing;

namespace PersonelImza.Tests;

/// <summary>SMS kapalı (varsayılan): davet ve doğrulama kodu yalnız e-postayla gider.</summary>
public sealed class EmailOnlyFactory : ApiFactory
{
    protected override bool SmsEnabled => false;
}

public class EmailOnlyTests(EmailOnlyFactory factory) : IClassFixture<EmailOnlyFactory>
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
    public async Task Without_sms_invite_and_codes_go_by_email_and_email_is_required()
    {
        var owner = Client();
        var login = await Ok(await owner.PostAsJsonAsync("/api/auth/login", new { userName = "ik@ornek.test", password = "Demo2026!guvenli" }));
        owner.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", S(login["auth"]!["accessToken"]));
        var pkg = (await Ok(await owner.GetAsync("/api/packages"))).AsArray().First()!;

        var noMail = await Ok(await owner.PostAsJsonAsync("/api/employees", new { firstName = "Epostasız", lastName = "Kişi", phone = "05327770551" }));
        var refused = await owner.PostAsJsonAsync("/api/processes", new { employeeId = S(noMail["id"]), packageId = S(pkg["id"]), sendSms = true, sendEmail = false });
        Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
        Assert.Contains("e-posta", await refused.Content.ReadAsStringAsync());

        var emp = await Ok(await owner.PostAsJsonAsync("/api/employees", new { firstName = "Eposta", lastName = "Deneme", phone = "05327770552", email = "eposta.deneme@ornek.com" }));
        var created = await Ok(await owner.PostAsJsonAsync("/api/processes", new { employeeId = S(emp["id"]), packageId = S(pkg["id"]), sendSms = true, sendEmail = false }));
        var token = S(created["link"]).Split('/').Last();
        var otp = await Ok(await Client().PostAsync($"/api/sign/{token}/otp", null));
        Assert.Equal("ep***@ornek.com", S(otp["sentTo"]));

        var msgs = (await Ok(await owner.GetAsync("/api/messages")))["items"]!.AsArray()
            .Where(m => S(m!["to"]).Contains("eposta.deneme")).ToList();
        Assert.All(msgs, m => Assert.Equal("Email", S(m!["channel"])));
        Assert.Contains(msgs, m => S(m!["body"]).Contains(token));
        var codeMail = msgs.First(m => S(m!["subject"]).Contains("doğrulama kodu"))!;
        Assert.DoesNotContain(S(otp["devCode"]), S(codeMail["body"]) + S(codeMail["subject"])); // kayıtta kod maskeli
        var all = (await Ok(await owner.GetAsync("/api/messages")))["items"]!.AsArray();
        Assert.DoesNotContain(all, m => S(m!["channel"]) == "Sms" && S(m!["body"]).Contains(token));
    }
}
