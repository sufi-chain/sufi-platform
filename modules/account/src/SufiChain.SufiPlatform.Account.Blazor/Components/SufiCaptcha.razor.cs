using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using SufiChain.SufiPlatform.Account.Localization;
using SufiChain.SufiPlatform.Captcha;

namespace SufiChain.SufiPlatform.Account.Blazor.Components;

public partial class SufiCaptcha : ComponentBase, IHandleEvent, IAsyncDisposable
{
    private const string TurnstileScriptUrl = "https://challenges.cloudflare.com/turnstile/v0/api.js?render=explicit";
    private const string RecaptchaScriptUrl = "https://www.google.com/recaptcha/api.js?render=explicit";

    private readonly string _turnstileElementId = $"turnstile-{Guid.NewGuid():N}";
    private readonly string _recaptchaElementId = $"recaptcha-{Guid.NewGuid():N}";
    private DotNetObjectReference<SufiCaptcha>? _dotNetRef;
    private bool _externalWidgetRendered;
    private int _lastResetVersion;

    [Inject]
    protected ICaptchaAppService CaptchaAppService { get; set; } = default!;

    [Inject]
    protected IStringLocalizer<SufiAccountResource> AccountL { get; set; } = default!;

    [Inject]
    protected ILogger<SufiCaptcha> Logger { get; set; } = default!;

    [Inject]
    protected IJSRuntime JsRuntime { get; set; } = default!;

    [Parameter]
    public string? CaptchaChallengeId { get; set; }

    [Parameter]
    public EventCallback<string?> CaptchaChallengeIdChanged { get; set; }

    [Parameter]
    public string? CaptchaAnswer { get; set; }

    [Parameter]
    public EventCallback<string?> CaptchaAnswerChanged { get; set; }

    [Parameter]
    public string? CaptchaToken { get; set; }

    [Parameter]
    public EventCallback<string?> CaptchaTokenChanged { get; set; }

    [Parameter]
    public int ResetVersion { get; set; }

    [Parameter]
    public CaptchaPurpose Purpose { get; set; }

    [Parameter]
    public string? ErrorText { get; set; }

    protected CaptchaOptionsDto? Options { get; set; }

    protected CaptchaChallengeDto? Challenge { get; set; }

    protected bool IsLoading { get; set; }

    protected string? LoadError { get; set; }

    protected bool IsVisible => Options?.IsEnabled == true && IsRequiredForPurpose;

    protected bool IsRequiredForPurpose => Purpose switch
    {
        CaptchaPurpose.Register => Options?.RequiredOnRegister == true,
        CaptchaPurpose.Login => Options?.RequiredOnLogin == true,
        CaptchaPurpose.ForgotPassword => Options?.RequiredOnForgotPassword == true,
        CaptchaPurpose.OtpSend => Options?.RequiredOnOtpSend == true,
        CaptchaPurpose.EmailConfirmationResend => Options?.RequiredOnEmailConfirmationResend == true,
        _ => false
    };

    protected bool IsSimpleProvider =>
        string.Equals(Options?.Provider, CaptchaProviderNames.Simple, StringComparison.OrdinalIgnoreCase);

    protected bool IsTurnstileProvider =>
        string.Equals(Options?.Provider, CaptchaProviderNames.Turnstile, StringComparison.OrdinalIgnoreCase);

    protected bool IsRecaptchaProvider =>
        string.Equals(Options?.Provider, CaptchaProviderNames.Recaptcha, StringComparison.OrdinalIgnoreCase);

    protected bool IsRecaptchaV3 =>
        IsRecaptchaProvider &&
        string.Equals(Options?.RecaptchaVersion, "v3", StringComparison.OrdinalIgnoreCase);

    protected string CaptchaAnswerValue { get; set; } = string.Empty;

    protected string ShownQuestion => Challenge?.Question ?? string.Empty;

