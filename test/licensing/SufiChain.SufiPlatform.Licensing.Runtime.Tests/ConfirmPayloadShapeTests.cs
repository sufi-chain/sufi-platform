using System.Text.Json;
using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.Licensing;

public class ConfirmPayloadShapeTests
{
    [Fact]
    public void Daily_confirm_body_sends_only_license_install_and_version()
    {
        var body = LicenseHeartbeat.CreateBody("lic-1", "install-1", "1.2.3");
        var names = body.GetType().GetProperties().Select(property => property.Name).OrderBy(name => name, StringComparer.Ordinal).ToArray();

        names.ShouldBe(new[] { "InstanceId", "LicenseId", "PlatformVersion" });
        body.LicenseId.ShouldBe("lic-1");
        body.InstanceId.ShouldBe("install-1");
        body.PlatformVersion.ShouldBe("1.2.3");

        foreach (var options in new[]
        {
            new JsonSerializerOptions(),
            new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase }
        })
        {
            var json = JsonSerializer.Serialize(body, options);
            json.ShouldContain("lic-1");
            json.ShouldContain("install-1");
            json.ShouldContain("1.2.3");
            json.ShouldNotContain("UserCount");
            json.ShouldNotContain("userCount");
            json.ShouldNotContain("DatabaseBytes");
            json.ShouldNotContain("databaseBytes");
        }
    }

    [Fact]
    public void Older_confirm_payload_still_binds_usage_fields()
    {
        const string json = """
            {"licenseId":"lic-1","instanceId":"install-1","platformVersion":"1.0.0","userCount":9,"databaseBytes":128}
            """;

        var request = JsonSerializer.Deserialize<ConfirmLicenseRequest>(json, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });

        request.ShouldNotBeNull();
        request.LicenseId.ShouldBe("lic-1");
        request.InstanceId.ShouldBe("install-1");
        request.PlatformVersion.ShouldBe("1.0.0");
        request.UserCount.ShouldBe(9);
        request.DatabaseBytes.ShouldBe(128);
    }

    [Fact]
    public void Minimal_confirm_payload_binds_without_usage_fields()
    {
        const string json = """{"licenseId":"lic-1","instanceId":"install-1","platformVersion":"1.2.3"}""";

        var request = JsonSerializer.Deserialize<ConfirmLicenseRequest>(json, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });

        request.ShouldNotBeNull();
        request.LicenseId.ShouldBe("lic-1");
        request.UserCount.ShouldBe(0);
        request.DatabaseBytes.ShouldBe(0);
    }
}
