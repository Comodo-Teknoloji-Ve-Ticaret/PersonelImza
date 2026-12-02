using System.Formats.Asn1;
using System.Security.Cryptography;
using System.Security.Cryptography.Pkcs;
using System.Security.Cryptography.X509Certificates;
using Microsoft.Extensions.Logging;
using PersonelImza.Application;
using PersonelImza.Domain;

namespace PersonelImza.Infrastructure.Signing;

public class ESignOptions
{
    /// <summary>Nitelikli elektronik sertifika (NES) politika kimlikleri. BTK NES politikası: 2.16.792.1.61.0.1.5070.1.1</summary>
    public string[] QualifiedPolicyOids { get; set; } = ["2.16.792.1.61.0.1.5070.1.1"];
    /// <summary>Doluysa sertifika zinciri bu klasördeki kök sertifikalara (ESHS kökleri, .crt/.cer) göre doğrulanır ve iptal kontrolü yapılır.</summary>
    public string? TrustedRootsPath { get; set; }
}

/// <summary>CAdES / CMS ayrık imza doğrulama (System.Security.Cryptography.Pkcs).</summary>
public class ESignatureService(ESignOptions options, TimeProvider time, ILogger<ESignatureService> log) : IESignatureService
{
    public ESignVerification Verify(byte[] cms, byte[] content, string? expectedNationalId, bool requireQualified)
    {
        try
        {
            var signed = new SignedCms(new ContentInfo(content), detached: true);
            signed.Decode(cms);
            if (signed.SignerInfos.Count != 1) return Fail("İmzada tek bir imzacı olmalı.");
            // İmza matematiği ve içerik eşleşmesi: içerik farklıysa burada hata verir.
            signed.CheckSignature(verifySignatureOnly: true);
            var cert = signed.SignerInfos[0].Certificate;
            if (cert is null) return Fail("İmzada sertifika bulunamadı.");

            var now = time.GetUtcNow().UtcDateTime;
            if (cert.NotBefore.ToUniversalTime() > now || cert.NotAfter.ToUniversalTime() < now) return Fail("Sertifikanın geçerlilik süresi dışında.");

            var qualified = IsQualified(cert);
            if (requireQualified && !qualified) return Fail("Sertifika nitelikli elektronik sertifika (NES) değil.");

            if (requireQualified && !string.IsNullOrEmpty(options.TrustedRootsPath))
            {
                var chainError = ValidateChain(cert, signed.Certificates);
                if (chainError is not null) return Fail(chainError);
            }

            var nid = NationalIdFrom(cert);
            if (expectedNationalId is not null && nid != expectedNationalId) return Fail("Sertifikadaki T.C. kimlik numarası imzacıyla eşleşmiyor.");

            return new ESignVerification(true, null, new CertificateInfo(cert.Subject, cert.SerialNumber, cert.Issuer, cert.NotAfter.ToUniversalTime(), nid, qualified));
        }
        catch (CryptographicException ex)
        {
            log.LogInformation("E-imza doğrulanamadı: {Message}", ex.Message);
            return Fail("İmza geçersiz veya belge içeriğiyle eşleşmiyor.");
        }
    }

