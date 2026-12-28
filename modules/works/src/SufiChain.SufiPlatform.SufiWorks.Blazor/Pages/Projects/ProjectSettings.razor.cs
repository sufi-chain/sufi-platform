using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.Extensions.Logging;
using SufiChain.SufiBlazor.Components.Forms;
using SufiChain.SufiBlazor.Components.Navigation;
using SufiChain.SufiPlatform.Features;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Projects;
using SufiChain.SufiPlatform.SufiWorks.Permissions;
using SufiChain.SufiPlatform.SufiWorks.Projects;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using SufiChain.SufiPlatform.UI.Blazor.Layout;
using SufiChain.SufiPlatform.UI.Layout;
using Volo.Abp.Validation;

namespace SufiChain.SufiPlatform.SufiWorks.Pages.Projects;

public partial class ProjectSettings
{
    private EntityBreadcrumbTracker? _projectCrumb;
    protected enum ProjectSettingsSlotKind
    {
        General,
        PublicAccess,
        Access,
        Languages,
        AiWorkspaces,
        Contributor
    }

    protected sealed class ProjectSettingsSlot
    {
        public required string Id { get; init; }

        public int Order { get; init; }

        public ProjectSettingsSlotKind Kind { get; init; }

        public ProjectSettingsTabDefinition? Contributor { get; init; }
    }

    protected static class LoadingKeys
    {
        public const string Load = "load";

        public const string SaveGeneral = "save-general";

        public const string SaveLanguage = "save-language";

        public const string SaveAi = "save-ai";
    }

    [Parameter] public Guid ProjectId { get; set; }

    [Inject] protected IPageLayout PageLayout { get; set; } = default!;

    [Inject] protected NavigationManager NavigationManager { get; set; } = default!;

    [Inject] protected IEnumerable<IProjectSettingsTabContributor> TabContributors { get; set; } = default!;

    [Inject] protected IFeatureChecker FeatureChecker { get; set; } = default!;

    private IKBProjectAppService KbProjectAppService => LazyGetRequiredService(ref _kbProjectAppService);
    private IKBProjectAppService? _kbProjectAppService;
    private IHelpDeskProjectAppService ProjectAppService => LazyGetRequiredService(ref _projectAppService);
    private IHelpDeskProjectAppService? _projectAppService;
    private IHelpDeskProjectAiWorkspaceAssignmentAppService AssignmentAppService => LazyGetRequiredService(ref _assignmentAppService);
    private IHelpDeskProjectAiWorkspaceAssignmentAppService? _assignmentAppService;
    private IHooshvareRagProjectBindingAppService RagBindingAppService => LazyGetRequiredService(ref _ragBindingAppService);
    private IHooshvareRagProjectBindingAppService? _ragBindingAppService;

    protected KBProjectDto? _project;
    protected UpdateHelpDeskProjectDto _model = new();
    private SbTextArea? _descriptionField;
    protected string _storageType = StorageType.None.ToString();
    protected string _storageBaseline = StorageType.None.ToString();
    protected IReadOnlyList<StorageType> _allowedStorageTypes = [StorageType.None];
    protected string? _activeSectionId;
    private readonly Dictionary<string, string> _fieldErrors = new(StringComparer.OrdinalIgnoreCase);
    private SbSettingsLayout? _settingsLayout;
    private bool _sectionsResolved;
    protected bool _sectionsPending = true;
    protected bool _redirecting;
    private bool _started;
    protected HelpDeskProjectLanguageDto _languageModel = new();
    protected string _languageDirection = LanguageDirection.LTR.ToString();
    protected Guid? _selectedHooshvareId;
    protected HelpDeskAiWorkspacePurpose? _editingPurpose;
    protected IReadOnlyList<HooshvareRagProjectConsumerDto> _ragConsumers = Array.Empty<HooshvareRagProjectConsumerDto>();
    private readonly ProjectSettingsSectionActions _sectionActions = new();
    private List<ProjectSettingsTabDefinition> _contributorSections = new();

    protected bool GeneralIsDirty =>
        CanEditProject
        && _project != null
        && (!string.Equals(_model.Name, _project.Name, StringComparison.Ordinal)
            || !string.Equals(_model.Key ?? string.Empty, _project.Key ?? string.Empty, StringComparison.Ordinal)
            || !string.Equals(_model.Slug ?? string.Empty, _project.Slug ?? string.Empty, StringComparison.Ordinal)
            || !string.Equals(_model.Description ?? string.Empty, _project.Description ?? string.Empty, StringComparison.Ordinal)
            || _model.IsActive != _project.IsActive
            || !string.Equals(_storageType, _storageBaseline, StringComparison.Ordinal));

