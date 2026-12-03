using System.Security.Cryptography;
using Microsoft.Extensions.Options;
using Shouldly;
using Volo.Abp;
using Xunit;

namespace SufiChain.SufiPlatform.Licensing;

public class OfflineLicenseFileTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "sufi-offline-license-" + Guid.NewGuid().ToString("N"));
    private readonly RSA _signingKey = RSA.Create(2048);
    private readonly LicenseTokenService _tokens = new();

    public void Dispose()
    {
        _signingKey.Dispose();
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    [Fact]
    public void Valid_file_accepts_signature_claims_and_the_offline_flag()
    {
        var inspection = Inspect(Sign(new LicenseEntitlement
        {
            LicenseId = "lic-valid",
            Tier = LicenseTiers.Commercial,
            Products = new[] { LicenseProducts.SufiCom },
            MaxUsers = 100,
            MaxDatabaseBytes = 100L * 1000 * 1000 * 1000,
            Offline = true,
            ExpiresAt = DateTimeOffset.UtcNow.AddDays(30)
        }));

        inspection.Status.ShouldBe(OfflineLicenseFileStatus.Valid);
        inspection.Entitlement.ShouldNotBeNull();
        inspection.Entitlement.LicenseId.ShouldBe("lic-valid");
        inspection.Entitlement.Offline.ShouldBeTrue();
        inspection.Entitlement.MaxUsers.ShouldBe(100);
        inspection.Entitlement.SignatureValid.ShouldBeTrue();
        inspection.IsUnlimited.ShouldBeFalse();
    }

    [Fact]
    public void Tampered_file_is_rejected()
    {
        var file = OfflineLicenseFile.Serialize(Sign(OfflineEntitlement()));
        var token = file.Replace("Token\":\"", "Token\":\"x", StringComparison.Ordinal);

        var inspection = OfflineLicenseFile.Inspect(token, PublicKey(), DateTimeOffset.UtcNow);

        inspection.Status.ShouldBe(OfflineLicenseFileStatus.Tampered);
        inspection.ErrorCode.ShouldBe(LicenseErrorCodes.OfflineFileTampered);
    }

    [Fact]
    public void Expired_file_is_rejected()
    {
        var issuedAt = DateTimeOffset.UtcNow.AddDays(-10);
        var token = _tokens.Sign(new LicenseEntitlement
        {
            LicenseId = "lic-expired",
            Products = new[] { LicenseProducts.SufiCom },
            Offline = true,
            ExpiresAt = DateTimeOffset.UtcNow.AddDays(-2)
        }, _signingKey.ExportRSAPrivateKeyPem(), issuedAt);

        var inspection = Inspect(token);

        inspection.Status.ShouldBe(OfflineLicenseFileStatus.Expired);
        inspection.ErrorCode.ShouldBe(LicenseErrorCodes.OfflineFileExpired);
    }

    [Fact]
    public void Unlimited_file_accepts_missing_limits_and_expiry()
    {
        var inspection = Inspect(Sign(new LicenseEntitlement
        {
            LicenseId = "lic-unlimited",
            Tier = LicenseTiers.FreeSelfHosted,
            Products = new[] { LicenseProducts.SufiCom },
            Offline = true
        }));

        inspection.Status.ShouldBe(OfflineLicenseFileStatus.Valid);
        inspection.IsUnlimited.ShouldBeTrue();
        inspection.Entitlement!.MaxUsers.ShouldBeNull();
        inspection.Entitlement.MaxDatabaseBytes.ShouldBeNull();
        inspection.Entitlement.ExpiresAt.ShouldBeNull();
        inspection.Entitlement.Offline.ShouldBeTrue();
    }

    [Fact]
    public void Import_stores_a_valid_offline_file_and_rejects_a_tampered_one()
    {
        var gate = CreateGate();
        gate.Import(OfflineLicenseFile.Serialize(Sign(OfflineEntitlement())));

        var installed = gate.Read();
        installed.ShouldNotBeNull();
        var again = OfflineLicenseFile.Inspect(installed, PublicKey(), DateTimeOffset.UtcNow);
        again.Status.ShouldBe(OfflineLicenseFileStatus.Valid);
        again.Entitlement!.LicenseId.ShouldBe("lic-offline");

        var tampered = OfflineLicenseFile.Serialize(Sign(OfflineEntitlement()));
        var broken = tampered.Replace("Token\":\"", "Token\":\"x", StringComparison.Ordinal);
        var error = Should.Throw<BusinessException>(() => gate.Import(broken));
        error.Code.ShouldBe(LicenseErrorCodes.OfflineFileTampered);
        gate.Read().ShouldNotBeNull();
    }

    private OfflineLicenseInspection Inspect(string token) =>
        OfflineLicenseFile.Inspect(OfflineLicenseFile.Serialize(token), PublicKey(), DateTimeOffset.UtcNow);

    private string Sign(LicenseEntitlement entitlement) =>
        _tokens.Sign(entitlement, _signingKey.ExportRSAPrivateKeyPem());

    private string PublicKey() => _signingKey.ExportSubjectPublicKeyInfoPem();

    private LicenseGate CreateGate() => new(
        _tokens,
        new QuietReporter(),
        new NullLicenseIssuerHost(),
        Options.Create(new SufiLicensingOptions
        {
            LicensePath = Path.Combine(_directory, "ce-license.json"),
            PublicKeyPem = PublicKey()
        }));

    private static LicenseEntitlement OfflineEntitlement() => new()
    {
        LicenseId = "lic-offline",
        Products = new[] { LicenseProducts.SufiCom },
        MaxUsers = 100,
        MaxDatabaseBytes = 100L * 1000 * 1000 * 1000,
        Offline = true,
        ExpiresAt = DateTimeOffset.UtcNow.AddDays(30)
    };

    private sealed class QuietReporter : ILicenseHeartbeatReporter
    {
        public Task<LicenseHeartbeatSnapshot> CaptureAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(new LicenseHeartbeatSnapshot());
    }
}
