using SufiChain.SufiPlatform.SufiCom.Connections;
using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCom;

public class TelegramBotConnectionTests
{
    [Fact]
    public void Secrets_round_trip_and_the_row_keeps_only_ciphertext()
    {
        var packed = TelegramBotSecrets.Pack("123:SECRET", "webhook-secret");
        TelegramBotSecrets.TryUnpack(packed, out var token, out var secret).ShouldBeTrue();
        token.ShouldBe("123:SECRET");
        secret.ShouldBe("webhook-secret");
        TelegramBotSecrets.FixedEquals(secret, "webhook-secret").ShouldBeTrue();
        TelegramBotSecrets.FixedEquals(secret, "other").ShouldBeFalse();
        TelegramBotSecrets.FixedEquals("short", "longer-value").ShouldBeFalse();

        var connection = new TelegramBotConnection(Guid.NewGuid(), Guid.NewGuid(), "Support bot", "cipher-text");
        connection.EncryptedSecrets.ShouldBe("cipher-text");
        connection.EncryptedSecrets.ShouldNotContain("SECRET");
        connection.IsEnabled.ShouldBeFalse();
        connection.SetBotUsername("@SupportBot");
        connection.BotUsername.ShouldBe("SupportBot");
    }
}