    protected bool CanSaveGeneral => !string.IsNullOrWhiteSpace(_model.Name);

    protected bool ActiveChangeUnsaved =>
        CanEditProject && _project != null && _model.IsActive != _project.IsActive;

    protected string? ActiveChangeHint =>
        ActiveChangeUnsaved ? L["HelpDesk:ActiveChangeUnsaved"] : null;

    protected IEnumerable<ProjectSettingsSlot> OrderedSlots
    {
        get
        {
            var slots = new List<ProjectSettingsSlot>
            {
                new() { Id = ProjectSettingsSections.General, Order = 10, Kind = ProjectSettingsSlotKind.General },
                new() { Id = ProjectSettingsSections.PublicAccess, Order = 20, Kind = ProjectSettingsSlotKind.PublicAccess },
                new() { Id = ProjectSettingsSections.Access, Order = 25, Kind = ProjectSettingsSlotKind.Access },
                new() { Id = ProjectSettingsSections.Languages, Order = 30, Kind = ProjectSettingsSlotKind.Languages },
                new() { Id = ProjectSettingsSections.AiWorkspaces, Order = 40, Kind = ProjectSettingsSlotKind.AiWorkspaces }
            };

            foreach (var section in _contributorSections)
            {
                slots.Add(new ProjectSettingsSlot
                {
                    Id = section.Id,
                    Order = section.Order,
                    Kind = ProjectSettingsSlotKind.Contributor,
                    Contributor = section
                });
            }

            return slots.OrderBy(slot => slot.Order).ThenBy(slot => slot.Id, StringComparer.Ordinal);
        }
    }

    protected Dictionary<string, object?> ContributorParameters => new()
    {
        [nameof(ProjectId)] = ProjectId
    };

    protected override void OnInitialized()
    {
        _sectionActions.Changed += OnSectionActionsChanged;
        if (ProjectSettingsSections.TryCreateLegacyRedirect(NavigationManager.Uri, ProjectId, out var target))
        {
            RedirectToCanonical(target);
        }
    }

    private void RedirectToCanonical(string target)
    {
        _redirecting = true;
        NavigationManager.LocationChanged -= OnRedirectLocationChanged;
        NavigationManager.LocationChanged += OnRedirectLocationChanged;
        NavigationManager.NavigateTo(target, new NavigationOptions { ReplaceHistoryEntry = true });
    }

    // The router reuses this page instance for the canonical URL, so OnParametersSetAsync may not run again.
    private void OnRedirectLocationChanged(object? sender, LocationChangedEventArgs e)
    {
        if (!_redirecting || !Uri.TryCreate(e.Location, UriKind.Absolute, out var location))
        {
            return;
        }

        var path = location.AbsolutePath.TrimEnd('/');
        if (!path.Equals(ProjectSettingsSections.SettingsPath(ProjectId), StringComparison.OrdinalIgnoreCase)
            || ProjectSettingsSections.TryCreateLegacyRedirect(e.Location, ProjectId, out _))
        {
            return;
        }

        NavigationManager.LocationChanged -= OnRedirectLocationChanged;
        _redirecting = false;
        _ = InvokeAsync(async () =>
        {
            try
            {
                await StartAsync();
            }
            catch (Exception exception)
            {
                await DispatchExceptionAsync(exception);
                return;
            }

            await InvokeAsync(StateHasChanged);
        });
    }

    protected override async Task OnParametersSetAsync()
    {
        if (!string.IsNullOrWhiteSpace(_model.Name))
        {
            _fieldErrors.Remove("Name");
        }

        if (ProjectSettingsSections.TryCreateLegacyRedirect(NavigationManager.Uri, ProjectId, out var target))
        {
            if (!_redirecting)
            {
                RedirectToCanonical(target);
            }

            return;
        }

        if (_redirecting)
        {
            NavigationManager.LocationChanged -= OnRedirectLocationChanged;
        }

        _redirecting = false;
        await StartAsync();
    }

    private async Task StartAsync()
    {
        if (_started || ProjectId == Guid.Empty)
        {
            return;
        }

        _started = true;
        PageLayout.Title = string.IsNullOrWhiteSpace(_project?.Name)
            ? L["HelpDesk:ProjectSettings"]
            : _project!.Name;
        _allowedStorageTypes = await HelpDeskStorageTypeUiHelper.GetAllowedStorageTypesAsync(FeatureChecker);
        await LoadAsync();
        PageLayout.Title = string.IsNullOrWhiteSpace(_project?.Name) ? L["HelpDesk:ProjectSettings"] : _project!.Name;
        (_projectCrumb ??= new EntityBreadcrumbTracker(PageLayout, action => InvokeAsync(action))).Set(_project?.Name);
        await BuildSectionsAsync();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            NavigationManager.LocationChanged -= OnRedirectLocationChanged;
            _sectionActions.Changed -= OnSectionActionsChanged;
            _projectCrumb?.Dispose();
        }

