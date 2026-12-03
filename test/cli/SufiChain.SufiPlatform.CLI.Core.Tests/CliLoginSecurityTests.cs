using System.Net;
using System.Net.Sockets;
using System.Text;
using Shouldly;
using SufiChain.SufiPlatform.CLI.Auth;
using Xunit;

namespace SufiChain.SufiPlatform.CLI.Tests;

public class CliLoginSecurityTests
{
    [Fact]
    public void Authorize_request_omits_address_and_phone_scopes()
    {
        var scopes = AuthorizationCodeLogin.RequestedScopes.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        scopes.ShouldBe(new[] { "openid", "profile", "email", "roles", "SufiPlatform", "offline_access" }, ignoreOrder: true);
        scopes.ShouldNotContain("address");
        scopes.ShouldNotContain("phone");

        var url = AuthorizationCodeLogin.BuildAuthorizeUrl(
            "https://console.example",
            "challenge",
            "state-1");
        url.ShouldContain("scope=" + Uri.EscapeDataString(AuthorizationCodeLogin.RequestedScopes));
        url.ShouldNotContain("address");
        url.ShouldNotContain("phone");
    }

    [Theory]
    [InlineData("http://example.com")]
    [InlineData("http://console.sufichain.com")]
    [InlineData("http://127.0.0.1.example")]
    public void Http_authority_outside_loopback_is_rejected(string authority)
    {
        var error = Should.Throw<InvalidOperationException>(() =>
            AuthorizationCodeLogin.BuildAuthorizeUrl(authority, "challenge", "state-1"));
        error.Message.ShouldContain("localhost");
    }

    [Theory]
    [InlineData("http://127.0.0.1:44300")]
    [InlineData("http://localhost:44300")]
    [InlineData("http://[::1]:44300")]
    [InlineData("https://console.example")]
    public void Loopback_http_and_https_authorities_are_accepted(string authority)
    {
        var url = AuthorizationCodeLogin.BuildAuthorizeUrl(authority, "challenge", "state-1");
        url.ShouldStartWith(authority.TrimEnd('/') + "/connect/authorize?");
    }

    [Fact]
    public void Login_state_is_a_new_random_value_each_time()
    {
        var first = AuthorizationCodeLogin.CreateState();
        var second = AuthorizationCodeLogin.CreateState();
        first.Length.ShouldBeGreaterThan(20);
        second.ShouldNotBe(first);
        first.ShouldNotContain("=");
    }

    [Fact]
    public async Task Loopback_rejects_a_mismatched_state()
    {
        var port = FreePort();
        var redirect = $"http://127.0.0.1:{port}/signin-oidc";
        var wait = LoopbackCodeListener.WaitForCodeAsync("expected-state", redirect, TimeSpan.FromSeconds(5));
        using var client = new HttpClient();
        var response = await client.GetAsync(redirect + "/?code=made-up-code&state=other-state");

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var error = await Should.ThrowAsync<InvalidOperationException>(() => wait);
        error.Message.ShouldBe("The login response state did not match.");
    }

