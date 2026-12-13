using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.Tests;

/// <summary>
/// FIN-02: a blank optional secret on edit keeps the stored value. An explicit clear removes it.
/// </summary>
public class GatewaySecretEditTests
{
    private static ProviderDescriptor Descriptor() => new(
        "Test.Gateway",
        "Test gateway",
        ["IRR"],
        [
            new ProviderParameterDescriptor("MerchantId", "Merchant ID", GatewayParameterType.Text),
            new ProviderParameterDescriptor(
                "AuthorizationToken",
                "Refund authorization token",
                GatewayParameterType.Secret,
                IsRequired: false,
                IsSecret: true),
            new ProviderParameterDescriptor(
                "ApiKey",
                "API key",
                GatewayParameterType.Secret,
                IsRequired: true,
                IsSecret: true),
            new ProviderParameterDescriptor(
                "Description",
                "Description",
                GatewayParameterType.Text,
                IsRequired: false)
        ]);

    [Fact]
    public void Merge_BlankStoredSecret_KeepsStoredValue()
    {
        var result = GatewayParameterEditor.Merge(
            Descriptor(),
            new Dictionary<string, string?> { ["AuthorizationToken"] = "   " },
            new Dictionary<string, string> { ["AuthorizationToken"] = "stored-token" },
            new Dictionary<string, string> { ["AuthorizationToken"] = "cipher" });

        result["AuthorizationToken"].ShouldBe("stored-token");
    }

    [Fact]
    public void Merge_MaskedSecret_KeepsStoredValue()
    {
        var result = GatewayParameterEditor.Merge(
            Descriptor(),
            new Dictionary<string, string?> { ["AuthorizationToken"] = GatewayMapping.MaskedSecret },
            new Dictionary<string, string> { ["AuthorizationToken"] = "stored-token" },
            new Dictionary<string, string> { ["AuthorizationToken"] = "cipher" });

        result["AuthorizationToken"].ShouldBe("stored-token");
    }

    [Fact]
    public void Merge_NewSecret_Replaces()
    {
        var result = GatewayParameterEditor.Merge(
            Descriptor(),
            new Dictionary<string, string?> { ["AuthorizationToken"] = "new-token" },
            new Dictionary<string, string> { ["AuthorizationToken"] = "stored-token" },
            new Dictionary<string, string> { ["AuthorizationToken"] = "cipher" });

        result["AuthorizationToken"].ShouldBe("new-token");
    }

    [Fact]
    public void Merge_BlankNonSecret_Dropped()
    {
        var result = GatewayParameterEditor.Merge(
            Descriptor(),
            new Dictionary<string, string?>
            {
                ["MerchantId"] = "merchant",
                ["Description"] = "  "
            },
            new Dictionary<string, string> { ["Description"] = "old description" },
            existingCiphertext: null);

        result.ContainsKey("Description").ShouldBeFalse();
        result["MerchantId"].ShouldBe("merchant");
    }

    [Fact]
    public void Merge_ExplicitClear_RemovesStoredSecret()
    {
        var result = GatewayParameterEditor.Merge(
            Descriptor(),
            new Dictionary<string, string?> { ["AuthorizationToken"] = "   " },
            new Dictionary<string, string> { ["AuthorizationToken"] = "stored-token" },
            new Dictionary<string, string> { ["AuthorizationToken"] = "cipher" },
            clearedParameterNames: ["AuthorizationToken"]);

        result.ContainsKey("AuthorizationToken").ShouldBeFalse();
    }
}
