using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public.Components;

public partial class HooshvareSelector : AIHooshvarePublicComponentBase
{
    [Parameter] public Guid? Value { get; set; }
    [Parameter] public EventCallback<Guid?> ValueChanged { get; set; }
    [Parameter] public EventCallback<HooshvareDefinitionListDto?> SelectedHooshvareChanged { get; set; }
    [Parameter] public string? Label { get; set; }
    [Parameter] public string? Placeholder { get; set; }

    protected string EffectiveLabel =>
        string.IsNullOrWhiteSpace(Label) ? L["Hooshvare:SelectorLabel"] : Label;

    protected string EffectivePlaceholder =>
        string.IsNullOrWhiteSpace(Placeholder) ? L["Hooshvare:SelectorPlaceholder"] : Placeholder;

    [Parameter] public string? Purpose { get; set; }
    [Parameter] public string? SourceModule { get; set; }
    [Parameter] public string? SourceModulePrefix { get; set; }
    [Parameter] public bool Disabled { get; set; }

    private IHooshvareDefinitionAppService HooshvareDefinitionAppService => LazyGetRequiredService(ref _hooshvareDefinitionAppService);
    private IHooshvareDefinitionAppService? _hooshvareDefinitionAppService;
    private IReadOnlyList<HooshvareDefinitionListDto> _hooshvares = Array.Empty<HooshvareDefinitionListDto>();
    private string _filterSignature = string.Empty;
    private int _selectKey;

    protected string SelectedValue => Value?.ToString("D") ?? string.Empty;

    protected override async Task OnParametersSetAsync()
    {
        var filterSignature = BuildFilterSignature();
        if (!string.Equals(filterSignature, _filterSignature, StringComparison.Ordinal) || _hooshvares.Count == 0)
        {
            _filterSignature = filterSignature;
            await LoadAsync();
            return;
        }

        if (Value.HasValue && _hooshvares.All(x => x.Id != Value.Value))
        {
            await EnsureSelectedHooshvareAsync();
            await InvokeAsync(StateHasChanged);
        }
    }

    private string BuildFilterSignature() =>
        $"{Purpose}|{SourceModule}|{SourceModulePrefix}|{Disabled}";

    private async Task LoadAsync()
    {
        var result = await HooshvareDefinitionAppService.GetListAsync(new GetHooshvareDefinitionsInput
        {
            MaxResultCount = 200,
            Purpose = Purpose,
            SourceModule = SourceModule,
            SourceModulePrefix = SourceModulePrefix,
            IsEnabled = true
        });

        _hooshvares = result.Items.ToList();
        await EnsureSelectedHooshvareAsync();
        _selectKey++;
        await InvokeAsync(StateHasChanged);
    }

    private async Task EnsureSelectedHooshvareAsync()
    {
        if (!Value.HasValue || _hooshvares.Any(x => x.Id == Value.Value))
        {
            return;
        }

        try
        {
            var selected = await HooshvareDefinitionAppService.GetAsync(Value.Value);
            var items = _hooshvares.ToList();
            items.Insert(0, ToListDto(selected));
            _hooshvares = items;
            _selectKey++;
        }
        catch
        {
            // Keep the current list; the parent may still show the resolved name elsewhere.
        }
    }

    private static HooshvareDefinitionListDto ToListDto(HooshvareDefinitionDto dto)
    {
        return new HooshvareDefinitionListDto
        {
            Id = dto.Id,
            Key = dto.Key,
            SourceModule = dto.SourceModule,
            RequiredFeatureName = dto.RequiredFeatureName,
            IsStatic = dto.IsStatic,
            DisplayName = !string.IsNullOrWhiteSpace(dto.ResolvedDisplayName)
                ? dto.ResolvedDisplayName
                : dto.DisplayName,
            Kind = dto.Kind,
            LocalizationResourceName = dto.LocalizationResourceName,
            Purpose = dto.Purpose,
            WorkspaceId = dto.WorkspaceId,
            WorkspaceName = dto.WorkspaceName,
            IsEnabled = dto.IsEnabled,
            DefaultEnabled = dto.DefaultEnabled,
            IsPublic = dto.IsPublic,
            PersistChatSession = dto.PersistChatSession,
            PromptVersion = dto.PromptVersion,
            EntityVersion = dto.EntityVersion,
            HasActiveOverride = dto.HasActiveOverride,
            AllowUserModelSelection = dto.AllowUserModelSelection,
            AllowComposerEmoji = dto.RuntimeOptions?.AllowComposerEmoji ?? true,
            AllowComposerAudio = dto.RuntimeOptions?.AllowComposerAudio ?? false,
            AllowComposerAttachment = dto.RuntimeOptions?.AllowComposerAttachment ?? false,
            AllowComposerContext = dto.RuntimeOptions?.AllowComposerContext ?? false
        };
    }

    private async Task OnValueChangedAsync(string? value)
    {
        Guid? selectedId = Guid.TryParse(value, out var parsed) ? parsed : null;
        await ValueChanged.InvokeAsync(selectedId);

        var selected = selectedId.HasValue
            ? _hooshvares.FirstOrDefault(x => x.Id == selectedId.Value)
            : null;

        await SelectedHooshvareChanged.InvokeAsync(selected);
    }
}