    public byte[] SimulateSign(byte[] content, string signerName, string? nationalId)
    {
        using var rsa = RSA.Create(2048);
        var name = $"CN={Escape(signerName)}, O=Simülasyon - hukuki geçerliliği yoktur";
        if (nationalId is { Length: 11 }) name += $", SERIALNUMBER={nationalId}";
        var req = new CertificateRequest(name, rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        var now = time.GetUtcNow();
        using var cert = req.CreateSelfSigned(now.AddMinutes(-5), now.AddDays(1));
        var signed = new SignedCms(new ContentInfo(content), detached: true);
        var signer = new CmsSigner(SubjectIdentifierType.IssuerAndSerialNumber, cert) { IncludeOption = X509IncludeOption.EndCertOnly, DigestAlgorithm = new Oid("2.16.840.1.101.3.4.2.1") };
        signer.SignedAttributes.Add(new Pkcs9SigningTime(now.UtcDateTime));
        signed.ComputeSignature(signer);
        return signed.Encode();
    }

    private bool IsQualified(X509Certificate2 cert)
    {
        var ext = cert.Extensions["2.5.29.32"];
        if (ext is null) return false;
        try
        {
            var reader = new AsnReader(ext.RawData, AsnEncodingRules.DER);
            var seq = reader.ReadSequence();
            while (seq.HasData)
            {
                var info = seq.ReadSequence();
                var oid = info.ReadObjectIdentifier();
                if (options.QualifiedPolicyOids.Contains(oid)) return true;
            }
        }
        catch (AsnContentException) { return false; }
        return false;
    }

    private string? ValidateChain(X509Certificate2 cert, X509Certificate2Collection extra)
    {
        using var chain = new X509Chain();
        chain.ChainPolicy.TrustMode = X509ChainTrustMode.CustomRootTrust;
        foreach (var f in Directory.EnumerateFiles(options.TrustedRootsPath!).Where(f => f.EndsWith(".crt") || f.EndsWith(".cer")))
            chain.ChainPolicy.CustomTrustStore.Add(X509CertificateLoader.LoadCertificateFromFile(f));
        chain.ChainPolicy.ExtraStore.AddRange(extra);
        chain.ChainPolicy.RevocationMode = X509RevocationMode.Online;
        chain.ChainPolicy.RevocationFlag = X509RevocationFlag.EntireChain;
        chain.ChainPolicy.UrlRetrievalTimeout = TimeSpan.FromSeconds(15);
        return chain.Build(cert) ? null : "Sertifika zinciri doğrulanamadı: " + string.Join(", ", chain.ChainStatus.Select(s => s.StatusInformation.Trim()));
    }

    /// <summary>Türk nitelikli sertifikalarında T.C. kimlik no, konu alanındaki SERIALNUMBER (2.5.4.5) özelliğindedir.</summary>
    public static string? NationalIdFrom(X509Certificate2 cert)
    {
        foreach (var rdn in cert.SubjectName.EnumerateRelativeDistinguishedNames())
        {
            if (rdn.GetSingleElementType().Value != "2.5.4.5") continue;
            var digits = new string((rdn.GetSingleElementValue() ?? "").Where(char.IsAsciiDigit).ToArray());
            if (digits.Length >= 11) return digits[^11..];
        }
        return null;
    }

    private static string Escape(string s) => s.Replace(",", " ").Replace("=", " ").Replace("+", " ").Replace("\"", "");
    private static ESignVerification Fail(string error) => new(false, error, null);
}

/// <summary>
/// Geliştirme ve demo için mobil imza simülasyonu: istekten birkaç saniye sonra "imzalandı" döner.
/// Üretilen imza geçici bir öz-imzalı sertifikayla atılır ve delil kaydında "Simülasyon" olarak işaretlenir; hukuki geçerliliği yoktur.
/// </summary>
public class SimulatedMobileSignatureProvider(IESignatureService esign, TimeProvider time) : IMobileSignatureProvider
{
    public const int DelaySeconds = 3;
    public string Name => "Simülasyon";
    public bool IsSimulation => true;

    public Task<MobileSignStart> StartAsync(MobileSignInput input, CancellationToken ct) =>
        Task.FromResult(new MobileSignStart(true, $"SIM-{time.GetUtcNow().ToUnixTimeMilliseconds()}-{Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(6))}", null));

    public Task<SignedResult> PollAsync(string transactionId, byte[] dataToSign, CancellationToken ct)
    {
        var parts = transactionId.Split('-');
        if (parts.Length != 3 || !long.TryParse(parts[1], out var started)) return Task.FromResult(new SignedResult(SignatureRequestStatus.Failed, null, null, "Geçersiz işlem."));
        if (time.GetUtcNow().ToUnixTimeMilliseconds() - started < DelaySeconds * 1000) return Task.FromResult(new SignedResult(SignatureRequestStatus.Pending, null, null, null));
        var cms = esign.SimulateSign(dataToSign, "Mobil imza simülasyonu", null);
        return Task.FromResult(new SignedResult(SignatureRequestStatus.Signed, Convert.ToBase64String(cms), null, null));
    }
}

/// <summary>
/// Ayarlardaki mobil imza sağlayıcısını seçer. Gerçek sağlayıcı (operatör MSSP'si veya aracı firma) sözleşmesi yapıldığında
/// IMobileSignatureProvider uygulanıp burada adıyla eşlenir. Ayrıntı: docs/e-imza-sureci.md
/// </summary>
public class MobileSignatureGateway(ISettingsStore settings, SigningOptions options, SimulatedMobileSignatureProvider simulated,
    IEnumerable<IMobileSignatureProvider> providers, ILogger<MobileSignatureGateway> log) : IMobileSignatureGateway
{
    public async Task<IMobileSignatureProvider?> ResolveAsync(CancellationToken ct)
    {
        var name = (await settings.LoadAsync(ct)).MobileSign.Provider;
        if (name is "" or "None") return options.AllowSimulation ? simulated : null;
        var p = providers.FirstOrDefault(x => !x.IsSimulation && string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase));
        if (p is null) log.LogWarning("Mobil imza sağlayıcısı '{Name}' tanımlı değil.", name);
        return p;
    }
}
