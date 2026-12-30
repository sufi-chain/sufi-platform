using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace SufiChain.SufiPlatform.Account.Blazor.Components;

public partial class OtpCodeInput : ComponentBase, IAsyncDisposable
{
    private ElementReference _root;
    private DotNetObjectReference<OtpCodeInput>? _dotNetRef;
    private bool _initialized;
    private string _lastCompleted = string.Empty;

    [Parameter]
    public string Value { get; set; } = string.Empty;

    [Parameter]
    public EventCallback<string> ValueChanged { get; set; }

    [Parameter]
    public EventCallback OnCompleted { get; set; }

    [Parameter]
    public string? Id { get; set; }

    [Parameter]
    public string? Name { get; set; }

    [Parameter]
    public string AriaLabel { get; set; } = "Verification code";

    [Parameter]
    public int Length { get; set; } = 6;

    [Parameter]
    public bool Disabled { get; set; }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            _dotNetRef = DotNetObjectReference.Create(this);
            await EnsureAssetsAsync();
            await JsRuntime.InvokeVoidAsync("sufiOtpCodeInput.init", _root, _dotNetRef, Length, Value ?? string.Empty);
            _initialized = true;
            return;
        }

        if (_initialized)
        {
            await JsRuntime.InvokeVoidAsync("sufiOtpCodeInput.sync", _root, Value ?? string.Empty, Disabled);
        }
    }

    private async Task EnsureAssetsAsync()
    {
        if (await IsScriptReadyAsync())
        {
            return;
        }

        await JsRuntime.InvokeVoidAsync(
            "eval",
            """
            (function () {
                if (!document.querySelector('link[data-sufi-otp-css]')) {
                    var link = document.createElement('link');
                    link.rel = 'stylesheet';
                    link.href = '/_content/SufiChain.SufiPlatform.Account.Blazor/css/otp-code-input.css';
                    link.setAttribute('data-sufi-otp-css', 'true');
                    document.head.appendChild(link);
                }
                if (!document.querySelector('script[data-sufi-otp-js]')) {
                    var script = document.createElement('script');
                    script.src = '/_content/SufiChain.SufiPlatform.Account.Blazor/js/otp-code-input.js';
                    script.setAttribute('data-sufi-otp-js', 'true');
                    document.head.appendChild(script);
                }
            })();
            """);

        for (var attempt = 0; attempt < 40; attempt++)
        {
            if (await IsScriptReadyAsync())
            {
                return;
            }

            await Task.Delay(50);
        }

        throw new InvalidOperationException("OTP input script could not be loaded.");
    }

    private async Task<bool> IsScriptReadyAsync()
    {
        try
        {
            return await JsRuntime.InvokeAsync<bool>("sufiOtpCodeInput.ping");
        }
        catch (JSException)
        {
            return false;
        }
    }

    [JSInvokable]
    public async Task OnCodeChanged(string code)
    {
        code ??= string.Empty;
        if (!string.Equals(Value, code, StringComparison.Ordinal))
        {
            Value = code;
            await ValueChanged.InvokeAsync(code);
        }

        if (code.Length == Length &&
            code.All(char.IsDigit) &&
            !string.Equals(_lastCompleted, code, StringComparison.Ordinal))
        {
            _lastCompleted = code;
            await OnCompleted.InvokeAsync();
        }

        if (code.Length < Length)
        {
            _lastCompleted = string.Empty;
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_initialized)
        {
            try
            {
                await JsRuntime.InvokeVoidAsync("sufiOtpCodeInput.dispose", _root);
            }
            catch (JSDisconnectedException)
            {
            }
        }

        _dotNetRef?.Dispose();
    }
}
