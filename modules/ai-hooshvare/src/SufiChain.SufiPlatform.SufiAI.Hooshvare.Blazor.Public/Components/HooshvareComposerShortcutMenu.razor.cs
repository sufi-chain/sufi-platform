using Microsoft.AspNetCore.Components;

using SufiChain.SufiPlatform.SufiAI.Hooshvare;

using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

using Volo.Abp.ExceptionHandling;



namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public.Components;



public partial class HooshvareComposerShortcutMenu : AIHooshvarePublicComponentBase

{

    [Parameter] public IReadOnlyList<string> Shortcuts { get; set; } = Array.Empty<string>();

    [Parameter] public string? HooshvareKey { get; set; }

    [Parameter] public bool Disabled { get; set; }

    [Parameter] public EventCallback<string> OnSelected { get; set; }



    private IHooshvareUserShortcutAppService? ShortcutApp =>

        LazyGetService(ref _shortcutApp);



    private IHooshvareUserShortcutAppService? _shortcutApp;

    private bool _open;

    private bool _manageOpen;

    private bool _loaded;

    private bool _busy;

    private bool _isCustomized;

    private string? _loadedKey;

    private List<string> _resolved = [];

    private List<ShortcutDraft> _draft = [];

    private string _newPrompt = string.Empty;



    protected bool CanManage =>

        CurrentUser.IsAuthenticated && !string.IsNullOrWhiteSpace(HooshvareKey);



    protected IReadOnlyList<string> EffectiveShortcuts

    {

        get

        {

            if (_loaded && !string.IsNullOrWhiteSpace(_loadedKey)

                && string.Equals(_loadedKey, HooshvareKey, StringComparison.Ordinal))

            {

                if (_isCustomized)

                {

                    return _resolved;

                }



                return Shortcuts.Count > 0 ? Shortcuts : _resolved;

            }



            return Shortcuts;

        }

    }



    protected bool ShowTrigger => CanManage || EffectiveShortcuts.Count > 0;



    protected bool CanAdd =>

        !_busy && _draft.Count < HooshvareConsts.MaxUserShortcutsPerHooshvare;



    protected override async Task OnAfterRenderAsync(bool firstRender)

    {

        await base.OnAfterRenderAsync(firstRender);

        if (!firstRender)

        {

            return;

        }



        await LoadAsync();

        await InvokeAsync(StateHasChanged);

    }



    protected override async Task OnParametersSetAsync()

    {

        if (!IsInteractive || string.Equals(_loadedKey, HooshvareKey, StringComparison.Ordinal))

        {

            return;

        }



        await LoadAsync();

    }



    private async Task LoadAsync()

    {

        var key = HooshvareKey;

        _loaded = false;

        _isCustomized = false;

        _resolved = [];



        if (string.IsNullOrWhiteSpace(key) || !CurrentUser.IsAuthenticated || ShortcutApp is null)

        {

            _loadedKey = key;

            _loaded = true;

            return;

        }



        try

        {

            var dto = await ShortcutApp.GetMyAsync(key, ComponentCancellationToken);

            _resolved = dto.Prompts ?? [];

            _isCustomized = dto.IsCustomized;

            _loadedKey = dto.HooshvareKey;

            _loaded = true;

        }

        catch (OperationCanceledException) when (ComponentCancellationToken.IsCancellationRequested)

        {

        }

        catch (Exception ex) when (IsUnavailableHooshvare(ex))

        {

            _resolved = [];

            _isCustomized = false;

            _loadedKey = key;

            _loaded = true;

        }

        catch (Exception ex)

        {

            await HandleErrorAsync(ex);

            _resolved = [];

            _isCustomized = false;

            _loadedKey = key;

            _loaded = true;

        }

    }



    private void Toggle()

    {

        if (!Disabled)

        {

            _open = !_open;

        }

    }



    private Task SelectAsync(string shortcut)

    {

        _open = false;

        return OnSelected.InvokeAsync(shortcut);

    }



    private void OpenManage()

    {

        _open = false;

        _newPrompt = string.Empty;

        _draft = EffectiveShortcuts.Select(item => new ShortcutDraft { Text = item }).ToList();

        _manageOpen = true;

    }



    private void OnManageOpenChanged(bool open)

    {

        _manageOpen = open;

        if (!open)

        {

            _newPrompt = string.Empty;

        }

    }



    private void CloseManage() => OnManageOpenChanged(false);



    private void AddDraft()

    {

        var text = _newPrompt.Trim();

        if (text.Length == 0 || !CanAdd)

        {

            return;

        }



        if (text.Length > HooshvareConsts.MaxUserShortcutPromptLength)

        {

            text = text[..HooshvareConsts.MaxUserShortcutPromptLength].Trim();

        }



        if (_draft.Exists(item => string.Equals(item.Text, text, StringComparison.OrdinalIgnoreCase)))

        {

            _newPrompt = string.Empty;

            return;

        }



        _draft.Add(new ShortcutDraft { Text = text });

        _newPrompt = string.Empty;

    }



    private void RemoveDraft(ShortcutDraft item) => _draft.Remove(item);



    private async Task SaveManageAsync()

    {

        if (!CanManage || _busy)

        {

            return;

        }



        if (ShortcutApp is null)

        {

            return;

        }



        _busy = true;

        try

        {

            var dto = await ShortcutApp.ReplaceAsync(

                new ReplaceHooshvareUserShortcutsInput

                {

                    HooshvareKey = HooshvareKey!,

                    Prompts = _draft.Select(item => item.Text).ToList()

                },

                ComponentCancellationToken);

            ApplyDto(dto);

            CloseManage();

        }

        catch (OperationCanceledException) when (ComponentCancellationToken.IsCancellationRequested)

        {

        }

        catch (Exception ex)

        {

            await HandleErrorAsync(ex);

        }

        finally

        {

            _busy = false;

        }

    }



    private async Task ResetManageAsync()

    {

        if (!CanManage || _busy)

        {

            return;

        }



        if (ShortcutApp is null)

        {

            return;

        }



        _busy = true;

        try

        {

            var dto = await ShortcutApp.ResetAsync(

                new ResetHooshvareUserShortcutsInput { HooshvareKey = HooshvareKey! },

                ComponentCancellationToken);

            ApplyDto(dto);

            _draft = dto.Prompts.Select(item => new ShortcutDraft { Text = item }).ToList();

            _newPrompt = string.Empty;

        }

        catch (OperationCanceledException) when (ComponentCancellationToken.IsCancellationRequested)

        {

        }

        catch (Exception ex)

        {

            await HandleErrorAsync(ex);

        }

        finally

        {

            _busy = false;

        }

    }



    private static bool IsUnavailableHooshvare(Exception exception)

    {

        for (var current = exception; current != null; current = current.InnerException)

        {

            if (current is IHasErrorCode coded

                && coded.Code == AIHooshvareErrorCodes.HooshvareNotFound)

            {

                return true;

            }

        }



        return false;

    }



    private void ApplyDto(HooshvareUserShortcutsDto dto)

    {

        _resolved = dto.Prompts ?? [];

        _isCustomized = dto.IsCustomized;

        _loaded = true;

        _loadedKey = dto.HooshvareKey;

    }



    private sealed class ShortcutDraft

    {

        public string Text { get; set; } = string.Empty;

    }

}