    protected override async Task OnParametersSetAsync()
    {
        CaptchaAnswerValue = CaptchaAnswer ?? string.Empty;
        if (ResetVersion != _lastResetVersion)
        {
            _lastResetVersion = ResetVersion;
            await ResetAsync();
        }

        await base.OnParametersSetAsync();
    }

    protected override async Task OnInitializedAsync()
    {
        await LoadAsync();
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!IsVisible || IsLoading || !string.IsNullOrEmpty(LoadError) || _externalWidgetRendered)
        {
            return;
        }

        if (IsTurnstileProvider && !string.IsNullOrWhiteSpace(Options?.SiteKey))
        {
            await RenderTurnstileAsync();
        }
        else if (IsRecaptchaV3 && !string.IsNullOrWhiteSpace(Options?.SiteKey))
        {
            await ExecuteRecaptchaV3Async();
        }
        else if (IsRecaptchaProvider && !string.IsNullOrWhiteSpace(Options?.SiteKey))
        {
            await RenderRecaptchaAsync();
        }
    }

    protected virtual async Task LoadAsync()
    {
        IsLoading = true;
        LoadError = null;

        try
        {
            Options = await CaptchaAppService.GetOptionsAsync();
            if (Options.IsEnabled && IsSimpleProvider)
            {
                await RefreshChallengeAsync();
            }
        }
        catch (Exception ex)
        {
            LoadError = AccountUiErrors.LocalizedFailure(
                Logger,
                AccountL,
                ex,
                "CaptchaLoadFailed");
        }
        finally
        {
            IsLoading = false;
        }
    }

    protected virtual async Task RefreshChallengeAsync()
    {
        Challenge = await CaptchaAppService.GetChallengeAsync();
        CaptchaChallengeId = Challenge.ChallengeId;
        CaptchaAnswer = null;
        CaptchaAnswerValue = string.Empty;

        await InvokeRendererCallbackAsync(() => CaptchaChallengeIdChanged.InvokeAsync(CaptchaChallengeId));
        await InvokeRendererCallbackAsync(() => CaptchaAnswerChanged.InvokeAsync(CaptchaAnswer));
    }

    protected virtual async Task PublishCaptchaAnswerAsync()
    {
        var normalized = SufiChain.SufiPlatform.Captcha.CaptchaDigits.Normalize(CaptchaAnswerValue);
        CaptchaAnswer = string.IsNullOrEmpty(normalized) ? null : normalized;
        await InvokeRendererCallbackAsync(() => CaptchaAnswerChanged.InvokeAsync(CaptchaAnswer));
    }

    protected virtual async Task OnRefreshClickAsync()
    {
        await ResetAsync();
    }

    public virtual async Task ResetAsync()
    {
        CaptchaAnswer = null;
        CaptchaAnswerValue = string.Empty;
        CaptchaToken = null;

        await InvokeRendererCallbackAsync(() => CaptchaAnswerChanged.InvokeAsync(null));
        await InvokeRendererCallbackAsync(() => CaptchaTokenChanged.InvokeAsync(null));

        if (IsSimpleProvider && Options?.IsEnabled == true)
        {
            await RefreshChallengeAsync();
            return;
        }

        if (IsRecaptchaV3 && Options?.IsEnabled == true)
        {
            _externalWidgetRendered = false;
            await ExecuteRecaptchaV3Async();
            return;
        }

        if (_externalWidgetRendered)
        {
            try
            {
                if (IsTurnstileProvider)
                {
                    await JsRuntime.InvokeVoidAsync("sufiAbpCaptcha.resetTurnstile");
                }
                else if (IsRecaptchaProvider)
                {
                    await JsRuntime.InvokeVoidAsync("sufiAbpCaptcha.resetRecaptcha");
                }
            }
            catch (JSException)
            {
                // The widget may not be available during static SSR or teardown.
            }
        }
    }

    [JSInvokable]
    public async Task OnExternalCaptchaTokenAsync(string? token)
    {
        CaptchaToken = token;
        await InvokeRendererCallbackAsync(() => CaptchaTokenChanged.InvokeAsync(CaptchaToken));
    }

    /// <summary>
    /// Account.Blazor weaves ConfigureAwait(false), so continuations after app-service
    /// or JS awaits can resume off the renderer dispatcher. EventCallback.InvokeAsync
    /// then runs the parent HandleEventAsync, which calls StateHasChanged and requires
    /// that dispatcher.
    /// </summary>
    private Task InvokeRendererCallbackAsync(Func<Task> callback)
    {
        return InvokeAsync(callback);
    }

    async Task IHandleEvent.HandleEventAsync(EventCallbackWorkItem callback, object? arg)
    {
        await InvokeAsync(async () =>
        {
            var task = callback.InvokeAsync(arg);
            var shouldAwaitTask = !task.IsCompletedSuccessfully && !task.IsCanceled;
            StateHasChanged();

            if (!shouldAwaitTask)
            {
                return;
            }

            await task;
            await InvokeAsync(StateHasChanged);
        });
    }

    protected virtual async Task RenderTurnstileAsync()
    {
        try
        {
            _dotNetRef ??= DotNetObjectReference.Create(this);
            await JsRuntime.InvokeVoidAsync("sufiAbpCaptcha.loadScript", TurnstileScriptUrl);
            var rendered = await JsRuntime.InvokeAsync<bool>(
                "sufiAbpCaptcha.renderTurnstile",
                _turnstileElementId,
                Options!.SiteKey,
                _dotNetRef);

            if (!rendered)
            {
                LoadError = AccountL["CaptchaExternalProviderNotConfigured"];
            }
            else
            {
                _externalWidgetRendered = true;
            }
        }
        catch (Exception ex)
        {
            LoadError = AccountUiErrors.LocalizedFailure(
                Logger,
                AccountL,
                ex,
                "CaptchaLoadFailed");
        }
    }

    protected virtual async Task ExecuteRecaptchaV3Async()
    {
        try
        {
            var scriptUrl = $"https://www.google.com/recaptcha/api.js?render={Uri.EscapeDataString(Options!.SiteKey!)}";
            await JsRuntime.InvokeVoidAsync("sufiAbpCaptcha.loadScript", scriptUrl);
            var token = await JsRuntime.InvokeAsync<string?>("sufiAbpCaptcha.executeRecaptcha", Options.SiteKey, "submit");
            await OnExternalCaptchaTokenAsync(token);
            _externalWidgetRendered = !string.IsNullOrWhiteSpace(token);
            if (!_externalWidgetRendered)
            {
                LoadError = AccountL["CaptchaExternalProviderNotConfigured"];
            }
        }
        catch (Exception ex)
        {
            LoadError = AccountUiErrors.LocalizedFailure(
                Logger,
                AccountL,
                ex,
                "CaptchaLoadFailed");
        }
    }

    protected virtual async Task RenderRecaptchaAsync()
    {
        try
        {
            _dotNetRef ??= DotNetObjectReference.Create(this);
            await JsRuntime.InvokeVoidAsync("sufiAbpCaptcha.loadScript", RecaptchaScriptUrl);
            var rendered = await JsRuntime.InvokeAsync<bool>(
                "sufiAbpCaptcha.renderRecaptcha",
                _recaptchaElementId,
                Options!.SiteKey,
                _dotNetRef);

            if (!rendered)
            {
                LoadError = AccountL["CaptchaExternalProviderNotConfigured"];
            }
            else
            {
                _externalWidgetRendered = true;
            }
        }
        catch (Exception ex)
        {
            LoadError = AccountUiErrors.LocalizedFailure(
                Logger,
                AccountL,
                ex,
                "CaptchaLoadFailed");
        }
    }

    public async ValueTask DisposeAsync()
    {
        _dotNetRef?.Dispose();
        await Task.CompletedTask;
    }
}
