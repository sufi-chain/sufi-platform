using System.Net;
using System.Text;
using Shouldly;
using SufiChain.SufiPlatform.CLI.Args;
using SufiChain.SufiPlatform.CLI.Auth;
using SufiChain.SufiPlatform.CLI.ProjectBuilding;
using SufiChain.SufiPlatform.CLI.ProjectBuilding.Steps;
using Xunit;

namespace SufiChain.SufiPlatform.CLI.Tests;

public class RequestLicenseStepTests
{
    [Fact]
    public async Task Free_key_is_written_into_the_new_host()
    {
        var step = new RequestLicenseStep(new FakeRequester("issued", "made-up-token"));
        var context = Context("free");
        context.Files["src/appsettings.json"] = Encoding.UTF8.GetBytes("""{"App":{}}""");

        await step.ExecuteAsync(context);

        Encoding.UTF8.GetString(context.Files[RequestLicenseStep.LicenseFile]).ShouldContain("made-up-token");
        Encoding.UTF8.GetString(context.Files["src/appsettings.json"]).ShouldContain("SufiLicensing");
        Encoding.UTF8.GetString(context.Files["src/appsettings.json"]).ShouldContain("made-up-public");
        context.LicenseSummary.ShouldContain(RequestLicenseStep.LicenseFile);
    }

    [Fact]
    public async Task Paid_request_is_recorded_and_setup_stays_incomplete()
    {
        var step = new RequestLicenseStep(new FakeRequester("pending", ""));
        var context = Context("paid");

        await step.ExecuteAsync(context);

        context.Files.ContainsKey(RequestLicenseStep.LicenseFile).ShouldBeFalse();
        var pending = Encoding.UTF8.GetString(context.Files[RequestLicenseStep.PendingFile]);
        pending.ShouldContain("pending");
        pending.ShouldContain("paid");
        context.LicenseSummary.ShouldContain("not complete");
    }

    [Fact]
    public async Task The_request_sends_the_stored_credential_and_does_not_call_the_network()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"), "cli-credential.json");
        var store = new FileCliCredentialStore(path);
        store.Write(new CliCredential
        {
            AccessToken = "made-up-access",
            Authority = "https://console.example",
            ExpiresAt = DateTimeOffset.UtcNow.AddHours(1)
        });
        var handler = new StubHandler("""{"licenseId":"abc","status":"issued","token":"made-up-token","publicKeyPem":"pem","confirmUrl":"https://console.example/confirm","keyType":"free"}""");
        var requester = new HttpLicenseRequester(store, handler);

        var result = await requester.RequestAsync("free", "box-1");

        handler.RequestUri.ShouldBe("https://console.example/api/saas/licenses/free");
        handler.Authorization.ShouldBe("Bearer made-up-access");
        handler.Body.ShouldContain("box-1");
        result.Token.ShouldBe("made-up-token");
        result.Status.ShouldBe("issued");
    }

    private static ProjectBuildContext Context(string keyType) => new()
    {
        Args = new ProjectBuildArgs
        {
            SolutionName = "Acme.Demo",
            CompanyName = "Acme",
            ProjectName = "Demo",
            DatabaseProvider = DatabaseProvider.MongoDB,
            SolutionKind = SolutionKind.WebApp,
            IsTiered = false,
            OutputDirectory = Path.Combine(Path.GetTempPath(), "sufi-new-license"),
            LicenseKeyType = keyType,
            LicenseInstanceId = "box-1"
        }
    };

    private sealed class FakeRequester : ILicenseRequester
    {
        private readonly string _status;
        private readonly string _token;

        public FakeRequester(string status, string token)
        {
            _status = status;
            _token = token;
        }

        public Task<LicenseRequestResult> RequestAsync(string keyType, string instanceId, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(new LicenseRequestResult
            {
                LicenseId = "license-1",
                Status = _status,
                KeyType = keyType,
                Token = _token,
                PublicKeyPem = "made-up-public",
                ConfirmUrl = "https://console.example/confirm"
            });
        }
    }

    private sealed class StubHandler : HttpMessageHandler
    {
        private readonly string _json;

        public StubHandler(string json) => _json = json;

        public string? RequestUri { get; private set; }

        public string? Authorization { get; private set; }

        public string Body { get; private set; } = string.Empty;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            RequestUri = request.RequestUri?.ToString();
            Authorization = request.Headers.Authorization?.ToString();
            Body = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(_json, Encoding.UTF8, "application/json")
            };
        }
    }
}
