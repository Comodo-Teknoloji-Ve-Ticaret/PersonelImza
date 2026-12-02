using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using MimeKit;
using PersonelImza.Application;
using PersonelImza.Domain;
using PersonelImza.Infrastructure.Persistence;

namespace PersonelImza.Infrastructure.Messaging;

public record SettingDef(string Key, string Group, string Label, bool IsSecret, string? Default = null, string? Hint = null);

public static class SettingKeys
{
    public static readonly IReadOnlyList<SettingDef> All =
    [
        new("sms.provider", "SMS", "SMS sağlayıcısı", false, "None", "None, Netgsm veya IletiMerkezi"),
        new("sms.header", "SMS", "SMS başlığı (gönderici adı)", false, null, "Sağlayıcıda onaylı başlık"),
        new("sms.user", "SMS", "Netgsm kullanıcı kodu", false),
        new("sms.password", "SMS", "Netgsm şifresi", true),
        new("sms.apiKey", "SMS", "İleti Merkezi API anahtarı", false),
        new("sms.apiSecret", "SMS", "İleti Merkezi gizli anahtarı", true),
        new("smtp.host", "E-posta", "SMTP sunucusu", false),
        new("smtp.port", "E-posta", "SMTP portu", false, "587"),
        new("smtp.user", "E-posta", "SMTP kullanıcı", false),
        new("smtp.password", "E-posta", "SMTP şifresi", true),
        new("smtp.fromEmail", "E-posta", "Gönderen e-posta", false),
        new("smtp.fromName", "E-posta", "Gönderen adı", false, "Personel İmza"),
        new("mobilesign.provider", "Mobil imza", "Mobil imza sağlayıcısı", false, "None", "None: tanımsız (geliştirmede simülasyon). Sağlayıcı sözleşmesi sonrası eklenir."),
        new("mobilesign.apiUrl", "Mobil imza", "Sağlayıcı API adresi", false),
        new("mobilesign.apiKey", "Mobil imza", "Sağlayıcı API anahtarı", false),
        new("mobilesign.apiSecret", "Mobil imza", "Sağlayıcı gizli anahtarı", true),
    ];

    public static SettingDef? Find(string key) => All.FirstOrDefault(d => d.Key == key);
}

/// <summary>Entegrasyon ayarları veritabanında; şifre ve gizli anahtarlar Data Protection ile şifreli. Gizli değerler istemciye hiç gönderilmez.</summary>
public class SettingsStore(AppDbContext db, IDataProtectionProvider dp, TimeProvider time) : ISettingsStore
{
    private readonly IDataProtector _protector = dp.CreateProtector("PersonelImza.IntegrationSettings.v1");

    public async Task<RuntimeSettings> LoadAsync(CancellationToken ct)
    {
        var rows = await db.IntegrationSettings.AsNoTracking().ToDictionaryAsync(s => s.Key, ct);
        string? V(string key)
        {
            if (rows.TryGetValue(key, out var row) && !string.IsNullOrEmpty(row.Value))
                return row.IsSecret ? Unprotect(row.Value) : row.Value;
            return SettingKeys.Find(key)?.Default;
        }
        return new RuntimeSettings(
            new SmsSettings(V("sms.provider") ?? "None", V("sms.user"), V("sms.password"), V("sms.header"), V("sms.apiKey"), V("sms.apiSecret")),
            new SmtpSettings(V("smtp.host"), int.TryParse(V("smtp.port"), out var port) ? port : 587, V("smtp.user"), V("smtp.password"), V("smtp.fromEmail"), V("smtp.fromName")),
            new MobileSignSettings(V("mobilesign.provider") ?? "None", V("mobilesign.apiUrl"), V("mobilesign.apiKey"), V("mobilesign.apiSecret")));
    }

    public async Task<IReadOnlyList<SettingDto>> ListAsync(CancellationToken ct)
    {
        var rows = await db.IntegrationSettings.AsNoTracking().ToDictionaryAsync(s => s.Key, ct);
        return SettingKeys.All.Select(d =>
        {
            rows.TryGetValue(d.Key, out var row);
            var has = !string.IsNullOrEmpty(row?.Value);
            return new SettingDto(d.Key, d.Group, d.Label, d.IsSecret, d.IsSecret ? null : has ? row!.Value : d.Default, has, d.Hint, row?.UpdatedAt);
        }).ToList();
    }

