using Shouldly;
using SufiChain.SufiPlatform.AspNetCore.Authentication.Server;
using Xunit;

namespace SufiChain.SufiPlatform.Account;

public class OidcAuthorizeReturnTests
{
    [Fact]
    public void Authorize_return_is_kept_when_it_is_a_local_connect_path()
    {
        var url = "/connect/authorize?client_id=SufiPlatform_SufiApp&redirect_uri=sufichain-sufiapp://callback/";
        OidcAuthorizeReturn.TryRead(url, out var path).ShouldBeTrue();
        path.ShouldBe(url);
    }

    [Fact]
    public void Encoded_authorize_return_is_decoded()
    {
        var encoded = Uri.EscapeDataString("/connect/authorize?redirect_uri=sufichain-sufiapp://callback/");
        OidcAuthorizeReturn.TryRead(encoded, out var path).ShouldBeTrue();
        path.ShouldStartWith("/connect/authorize");
    }

    [Theory]
    [InlineData("/panel/dashboard")]
    [InlineData("https://evil.example/connect/authorize")]
    [InlineData("/connect/authorize.evil")]
    [InlineData("/connect/authorize/../panel/dashboard")]
    [InlineData("/connect/authorizex")]
    [InlineData(null)]
    public void Other_return_urls_are_not_an_authorize_callback(string? url)
    {
        OidcAuthorizeReturn.TryRead(url, out _).ShouldBeFalse();
    }
}
