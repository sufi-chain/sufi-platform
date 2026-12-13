using Microsoft.Extensions.Options;
using Shouldly;
using SufiChain.SufiPlatform.SufiCom.Channels.Email.Settings;
using Volo.Abp.Security.Encryption;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCom.Channels.Email;

/// <summary>Regression tests for sufi-chain#458 (inbound/SMTP password encrypted twice).</summary>
public class EmailPasswordStorageTests
{
    private static readonly StringEncryptionService Encryption = new(Options.Create(new AbpStringEncryptionOptions()));

    private static string? Decrypt(string cipher) => Encryption.Decrypt(cipher);

    // Mirrors an isEncrypted setting: SettingManager encrypts once on save, SettingProvider decrypts once on read.
    private static string? SaveThenRead(string password)
    {
        var stored = Encryption.Encrypt(password);
        var read = Encryption.Decrypt(stored);
        return LegacyDoubleEncryptedSecret.Unwrap(read, Decrypt);
    }

    [Theory]
    [InlineData("S3cret!pass")]
    [InlineData("پسورد-فارسی-۱۲۳")]
    [InlineData("QWxhZGRpbjpvcGVuIHNlc2FtZQ==")]
    [InlineData("AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA=")]
    public void Save_then_read_returns_the_original_password_once_decrypted(string password)
    {
        SaveThenRead(password).ShouldBe(password);
    }

    [Fact]
    public void Legacy_double_encrypted_value_is_unwrapped_without_reentry()
    {
        const string password = "no-reply-mailbox-pass";
        var legacyStored = Encryption.Encrypt(Encryption.Encrypt(password)!);
        var readOnce = Encryption.Decrypt(legacyStored);

        readOnce.ShouldNotBe(password);
        LegacyDoubleEncryptedSecret.Unwrap(readOnce, Decrypt).ShouldBe(password);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("short")]
    public void Empty_or_plain_values_pass_through(string? value)
    {
        LegacyDoubleEncryptedSecret.Unwrap(value, Decrypt).ShouldBe(value);
    }

    [Fact]
    public void App_service_no_longer_adds_a_second_encryption_layer()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "modules")))
        {
            dir = dir.Parent;
        }

        dir.ShouldNotBeNull();
        var source = File.ReadAllText(Path.Combine(dir!.FullName, "modules", "suficom", "src",
            "SufiChain.SufiPlatform.SufiCom.Application", "Configuration", "EmailChannelConfigurationAppService.cs"));
        source.ShouldNotContain("PrepareSensitiveValueForStorage(input.InboundPassword)");
        source.ShouldNotContain("PrepareSensitiveValueForStorage(input.SmtpPassword)");
    }
}