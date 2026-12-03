using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace SufiChain.SufiPlatform.CLI.Auth;

public sealed class HttpLicenseRequester : ILicenseRequester
{
    private readonly ICliCredentialStore _store;
    private readonly HttpMessageHandler? _handler;

    public HttpLicenseRequester(ICliCredentialStore? store = null, HttpMessageHandler? handler = null)
    {
        _store = store ?? new FileCliCredentialStore();
        _handler = handler;
    }

    public async Task<LicenseRequestResult> RequestAsync(string keyType, string instanceId, CancellationToken cancellationToken = default)
    {
        var paid = string.Equals(keyType, "paid", StringComparison.OrdinalIgnoreCase);
        var path = paid ? "/api/saas/licenses/paid" : "/api/saas/licenses/free";
        using var http = _handler is null ? new HttpClient() : new HttpClient(_handler, disposeHandler: false);
        var credential = await ConsoleSession.RequireFreshAsync(_store, http, cancellationToken: cancellationToken);
        using var request = new HttpRequestMessage(HttpMethod.Post, credential.Authority.TrimEnd('/') + path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", credential.AccessToken);
        request.Content = JsonContent.Create(new InstanceBody(instanceId));
        using var response = await http.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        var payload = await JsonSerializer.DeserializeAsync<LicenseRequestResult>(
            stream,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true },
            cancellationToken) ?? throw new InvalidOperationException("The console returned an empty licence.");
        if (string.IsNullOrWhiteSpace(payload.KeyType))
        {
            payload.KeyType = paid ? "paid" : "free";
        }

        return payload;
    }

    private sealed record InstanceBody(string InstanceId);
}
