using System.IO.Compression;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Mvc.Testing;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace PersonelImza.Tests;

/// <summary>Şirketin kendi PDF'iyle belge ve ıslak imza fotoğrafı akışı.</summary>
public class PdfTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private HttpClient Client() => factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true, BaseAddress = new Uri("https://localhost") });

    private async Task<HttpClient> OwnerAsync()
    {
        var c = Client();
        var res = await c.PostAsJsonAsync("/api/auth/login", new { userName = "ik@ornek.test", password = "Demo2026!guvenli" });
        var body = await res.Content.ReadFromJsonAsync<JsonObject>();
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

    private static byte[] SamplePdf(int pages)
    {
        QuestPDF.Settings.License = LicenseType.Community;
        return Document.Create(d =>
        {
            for (var i = 1; i <= pages; i++)
            {
                var n = i;
                d.Page(p => { p.Size(PageSizes.A4); p.Margin(40); p.Content().Text($"Şirket işe giriş evrakı, sayfa {n}. İşçi bu sayfayı okuyup onaylar."); });
            }
        }).GeneratePdf();
    }

    /// <summary>Sıkıştırmasız (büyük) geçerli PNG: boyut sınırını ve fotoğraf işlemeyi gerçekçi dener.</summary>
    private static byte[] LargePng(int w, int h)
    {
        var raw = new byte[(w * 3 + 1) * h];
        new Random(7).NextBytes(raw);
        for (var y = 0; y < h; y++) raw[y * (w * 3 + 1)] = 0; // filtre baytı
        using var z = new MemoryStream();
        using (var zs = new ZLibStream(z, CompressionLevel.NoCompression, true)) zs.Write(raw);
        using var png = new MemoryStream();
        png.Write([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]);
        void Chunk(string type, byte[] data)
        {
            var t = Encoding.ASCII.GetBytes(type);
            png.Write(BitConverter.GetBytes(System.Buffers.Binary.BinaryPrimitives.ReverseEndianness(data.Length)));
            png.Write(t);
            png.Write(data);
            png.Write(BitConverter.GetBytes(System.Buffers.Binary.BinaryPrimitives.ReverseEndianness(Crc(t.Concat(data).ToArray()))));
        }
        var ihdr = new byte[13];
        System.Buffers.Binary.BinaryPrimitives.WriteInt32BigEndian(ihdr, w);
        System.Buffers.Binary.BinaryPrimitives.WriteInt32BigEndian(ihdr.AsSpan(4), h);
        ihdr[8] = 8; ihdr[9] = 2;
        Chunk("IHDR", ihdr);
        Chunk("IDAT", z.ToArray());
        Chunk("IEND", []);
        return png.ToArray();
    }

    private static uint Crc(byte[] data)
    {
        var crc = 0xFFFFFFFFu;
        foreach (var b in data)
        {
            crc ^= b;
            for (var k = 0; k < 8; k++) crc = (crc & 1) != 0 ? 0xEDB88320u ^ (crc >> 1) : crc >> 1;
        }
        return ~crc;
    }

    [Fact]
    public async Task Company_pdf_is_stamped_per_employee_signed_and_wet_photos_complete_the_dossier()
    {
        var owner = await OwnerAsync();

        // 1) Şirket kendi 3 sayfalık PDF'ini yükler (ıslak imzalı belge olarak)
        var form = new MultipartFormDataContent
        {
            { new StringContent("PDF-01"), "code" }, { new StringContent("Şirketimizin işe giriş evrakı"), "title" },
            { new StringContent("WetSignature"), "method" }, { new ByteArrayContent(SamplePdf(3)) { Headers = { ContentType = new("application/pdf") } }, "file", "ise-giris.pdf" },
        };
        var tpl = await Ok(await owner.PostAsync("/api/templates/pdf", form));
        Assert.Equal("Pdf", S(tpl["source"]));
        Assert.Equal(3, tpl["pageCount"]!.GetValue<int>());
        var tplId = S(tpl["id"]);

        // Bozuk dosya reddedilir
        var bad = new MultipartFormDataContent { { new StringContent("PDF-02"), "code" }, { new StringContent("Bozuk"), "title" }, { new ByteArrayContent("%PDF-çöp"u8.ToArray()), "file", "x.pdf" } };
        Assert.Equal(HttpStatusCode.BadRequest, (await owner.PostAsync("/api/templates/pdf", bad)).StatusCode);

        // Önizleme: örnek personel bilgileri basılmış PDF
        var preview = await owner.GetAsync($"/api/templates/{tplId}/file?preview=true");
        Assert.Equal("application/pdf", preview.Content.Headers.ContentType?.MediaType);

        // 2) Yalnız bu belgeden oluşan set ve personel
        var pkg = await Ok(await owner.PostAsJsonAsync("/api/packages", new { name = "PDF seti", isActive = true, isDefault = false, templateIds = new[] { tplId } }));
        var emp = await Ok(await owner.PostAsJsonAsync("/api/employees", new { firstName = "Pelin", lastName = "Pdf", nationalId = "10000000146", phone = "05329990011" }));
        var created = await Ok(await owner.PostAsJsonAsync("/api/processes", new { employeeId = S(emp["id"]), packageId = S(pkg["id"]), sendSms = true, sendEmail = false }));
        var pid = S(created["id"]);
        var token = S(created["link"]).Split('/').Last();

        // 3) Personel: giriş, PDF'i indirip görür, okuduğunu onaylar, son onay
        var c = Client();
        var otp = await Ok(await c.PostAsync($"/api/sign/{token}/otp", null));
        var session = await Ok(await c.PostAsJsonAsync($"/api/sign/{token}/verify", new { code = S(otp["devCode"]) }));
        c.DefaultRequestHeaders.Add("X-Sign-Session", S(session["sessionToken"]));
        var overview = await Ok(await c.GetAsync($"/api/sign/{token}/documents"));
        var doc = overview["documents"]![0]!;
        Assert.Equal("Pdf", S(doc["source"]));
        Assert.Null(doc["content"]);
        var personalPdf = await c.GetAsync($"/api/sign/{token}/documents/{S(doc["id"])}/file");
        var bytes = await personalPdf.Content.ReadAsByteArrayAsync();
        Assert.Equal("%PDF", Encoding.ASCII.GetString(bytes, 0, 4));
        if (Environment.GetEnvironmentVariable("PDF_OUT") is { Length: > 0 } outDir) await File.WriteAllBytesAsync(Path.Combine(outDir, "kisisel.pdf"), bytes);
        Assert.Equal(S(doc["contentHash"]), Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(bytes))); // imzalanan = gösterilen
        await Ok(await c.PostAsJsonAsync($"/api/sign/{token}/documents/{S(doc["id"])}/approve", new { readToEnd = true, readSeconds = 30 }));
        var fin = await Ok(await c.PostAsync($"/api/sign/{token}/complete/otp", null));
        await Ok(await c.PostAsJsonAsync($"/api/sign/{token}/complete", new { code = S(fin["devCode"]) }));

        // 4) İK ıslak imzalı kâğıdın fotoğraflarını yükler (biri 2 MB üstü)
        var detail = await Ok(await owner.GetAsync($"/api/processes/{pid}"));
        Assert.Equal("AwaitingEmployer", S(detail["status"]));
        var docId = S(detail["documents"]![0]!["id"]);
        var noPhoto = new MultipartFormDataContent { { new StringContent("not"), "note" } };
        Assert.Equal(HttpStatusCode.BadRequest, (await owner.PostAsync($"/api/processes/{pid}/documents/{docId}/wet", noPhoto)).StatusCode);
        var notImage = new MultipartFormDataContent { { new ByteArrayContent("merhaba"u8.ToArray()), "files", "a.jpg" } };
        Assert.Equal(HttpStatusCode.BadRequest, (await owner.PostAsync($"/api/processes/{pid}/documents/{docId}/wet", notImage)).StatusCode);

        var big = LargePng(1000, 800);
        Assert.True(big.Length > 2 * 1024 * 1024);
        var photos = new MultipartFormDataContent
        {
            { new StringContent("Kâğıt nüsha özlük dosyasında."), "note" },
            { new ByteArrayContent(big) { Headers = { ContentType = new("image/png") } }, "files", "sayfa1.png" },
            { new ByteArrayContent(LargePng(60, 80)) { Headers = { ContentType = new("image/png") } }, "files", "sayfa2.png" },
        };
        var done = await Ok(await owner.PostAsync($"/api/processes/{pid}/documents/{docId}/wet", photos));
        Assert.Equal("Completed", S(done["status"]));
        var files = done["documents"]![0]!["files"]!.AsArray();
        Assert.Equal(2, files.Count(f => S(f!["kind"]) == "WetPhoto"));
        Assert.Single(files, f => S(f!["kind"]) == "WetScanPdf");
        Assert.Single(files, f => S(f!["kind"]) == "DocumentPdf");

        // Fotoğraf olduğu gibi geri alınır
        var photoId = S(files.First(f => S(f!["kind"]) == "WetPhoto" && f["size"]!.GetValue<int>() == big.Length)!["id"]);
        Assert.Equal(big, await owner.GetByteArrayAsync($"/api/processes/{pid}/files/{photoId}"));

        // 5) Onaylı dosya: tutanak + kimlik sayfası + şirket PDF'i (3) + 2 fotoğraf sayfası
        var dossier = await owner.GetByteArrayAsync($"/api/processes/{pid}/pdf");
        using var ms = new MemoryStream(dossier);
        using var pdfDoc = PdfSharp.Pdf.IO.PdfReader.Open(ms, PdfSharp.Pdf.IO.PdfDocumentOpenMode.Import);
        Assert.Equal(1 + 1 + 3 + 2, pdfDoc.PageCount);
    }
}
