using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Intake;
using Volo.Abp;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Blazor.Components.ProjectSettings;

public partial class TicketingIntakeTab
{
    private const string SubtreeMode = "subtree";
    private const string SelectionMode = "selection";

    private static class LoadingKeys
    {
        public const string Save = "save-intake";
    }

    [Parameter] public Guid ProjectId { get; set; }

    private ITicketIntakeAppService IntakeAppService => LazyGetRequiredService(ref _intakeAppService);
    private ITicketIntakeAppService? _intakeAppService;

    private TicketIntakeSettingsDto? _settings;
    private string? _error;
    private Guid _loadedProjectId;

    private string OuModeValue => _settings?.OuMode == TicketIntakeOuMode.Subtree ? SubtreeMode : SelectionMode;

    protected override async Task OnParametersSetAsync()
    {
        if (_loadedProjectId == ProjectId && _settings != null)
        {
            return;
        }

        _loadedProjectId = ProjectId;
        await LoadAsync();
    }

    private async Task LoadAsync()
    {
        _error = null;
        try
        {
            _settings = await IntakeAppService.GetSettingsAsync(ProjectId);
        }
        catch (BusinessException exception)
        {
            _error = MessageText(exception);
        }
    }

    private Task OnOuModeChanged(string? value)
    {
        if (_settings == null)
        {
            return Task.CompletedTask;
        }

        _settings.OuMode = value == SubtreeMode ? TicketIntakeOuMode.Subtree : TicketIntakeOuMode.Selection;
        return Task.CompletedTask;
    }

    private Task OnRootChanged(Guid? organizationUnitId)
    {
        if (_settings != null)
        {
            _settings.OuRootId = organizationUnitId;
        }

        return Task.CompletedTask;
    }

    private void ToggleUnit(Guid unitId, bool selected)
    {
        if (_settings == null)
        {
            return;
        }

        if (selected)
        {
            if (!_settings.SelectedOrganizationUnitIds.Contains(unitId))
            {
                _settings.SelectedOrganizationUnitIds.Add(unitId);
            }
        }
        else
        {
            _settings.SelectedOrganizationUnitIds.Remove(unitId);
        }
    }

    private void AddCategory()
    {
        _settings?.Categories.Add(new TicketIntakeCategoryInput
        {
            Id = Guid.NewGuid(),
            IsActive = true,
            SortOrder = _settings.Categories.Count
        });
    }

    private void RemoveCategory(TicketIntakeCategoryInput category)
    {
        _settings?.Categories.Remove(category);
    }

    private void AddBinding()
    {
        if (_settings == null)
        {
            return;
        }

        _settings.FormBindings.Add(new TicketIntakeFormBindingInput
        {
            Id = Guid.NewGuid(),
            FormDefinitionId = _settings.PublishedForms.FirstOrDefault()?.Id ?? Guid.Empty,
            SortOrder = _settings.FormBindings.Count
        });
    }

    private void RemoveBinding(TicketIntakeFormBindingInput binding)
    {
        _settings?.FormBindings.Remove(binding);
    }

    private async Task SaveAsync()
    {
        if (_settings == null)
        {
            return;
        }

        _error = null;
        await ExecuteWithLoadingAsync(async () =>
        {
            try
            {
                _settings = await IntakeAppService.SaveSettingsAsync(ProjectId, _settings);
                await Message.SuccessAsync(L["Ticketing:Saved"]);
            }
            catch (BusinessException exception)
            {
                _error = MessageText(exception);
            }
        }, LoadingKeys.Save);
    }

    private static string OptionalGuid(Guid? id) => id.HasValue && id.Value != Guid.Empty ? id.Value.ToString("D") : string.Empty;

    private static Guid? ParseOptionalGuid(string? value) =>
        Guid.TryParse(value, out var id) && id != Guid.Empty ? id : null;

    private static Guid ParseRequiredGuid(string? value) =>
        Guid.TryParse(value, out var id) ? id : Guid.Empty;

    private string MessageText(BusinessException exception) =>
        string.IsNullOrWhiteSpace(exception.Code) ? exception.Message : L[exception.Code];
}
