using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public.Services;

public class BrowserSessionStorageService
{
    private readonly IJSRuntime _jsRuntime;
    private readonly ILogger<BrowserSessionStorageService> _logger;

    public BrowserSessionStorageService(
        IJSRuntime jsRuntime,
        ILogger<BrowserSessionStorageService> logger)
    {
        _jsRuntime = jsRuntime;
        _logger = logger;
    }

    public async Task<T?> GetAsync<T>(string key)
    {
        try
        {
            var json = await _jsRuntime.InvokeAsync<string?>("sessionStorage.getItem", key);
            if (string.IsNullOrWhiteSpace(json))
            {
                return default;
            }

            return JsonSerializer.Deserialize<T>(json);
        }
        catch (JSDisconnectedException)
        {
            return default;
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogDebug(ex, "Session storage read skipped for key {Key} during prerender or invalid JS runtime state.", key);
            return default;
        }
        catch (JsonException ex)
        {
            _logger.LogWarning(ex, "Session storage JSON deserialization failed for key {Key}.", key);
            return default;
        }
    }

    public async Task SetAsync<T>(string key, T value)
    {
        try
        {
            var json = JsonSerializer.Serialize(value);
            await _jsRuntime.InvokeVoidAsync("sessionStorage.setItem", key, json);
        }
        catch (JSDisconnectedException)
        {
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogDebug(ex, "Session storage write skipped for key {Key} during prerender or invalid JS runtime state.", key);
        }
    }

    public async Task RemoveAsync(string key)
    {
        try
        {
            await _jsRuntime.InvokeVoidAsync("sessionStorage.removeItem", key);
        }
        catch (JSDisconnectedException)
        {
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogDebug(ex, "Session storage remove skipped for key {Key} during prerender or invalid JS runtime state.", key);
        }
    }
}
