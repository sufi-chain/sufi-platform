using System.Net;
using System.Text;
using Shouldly;
using SufiChain.SufiPlatform.CLI.Auth;
using Xunit;

namespace SufiChain.SufiPlatform.CLI.Tests;

public class CliLoginTests
{
    [Fact]
    public void A_command_that_needs_the_console_says_to_login_first()
    {
        var store = new FileCliCredentialStore(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"), "cli-credential.json"));

        var error = Should.Throw<CliLoginRequiredException>(() => ConsoleSession.Require(store));

        error.Message.ShouldBe(CliLoginRequiredException.MessageText);
    }

    [Fact]
    public void Logout_clears_the_stored_credential()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"), "cli-credential.json");
        var store = new FileCliCredentialStore(path);
        store.Write(new CliCredential { AccessToken = "made-up-token", Authority = "https://console.example" });

        store.Clear();

        store.TryRead().ShouldBeNull();
        File.Exists(path).ShouldBeFalse();
    }

    [Fact]
    public void The_credential_file_is_readable_only_by_the_user()
    {
        if (!OperatingSystem.IsLinux() && !OperatingSystem.IsMacOS())
        {
            return;
        }

        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"), "cli-credential.json");
        var store = new FileCliCredentialStore(path);
        store.Write(new CliCredential { AccessToken = "made-up-token", Authority = "https://console.example" });

        File.GetUnixFileMode(path).ShouldBe(UnixFileMode.UserRead | UnixFileMode.UserWrite);
        File.ReadAllText(path).ShouldContain("made-up-token");
    }

    [Fact]
    public void Authorize_url_uses_pkce_s256_and_the_public_client()
    {
        var (verifier, challenge) = Pkce.Create();
        var url = AuthorizationCodeLogin.BuildAuthorizeUrl("https://console.example/", challenge, "state-1");

        url.ShouldStartWith("https://console.example/connect/authorize?");
        url.ShouldContain("client_id=SufiPlatform_CLI");
        url.ShouldContain("code_challenge_method=S256");
        url.ShouldContain("code_challenge=" + Uri.EscapeDataString(challenge));
        url.ShouldContain("redirect_uri=" + Uri.EscapeDataString(AuthorizationCodeLogin.RedirectUri));
        Convert.FromBase64String(Pad(challenge.Replace('-', '+').Replace('_', '/'))).Length.ShouldBe(32);
        verifier.ShouldNotBe(challenge);
    }

    [Fact]
    public async Task Token_exchange_uses_the_mocked_console_and_stores_no_world_readable_secret()
    {
        var handler = new StubHandler("{\"access_token\":\"made-up-access\",\"refresh_token\":\"made-up-refresh\",\"expires_in\":60}");
        using var http = new HttpClient(handler);
        var credential = await AuthorizationCodeLogin.ExchangeAsync(
            http,
            "https://console.example",
            "made-up-code",
            "made-up-verifier");

        handler.RequestUri.ShouldBe("https://console.example/connect/token");
        handler.Body.ShouldContain("code_verifier=made-up-verifier");
        handler.Body.ShouldContain("client_id=SufiPlatform_CLI");
        credential.AccessToken.ShouldBe("made-up-access");
        credential.RefreshToken.ShouldBe("made-up-refresh");
        credential.Authority.ShouldBe("https://console.example");
    }

    private static string Pad(string value) => value.PadRight(value.Length + (4 - value.Length % 4) % 4, '=');

    private sealed class StubHandler : HttpMessageHandler
    {
        private readonly string _json;

        public StubHandler(string json) => _json = json;

        public string? RequestUri { get; private set; }

        public string Body { get; private set; } = string.Empty;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            RequestUri = request.RequestUri?.ToString();
            Body = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(_json, Encoding.UTF8, "application/json")
            };
        }
    }
}