    public async Task SaveAsync(IReadOnlyDictionary<string, string?> values, Guid? userId, CancellationToken ct)
    {
        var now = time.GetUtcNow().UtcDateTime;
        foreach (var (key, raw) in values)
        {
            var def = SettingKeys.Find(key) ?? throw new BadRequestException($"Bilinmeyen ayar: {key}");
            var value = raw?.Trim();
            if (value is { Length: > 2000 }) throw new BadRequestException($"{def.Label} çok uzun.");
            // Gizli alan boş gönderilirse mevcut değer korunur (istemci gizli değeri hiç görmez).
            if (def.IsSecret && string.IsNullOrEmpty(value)) continue;
            var row = await db.IntegrationSettings.FirstOrDefaultAsync(s => s.Key == key, ct);
            if (row is null) db.IntegrationSettings.Add(row = new IntegrationSetting { Key = key });
            row.IsSecret = def.IsSecret;
            row.Value = string.IsNullOrEmpty(value) ? null : def.IsSecret ? _protector.Protect(value) : value;
            row.UpdatedAt = now;
            row.UpdatedById = userId;
        }
        await db.SaveChangesAsync(ct);
    }

    private string? Unprotect(string value)
    {
        try { return _protector.Unprotect(value); }
        catch (CryptographicException) { return null; }
    }
}

/// <summary>
/// SMS (Netgsm / İleti Merkezi) ve e-posta (SMTP). Sağlayıcı yoksa ve simülasyon açıksa mesaj yalnız kayda geçer.
/// Her mesaj imza_message_logs tablosuna yazılır; doğrulama kodları kayıtta maskelenir.
/// </summary>
public class MessageService(AppDbContext db, ISettingsStore settings, IHttpClientFactory http, SigningOptions options, TimeProvider time, ILogger<MessageService> log) : IMessageService
{
    public async Task<MessageLog> SendSmsAsync(OutgoingSms sms, CancellationToken ct)
    {
        var cfg = (await settings.LoadAsync(ct)).Sms;
        var row = new MessageLog { CompanyId = sms.CompanyId, ProcessId = sms.ProcessId, Channel = MessageChannel.Sms, To = sms.To, Body = sms.StoredBody ?? sms.Body, CreatedAt = Now, Provider = cfg.Provider };
        var (ok, id, error) = cfg.Provider switch
        {
            "Netgsm" when Has(cfg.User, cfg.Password, cfg.Header) => await NetgsmAsync(sms, cfg, ct),
            "IletiMerkezi" when Has(cfg.ApiKey, cfg.ApiSecret, cfg.Header) => await IletiMerkeziAsync(sms, cfg, ct),
            _ => (false, null, null),
        };
        if (cfg.Provider is "Netgsm" or "IletiMerkezi" && (ok || error is not null))
        {
            row.Status = ok ? MessageStatus.Sent : MessageStatus.Failed;
            row.ProviderMessageId = id;
            row.Error = error;
        }
        else if (options.AllowSimulation)
        {
            row.Provider = "Simülasyon";
            row.Status = MessageStatus.Simulated;
        }
        else
        {
            row.Status = MessageStatus.Failed;
            row.Error = "SMS sağlayıcısı tanımlı değil.";
        }
        db.MessageLogs.Add(row);
        await db.SaveChangesAsync(ct);
        if (row.Status == MessageStatus.Failed)
        {
            log.LogWarning("SMS gönderilemedi: {Error}", row.Error);
            throw new AppException("SMS gönderilemedi. Lütfen daha sonra tekrar deneyin.");
        }
        return row;
    }