        base.Dispose(disposing);
    }

    private void OnSectionActionsChanged() => _ = InvokeAsync(StateHasChanged);

    protected virtual async Task LoadAsync()
    {
        await ExecuteWithLoadingAsync(async () =>
        {
            _project = await KbProjectAppService.GetAsync(ProjectId);
            PopulateModelFromProject();
            await LoadPublicAccessAsync();
            if (await ProjectSettingsSectionVisibility.AllowAsync(
                    SufiChain.SufiPlatform.SufiAI.Hooshvare.Permissions.AIHooshvarePermissions.Default,
                    IsGrantedAsync))
            {
                _ragConsumers = await RagBindingAppService.GetProjectConsumersAsync(ProjectId);
            }
            else
            {
                _ragConsumers = Array.Empty<HooshvareRagProjectConsumerDto>();
            }
        }, LoadingKeys.Load);
    }

    protected virtual void PopulateModelFromProject()
    {
        if (_project == null)
        {
            return;
        }

        _model = new UpdateHelpDeskProjectDto
        {
            Name = _project.Name,
            Key = _project.Key,
            Slug = _project.Slug,
            Description = _project.Description,
            IsActive = _project.IsActive,
            StorageType = _project.StorageType
        };
        _storageType = HelpDeskStorageTypeUiHelper.NormalizeSelection(_project.StorageType.ToString(), _allowedStorageTypes);
        _storageBaseline = _storageType;
        _fieldErrors.Clear();
    }

    protected virtual void ApplySavedModel()
    {
        if (_project == null)
        {
            return;
        }

        _project.Name = _model.Name;
        _project.Key = string.IsNullOrWhiteSpace(_model.Key) ? _project.Key : _model.Key;
        _project.Slug = _model.Slug ?? string.Empty;
        _project.Description = _model.Description;
        _project.IsActive = _model.IsActive;
        _project.StorageType = _model.StorageType;
    }

    protected virtual async Task<bool> SaveProjectAsync()
    {
        if (_project == null || !CanEditProject)
        {
            return false;
        }

        if (_descriptionField != null)
        {
            _model.Description = await _descriptionField.GetCommittedValueAsync();
        }

        _fieldErrors.Clear();
        if (string.IsNullOrWhiteSpace(_model.Name))
        {
            _fieldErrors["Name"] = L["HelpDesk:ProjectNameRequired"];
            return false;
        }

        var storageType = Enum.TryParse<StorageType>(_storageType, out var parsedStorage)
            ? parsedStorage
            : StorageType.None;
        var storedTypeIsUnavailable = _project != null && !_allowedStorageTypes.Contains(_project.StorageType);
        if (storedTypeIsUnavailable && string.Equals(_storageType, _storageBaseline, StringComparison.Ordinal))
        {
            storageType = _project!.StorageType;
        }
        else if (!_allowedStorageTypes.Contains(storageType))
        {
            _fieldErrors["StorageType"] = L["HelpDesk:StorageTypeNotAllowed"];
            return false;
        }

        _model.StorageType = storageType;
        try
        {
            await ProjectAppService.UpdateAsync(ProjectId, _model);
            ApplySavedModel();
            await LoadAsync();
            return true;
        }
        catch (Exception exception)
        {
            Logger.LogWarning(exception, "Project settings could not be saved for {ProjectId}.", ProjectId);
            MapServerErrors(exception);
            return false;
        }
    }

    protected bool FieldInvalid(string field) => _fieldErrors.ContainsKey(field);

    protected string? FieldError(string field) =>
        _fieldErrors.TryGetValue(field, out var message) ? message : null;

    private void MapServerErrors(Exception exception)
    {
        var validation = exception as AbpValidationException
            ?? exception.InnerException as AbpValidationException;
        if (validation == null)
        {
            return;
        }

        foreach (var error in validation.ValidationErrors)
        {
            var member = error.MemberNames.FirstOrDefault();
            if (string.IsNullOrWhiteSpace(member))
            {
                continue;
            }

            var field = member.Split('.').Last();
            if (field is not ("Name" or "Key" or "Slug" or "Description" or "IsActive" or "StorageType"))
            {
                continue;
            }

            if (!string.IsNullOrWhiteSpace(error.ErrorMessage))
            {
                _fieldErrors[field] = error.ErrorMessage;
            }
        }
    }

    protected virtual Task DiscardGeneralAsync()
    {
        PopulateModelFromProject();
        return Task.CompletedTask;
    }

    protected virtual async Task BuildSectionsAsync()
    {
        if (!_sectionsResolved)
        {
            _sectionsPending = true;
        }

        try
        {
            CanEditProject = await ProjectSettingsSectionVisibility.AllowAsync(HelpDeskPermissions.Projects.Edit, IsGrantedAsync);
            CanManageLanguages = await ProjectSettingsSectionVisibility.AllowAsync(HelpDeskPermissions.Projects.ManageLanguages, IsGrantedAsync);
            CanManageAiWorkspaces = await ProjectSettingsSectionVisibility.AllowAsync(HelpDeskPermissions.Projects.ManageAIWorkspaces, IsGrantedAsync);

            var context = new ProjectSettingsTabContributorContext { ProjectId = ProjectId };
            foreach (var contributor in TabContributors)
            {
                try
                {
                    await contributor.ContributeAsync(context);
                }
                catch (Exception exception)
                {
                    Logger.LogWarning(exception, "Project settings contributor {Contributor} failed closed for {ProjectId}.", contributor.GetType().FullName, ProjectId);
                }
            }

            var visible = new List<ProjectSettingsTabDefinition>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var definition in context.Tabs)
            {
                ProjectSettingsSections.ApplyKnown(definition);
                if (ProjectSettingsSections.IsBuiltIn(definition.Id) || !seen.Add(definition.Id))
                {
                    continue;
                }

                var availability = await ProjectSettingsSectionVisibility.ResolveContributorAsync(
                    definition,
                    IsGrantedAsync,
                    feature => FeatureChecker.IsEnabledAsync(feature));
                if (availability == ProjectSettingsContributorAvailability.Hidden)
                {
                    continue;
                }

                definition.DisabledByEdition = availability == ProjectSettingsContributorAvailability.Disabled;
                visible.Add(definition);
            }

            if (ProjectSettingsSections.EnsureUniqueOrders(visible))
            {
                Logger.LogWarning("Project settings adjusted a duplicate section order for {ProjectId}.", ProjectId);
            }

            _contributorSections = visible;
        }
        finally
        {
            _sectionsPending = false;
            _sectionsResolved = true;
        }
    }

    protected RenderFragment? BarActionsFor(string sectionId)
    {
        if (!_sectionActions.TryGetAdd(sectionId, out var label))
        {
            return null;
        }

        var id = sectionId;
        var text = label;
        return builder =>
        {
            builder.OpenComponent<ProjectSettingsAddButton>(0);
            builder.AddAttribute(1, nameof(ProjectSettingsAddButton.Label), text);
            builder.AddAttribute(2, nameof(ProjectSettingsAddButton.OnClick), EventCallback.Factory.Create(this, () => _sectionActions.InvokeAdd(id)));
            builder.CloseComponent();
        };
    }

    protected virtual async Task AddLanguageAsync()
    {
        if (_project == null || !CanManageLanguages)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(_languageModel.LanguageCode))
        {
            await Message.ErrorAsync(L["HelpDesk:InvalidLanguageCode"]);
            return;
        }

        if (string.IsNullOrWhiteSpace(_languageModel.DisplayName))
        {
            _languageModel.DisplayName = _languageModel.LanguageCode.Trim();
        }

        await ExecuteWithLoadingAsync(async () =>
        {
            _languageModel.Direction = Enum.TryParse<LanguageDirection>(_languageDirection, out var direction)
                ? direction
                : LanguageDirection.LTR;
            await ProjectAppService.AddLanguageAsync(ProjectId, _languageModel);
            _languageModel = new HelpDeskProjectLanguageDto();
            _languageDirection = LanguageDirection.LTR.ToString();
            await LoadAsync();
        }, LoadingKeys.SaveLanguage);
    }

    protected virtual async Task RemoveLanguageAsync(string languageCode)
    {
        if (!CanManageLanguages || !await Message.ConfirmAsync(L["KnowledgeBase:RemoveLanguageWarning"]))
        {
            return;
        }

        await ProjectAppService.RemoveLanguageAsync(ProjectId, languageCode);
        await LoadAsync();
    }

    protected virtual async Task SetDefaultLanguageAsync(string languageCode)
    {
        if (_project == null || !CanManageLanguages)
        {
            return;
        }

        await ProjectAppService.SetDefaultLanguageAsync(ProjectId, languageCode);
        await LoadAsync();
    }

    protected virtual async Task MapWorkspaceAsync()
    {
        if (!CanManageAiWorkspaces || !_editingPurpose.HasValue)
        {
            return;
        }

        if (!_selectedHooshvareId.HasValue)
        {
            await Message.ErrorAsync(L["KnowledgeBase:AiHooshvareRequired"]);
            return;
        }

        var purpose = _editingPurpose.Value;
        await ExecuteWithLoadingAsync(async () =>
        {
            await AssignmentAppService.SetAsync(ProjectId, new SetHelpDeskProjectAiWorkspaceAssignmentDto
            {
                Purpose = purpose,
                HooshvareId = _selectedHooshvareId.Value
            });
            ClearAssignmentEditor();
            await LoadAsync();
        }, LoadingKeys.SaveAi);
    }

    protected virtual Task BeginAssignmentAsync(HelpDeskAiWorkspacePurpose purpose, HelpDeskProjectAiWorkspaceAssignmentDto? assignment)
    {
        if (!CanManageAiWorkspaces)
        {
            return Task.CompletedTask;
        }

        _editingPurpose = purpose;
        _selectedHooshvareId = assignment?.HooshvareId;
        return Task.CompletedTask;
    }

    protected virtual Task CancelAssignmentEditAsync()
    {
        ClearAssignmentEditor();
        return Task.CompletedTask;
    }

    protected virtual void ClearAssignmentEditor()
    {
        _editingPurpose = null;
        _selectedHooshvareId = null;
    }

    protected virtual bool IsEditingPurpose(HelpDeskAiWorkspacePurpose purpose) => _editingPurpose == purpose;

    protected virtual string GetAssignmentCardClass(HelpDeskAiWorkspacePurpose purpose) =>
        IsEditingPurpose(purpose)
            ? "project-settings-assignment project-settings-assignment--editing"
            : "project-settings-assignment";

    protected virtual HelpDeskProjectAiWorkspaceAssignmentDto? GetAssignmentForPurpose(HelpDeskAiWorkspacePurpose purpose) =>
        _project?.AiWorkspaceAssignments.FirstOrDefault(assignment => assignment.Purpose == purpose);

    protected virtual string GetWorkspacePurposeDisplayName(HelpDeskAiWorkspacePurpose purpose)
    {
        var key = $"HelpDeskAiWorkspacePurpose:{purpose}";
        var localized = L[key];
        return string.Equals(localized, key, StringComparison.Ordinal) ? purpose.ToString() : localized;
    }

    protected virtual string GetWorkspacePurposeDescription(HelpDeskAiWorkspacePurpose purpose)
    {
        var key = $"HelpDeskAiWorkspacePurpose:{purpose}:Description";
        var localized = L[key];
        return string.Equals(localized, key, StringComparison.Ordinal) ? string.Empty : localized;
    }

    protected virtual string GetWorkspacePurposeIcon(HelpDeskAiWorkspacePurpose purpose) =>
        purpose switch
        {
            HelpDeskAiWorkspacePurpose.RagIndexing => "search",
            HelpDeskAiWorkspacePurpose.LiveChat => "headphones",
            HelpDeskAiWorkspacePurpose.Ticketing => "file-text",
            HelpDeskAiWorkspacePurpose.ContentEditing => "edit",
            _ => "settings"
        };

    protected virtual async Task UnmapWorkspaceAsync(HelpDeskAiWorkspacePurpose purpose)
    {
        if (!CanManageAiWorkspaces || !await Message.ConfirmAsync(L["KnowledgeBase:UnmapWorkspaceConfirm"]))
        {
            return;
        }

        await AssignmentAppService.DeleteAsync(ProjectId, purpose);
        if (_editingPurpose == purpose)
        {
            ClearAssignmentEditor();
        }

        await LoadAsync();
    }

    protected virtual Task BackAsync()
    {
        NavigationManager.NavigateTo("/panel/admin/works/projects");
        return Task.CompletedTask;
    }

    protected virtual async Task RefreshAsync()
    {
        if (_settingsLayout != null && !await _settingsLayout.ConfirmLeaveAsync())
        {
            return;
        }

        await LoadAsync();
        await BuildSectionsAsync();
    }

    protected void SelectGeneralSection()
    {
        _activeSectionId = ProjectSettingsSections.General;
    }

    protected static string RailLabelKey(ProjectSettingsTabDefinition definition) =>
        string.IsNullOrWhiteSpace(definition.RailLabelLocalizationKey)
            ? definition.TitleLocalizationKey
            : definition.RailLabelLocalizationKey;

    protected string? EditionDisabledReason(ProjectSettingsTabDefinition definition) =>
        definition.DisabledByEdition ? L["HelpDesk:SectionDisabledByEdition"] : null;
}