    [Fact]
    public async Task Loopback_returns_the_code_when_the_state_matches()
    {
        var port = FreePort();
        var redirect = $"http://127.0.0.1:{port}/signin-oidc";
        var wait = LoopbackCodeListener.WaitForCodeAsync("expected-state", redirect, TimeSpan.FromSeconds(5));
        using var client = new HttpClient();
        var response = await client.GetAsync(redirect + "/?code=made-up-code&state=expected-state");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await wait).ShouldBe("made-up-code");
    }

    [Fact]
    public async Task Loopback_times_out_with_a_clean_error()
    {
        var port = FreePort();
        var redirect = $"http://127.0.0.1:{port}/signin-oidc";
        var error = await Should.ThrowAsync<TimeoutException>(() =>
            LoopbackCodeListener.WaitForCodeAsync("expected-state", redirect, TimeSpan.FromMilliseconds(200)));

        error.Message.ShouldContain("No login response arrived");
    }

    [Fact]
    public async Task Refresh_stores_the_rotated_refresh_token_and_the_next_call_uses_it()
    {
        var path = TempCredentialPath();
        var store = new FileCliCredentialStore(path);
        store.Write(new CliCredential
        {
            AccessToken = "access-0",
            RefreshToken = "refresh-1",
            ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(-1),
            Authority = "https://console.example"
        });
        var handler = new RefreshHandler();
        using var http = new HttpClient(handler);

        var first = await ConsoleSession.RequireFreshAsync(store, http, TimeSpan.FromMinutes(5));
        var second = await ConsoleSession.RequireFreshAsync(store, http, TimeSpan.FromMinutes(5));

        first.AccessToken.ShouldBe("access-1");
        first.RefreshToken.ShouldBe("refresh-2");
        second.AccessToken.ShouldBe("access-2");
        second.RefreshToken.ShouldBe("refresh-3");
        handler.Bodies[0].ShouldContain("grant_type=refresh_token");
        handler.Bodies[0].ShouldContain("refresh_token=refresh-1");
        handler.Bodies[1].ShouldContain("refresh_token=refresh-2");
        handler.Bodies[1].ShouldNotContain("refresh_token=refresh-1");
        store.TryRead()!.RefreshToken.ShouldBe("refresh-3");
        handler.Bodies[0].ShouldContain("client_id=SufiPlatform_CLI");
        handler.Bodies[1].ShouldContain("client_id=SufiPlatform_CLI");
        handler.Uris.ShouldBe(new[]
        {
            "https://console.example/connect/token",
            "https://console.example/connect/token"
        });
    }

    [Fact]
    public async Task Logout_revokes_refresh_and_access_tokens_then_deletes_the_file()
    {
        var path = TempCredentialPath();
        var store = new FileCliCredentialStore(path);
        store.Write(new CliCredential
        {
            AccessToken = "made-up-access",
            RefreshToken = "made-up-refresh",
            ExpiresAt = DateTimeOffset.UtcNow.AddHours(1),
            Authority = "https://console.example"
        });
        var handler = new RecordingHandler(HttpStatusCode.OK, "{}");
        using var http = new HttpClient(handler);

        await AuthorizationCodeLogin.LogoutAsync(store, http);

        handler.Uris.ShouldBe(new[]
        {
            "https://console.example/connect/revocation",
            "https://console.example/connect/revocation"
        });
        handler.Bodies[0].ShouldContain("token=made-up-refresh");
        handler.Bodies[0].ShouldContain("token_type_hint=refresh_token");
        handler.Bodies[1].ShouldContain("token=made-up-access");
        handler.Bodies[1].ShouldContain("token_type_hint=access_token");
        handler.Bodies[0].ShouldContain("client_id=SufiPlatform_CLI");
        handler.Bodies[1].ShouldContain("client_id=SufiPlatform_CLI");
        store.TryRead().ShouldBeNull();
        File.Exists(path).ShouldBeFalse();
    }

    [Fact]
    public async Task Logout_keeps_the_file_when_revocation_fails()
    {
        var path = TempCredentialPath();
        var store = new FileCliCredentialStore(path);
        store.Write(new CliCredential
        {
            AccessToken = "made-up-access",
            RefreshToken = "made-up-refresh",
            Authority = "https://console.example"
        });
        using var http = new HttpClient(new RecordingHandler(HttpStatusCode.InternalServerError, "{}"));

        await Should.ThrowAsync<HttpRequestException>(() => AuthorizationCodeLogin.LogoutAsync(store, http));

        store.TryRead().ShouldNotBeNull();
    }

    [Fact]
    public void Protected_store_round_trips_and_hides_the_token()
    {
        var path = TempCredentialPath();
        var store = new FileCliCredentialStore(path, new PrefixProtector());
        store.Write(new CliCredential
        {
            AccessToken = "made-up-token",
            RefreshToken = "made-up-refresh",
            Authority = "https://console.example"
        });

        var stored = File.ReadAllBytes(path);
        Encoding.UTF8.GetString(stored).ShouldNotContain("made-up-token");
        var read = store.TryRead();
        read.ShouldNotBeNull();
        read!.AccessToken.ShouldBe("made-up-token");
        read.RefreshToken.ShouldBe("made-up-refresh");
        if (OperatingSystem.IsLinux() || OperatingSystem.IsMacOS())
        {
            File.GetUnixFileMode(path).ShouldBe(UnixFileMode.UserRead | UnixFileMode.UserWrite);
        }
    }

    [Fact]
    public void Plain_credential_file_is_rewritten_in_protected_form()
    {
        var path = TempCredentialPath();
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var plain = """{"AccessToken":"made-up-token","RefreshToken":"made-up-refresh","ExpiresAt":"2026-12-03T00:00:00+00:00","Authority":"https://console.example"}""";
        File.WriteAllText(path, plain);
        var store = new FileCliCredentialStore(path, new PrefixProtector());

        var read = store.TryRead();

        read.ShouldNotBeNull();
        read!.AccessToken.ShouldBe("made-up-token");
        Encoding.UTF8.GetString(File.ReadAllBytes(path)).ShouldNotContain("made-up-token");
        store.TryRead()!.RefreshToken.ShouldBe("made-up-refresh");
    }

    [Fact]
    public void Windows_protector_uses_dpapi_and_other_systems_keep_mode_0600()
    {
        var protector = FileCliCredentialStore.CreateDefaultProtector();
        if (OperatingSystem.IsWindows())
        {
            protector.ShouldBeOfType<DpapiCurrentUserCredentialProtector>();
            var payload = protector.Protect(Encoding.UTF8.GetBytes("made-up-token"));
            Encoding.UTF8.GetString(payload).ShouldNotContain("made-up-token");
            Encoding.UTF8.GetString(protector.Unprotect(payload)).ShouldBe("made-up-token");
            return;
        }

        protector.ShouldBeOfType<PlaintextCredentialProtector>();
    }

    private static string TempCredentialPath() =>
        Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"), "cli-credential.json");

    private static int FreePort()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        return port;
    }

    private sealed class PrefixProtector : ICliCredentialProtector
    {
        private static readonly byte[] Prefix = "ENC1"u8.ToArray();

        public bool IsProtected(ReadOnlySpan<byte> payload) => payload.StartsWith(Prefix);

        public byte[] Protect(byte[] plaintext)
        {
            var output = new byte[Prefix.Length + plaintext.Length];
            Prefix.CopyTo(output, 0);
            for (var i = 0; i < plaintext.Length; i++)
            {
                output[Prefix.Length + i] = (byte)(plaintext[i] ^ 0x5A);
            }

            return output;
        }

        public byte[] Unprotect(byte[] payload)
        {
            var output = new byte[payload.Length - Prefix.Length];
            for (var i = 0; i < output.Length; i++)
            {
                output[i] = (byte)(payload[Prefix.Length + i] ^ 0x5A);
            }

            return output;
        }
    }

    private sealed class RefreshHandler : HttpMessageHandler
    {
        private int _calls;

        public List<string> Bodies { get; } = new();

        public List<string> Uris { get; } = new();

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            _calls++;
            Uris.Add(request.RequestUri?.ToString() ?? string.Empty);
            Bodies.Add(request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken));
            var json = "{\"access_token\":\"access-" + _calls + "\",\"refresh_token\":\"refresh-" + (_calls + 1) + "\",\"expires_in\":30}";
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            };
        }
    }

    private sealed class RecordingHandler : HttpMessageHandler
    {
        private readonly HttpStatusCode _status;
        private readonly string _body;

        public RecordingHandler(HttpStatusCode status, string body)
        {
            _status = status;
            _body = body;
        }

        public List<string> Bodies { get; } = new();

        public List<string> Uris { get; } = new();

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Uris.Add(request.RequestUri?.ToString() ?? string.Empty);
            Bodies.Add(request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken));
            return new HttpResponseMessage(_status)
            {
                Content = new StringContent(_body, Encoding.UTF8, "application/json")
            };
        }
    }
}