    public async Task<MessageLog?> SendEmailAsync(OutgoingEmail mail, CancellationToken ct)
    {
        var cfg = (await settings.LoadAsync(ct)).Smtp;
        var row = new MessageLog { CompanyId = mail.CompanyId, ProcessId = mail.ProcessId, Channel = MessageChannel.Email, To = mail.To, Subject = mail.Subject, Body = mail.Body, CreatedAt = Now, Provider = "SMTP" };
        if (string.IsNullOrWhiteSpace(cfg.Host))
        {
            if (!options.AllowSimulation) return null;
            row.Provider = "Simülasyon";
            row.Status = MessageStatus.Simulated;
        }
        else
        {
            try
            {
                var msg = new MimeMessage();
                msg.From.Add(new MailboxAddress(cfg.FromName ?? "", cfg.FromEmail ?? cfg.User ?? ""));
                msg.To.Add(MailboxAddress.Parse(mail.To));
                msg.Subject = mail.Subject;
                var body = new BodyBuilder { TextBody = mail.Body };
                if (mail.Attachment is { } bytes) body.Attachments.Add(mail.AttachmentName ?? "ek.pdf", bytes, ContentType.Parse("application/pdf"));
                msg.Body = body.ToMessageBody();
                using var client = new SmtpClient();
                await client.ConnectAsync(cfg.Host, cfg.Port, cfg.Port == 465 ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTls, ct);
                if (!string.IsNullOrEmpty(cfg.User)) await client.AuthenticateAsync(cfg.User, cfg.Password ?? "", ct);
                await client.SendAsync(new MailKit.SendRequest(msg), ct);
                await client.DisconnectAsync(true, ct);
                row.Status = MessageStatus.Sent;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                row.Status = MessageStatus.Failed;
                row.Error = Trim("E-posta hatası: " + ex.Message);
                log.LogWarning(ex, "E-posta gönderilemedi");
            }
        }
        db.MessageLogs.Add(row);
        await db.SaveChangesAsync(ct);
        return row;
    }

    private DateTime Now => time.GetUtcNow().UtcDateTime;
    private static bool Has(params string?[] v) => v.All(x => !string.IsNullOrWhiteSpace(x));
    private static string Trim(string s) => s.Length > 400 ? s[..400] : s;

    /// <summary>Netgsm REST v2. iysfilter "0": bilgilendirme (ticari olmayan) mesaj.</summary>
    private async Task<(bool, string?, string?)> NetgsmAsync(OutgoingSms m, SmsSettings s, CancellationToken ct)
    {
        using var req = new HttpRequestMessage(HttpMethod.Post, "https://api.netgsm.com.tr/sms/rest/v2/send")
        {
            Content = JsonContent.Create(new { msgheader = s.Header, encoding = "TR", iysfilter = "0", messages = new[] { new { msg = m.Body, no = m.To } } }),
        };
        req.Headers.Authorization = new AuthenticationHeaderValue("Basic", Convert.ToBase64String(Encoding.UTF8.GetBytes($"{s.User}:{s.Password}")));
        try
        {
            using var res = await http.CreateClient("sms").SendAsync(req, ct);
            var body = await res.Content.ReadAsStringAsync(ct);
            var json = Parse(body);
            var code = json?["code"]?.ToString();
            return res.IsSuccessStatusCode && code == "00"
                ? (true, json?["jobid"]?.ToString(), null)
                : (false, null, Trim($"Netgsm {code ?? ((int)res.StatusCode).ToString()}: {json?["description"]?.ToString() ?? body}"));
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            return (false, null, Trim("Netgsm bağlantı hatası: " + ex.Message));
        }
    }

    /// <summary>İleti Merkezi JSON API. hash = HMAC-SHA256(apiKey, apiSecret).</summary>
    private async Task<(bool, string?, string?)> IletiMerkeziAsync(OutgoingSms m, SmsSettings s, CancellationToken ct)
    {
        var hash = Convert.ToHexStringLower(HMACSHA256.HashData(Encoding.UTF8.GetBytes(s.ApiSecret!), Encoding.UTF8.GetBytes(s.ApiKey!)));
        var payload = new
        {
            request = new
            {
                authentication = new { key = s.ApiKey, hash },
                order = new { sender = s.Header, sendDateTime = Array.Empty<string>(), iys = "0", message = new { text = m.Body, receipents = new { number = new[] { m.To } } } },
            },
        };
        try
        {
            using var res = await http.CreateClient("sms").PostAsJsonAsync("https://api.iletimerkezi.com/v1/send-sms/json", payload, ct);
            var body = await res.Content.ReadAsStringAsync(ct);
            var json = Parse(body);
            var code = json?["response"]?["status"]?["code"]?.ToString();
            return code == "200"
                ? (true, json?["response"]?["order"]?["id"]?.ToString(), null)
                : (false, null, Trim($"İleti Merkezi {code}: {json?["response"]?["status"]?["message"]?.ToString() ?? body}"));
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            return (false, null, Trim("İleti Merkezi bağlantı hatası: " + ex.Message));
        }
    }

    private static JsonNode? Parse(string body)
    {
        try { return JsonNode.Parse(body); }
        catch (System.Text.Json.JsonException) { return null; }
    }
}
