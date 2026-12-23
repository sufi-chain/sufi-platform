using System.Net.Mime;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using SufiChain.SufiBlazor.Components;
using SufiChain.SufiBlazor.Components.Overlays;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.FileManager.FileItems;
using SufiChain.SufiPlatform.SufiForms;
using SufiChain.SufiPlatform.SufiForms.Blazor.Components;
using SufiChain.SufiPlatform.SufiForms.Enums;
using SufiChain.SufiPlatform.SufiForms.FileStructure;
using SufiChain.SufiPlatform.SufiForms.Forms;
using SufiChain.SufiPlatform.SufiForms.Forms.Dtos;
using SufiChain.SufiPlatform.SufiForms.Integration;
using SufiChain.SufiPlatform.SufiForms.Jobs;
using SufiChain.SufiPlatform.SufiForms.Jobs.Dtos;
using SufiChain.SufiPlatform.SufiForms.Permissions;
using SufiChain.SufiPlatform.UI.Layout;
using SufiChain.SufiPlatform.SufiForms.Records;
using SufiChain.SufiPlatform.SufiForms.Records.Dtos;

namespace SufiChain.SufiPlatform.SufiForms.Blazor.Pages;

public partial class DynamicFormRecordsPage : SufiFormsComponentBase
{
    [Parameter] public string? FormKey { get; set; }

    [Inject] protected IFormDefinitionIntegrationService FormDefinitionIntegrationService { get; set; } = default!;
    [Inject] protected IPageLayout PageLayout { get; set; } = default!;
    [Inject] protected IFormRecordAppService FormRecordAppService { get; set; } = default!;
    [Inject] protected IFormDataJobAppService FormDataJobAppService { get; set; } = default!;
    [Inject] protected IJSRuntime JsRuntime { get; set; } = default!;
    [Inject] protected NavigationManager NavigationManager { get; set; } = default!;

    protected List<FormDefinitionListItemDto> AvailableForms { get; set; } = [];
    protected FormDefinitionDto? ActiveDefinition { get; set; }

    protected string PublicSubmitUrl =>
        NavigationManager.BaseUri.TrimEnd('/') + "/forms/" + Uri.EscapeDataString(ActiveDefinition?.Key ?? ActiveFormKey);
    protected List<FormFieldDto> DisplayFields { get; set; } = [];
    protected string ActiveFormKey { get; set; } = string.Empty;

    protected List<FormRecordDto> Records { get; set; } = [];
    protected int PageIndex { get; set; }
    protected int PageSize { get; set; } = 20;
    protected long TotalCount { get; set; }

    protected Dictionary<string, object?> NewRecordValues { get; set; } = new();
    protected Guid CreateFormKey { get; set; } = Guid.NewGuid();
    protected Dictionary<string, object?> EditingRecordValues { get; set; } = new();
    protected Guid EditingRecordId { get; set; }
    protected FormRecordDto? PendingDeleteRecord { get; set; }
    protected bool IsSaving { get; set; }
    protected bool IsFormsLoading { get; set; } = true;
    protected bool IsLoadingJobs { get; set; }

    protected bool IsCreateRecordDialogOpen { get; set; }
    protected bool IsEditRecordDialogOpen { get; set; }
    private SbConfirmDialog? DeleteRecordConfirmDialog;
    protected bool IsExportDialogOpen { get; set; }
    protected bool IsImportDialogOpen { get; set; }
    protected bool IsJobHistoryOpen { get; set; }
    protected bool IsDataActionsMenuOpen { get; set; }
    protected bool IsFormSwitcherOpen { get; set; }

    protected bool HasCreatePermission { get; set; }
    protected bool HasEditPermission { get; set; }
    protected bool HasDeletePermission { get; set; }
    protected bool HasExportPermission { get; set; }
    protected bool HasImportPermission { get; set; }
    protected bool HasFormsPermission { get; set; }
    protected bool HasLiveChatSessionView { get; set; }
    protected Guid? EditingChatSessionId { get; set; }

    private const string LiveChatSessionViewPermission = "SufiHelpDesk.LiveChat.Sessions.View";

    protected List<FormDataJobDto> Jobs { get; set; } = [];
    protected Guid? ImportSourceFileItemId { get; set; }
    protected string? ImportUploadedFileName { get; set; }
    protected Guid ImportUploaderKey { get; set; } = Guid.NewGuid();

    protected bool IsHooshvareWidgetOpen { get; set; }
    protected FormsHooshvareMode ActiveHooshvareMode { get; set; } = FormsHooshvareMode.Analyst;

    protected override async Task OnInitializedAsync()
    {
        await SetPermissionsAsync();
        await LoadFormsAsync();

        if (!string.IsNullOrWhiteSpace(FormKey))
        {
            await OnFormSelectedAsync(FormKey, updateUrl: false);
        }
    }

    protected override async Task OnParametersSetAsync()
    {
        await base.OnParametersSetAsync();
        if (!string.IsNullOrWhiteSpace(FormKey) && FormKey != ActiveFormKey)
        {
            await OnFormSelectedAsync(FormKey, updateUrl: false);
        }
    }

    protected virtual Task OnFormPickedAsync(FormDefinitionListItemDto form)
        => OnFormSelectedAsync(form.Key, updateUrl: true);

    protected virtual async Task OnFormPickedFromSwitcherAsync(FormDefinitionListItemDto form)
    {
        IsFormSwitcherOpen = false;
        await OnFormSelectedAsync(form.Key, updateUrl: true);
    }

    protected virtual bool CanAcceptNewRecords =>
        ActiveDefinition?.PublishState == FormPublishState.Published &&
        ActiveDefinition.IsActive;

    protected virtual string? UnpublishedRecordReason =>
        CanAcceptNewRecords ? null : L["SufiForms:FormDefinitionNotPublished"].Value;

    protected virtual string ActiveFormDisplayName
    {
        get
        {
            var fromList = AvailableForms.FirstOrDefault(f =>
                string.Equals(f.Key, ActiveFormKey, StringComparison.Ordinal));
            if (fromList != null)
            {
                return string.IsNullOrWhiteSpace(fromList.DisplayName)
                    ? fromList.Key
                    : fromList.DisplayName;
            }

            if (ActiveDefinition != null && !string.IsNullOrWhiteSpace(ActiveDefinition.DisplayName))
            {
                return ActiveDefinition.DisplayName;
            }

            return ActiveFormKey;
        }
    }

    protected virtual async Task SetPermissionsAsync()
    {
        HasCreatePermission = await AuthorizationService.IsGrantedAsync(SufiFormsPermissions.Records.Create);
        HasEditPermission = await AuthorizationService.IsGrantedAsync(SufiFormsPermissions.Records.Edit);
        HasDeletePermission = await AuthorizationService.IsGrantedAsync(SufiFormsPermissions.Records.Delete);
        HasExportPermission = await AuthorizationService.IsGrantedAsync(SufiFormsPermissions.Records.Export);
        HasImportPermission = await AuthorizationService.IsGrantedAsync(SufiFormsPermissions.Records.Import);
        HasFormsPermission = await AuthorizationService.IsGrantedAsync(SufiFormsPermissions.Forms.Default);
        HasLiveChatSessionView = await AuthorizationService.IsGrantedAsync(LiveChatSessionViewPermission);
    }

    protected virtual async Task LoadFormsAsync()
    {
        IsFormsLoading = true;
        try
        {
            AvailableForms = await FormDefinitionIntegrationService.GetPublishedListAsync();
        }
        catch (Exception exception)
        {
            await HandleErrorAsync(exception);
        }
        finally
        {
            IsFormsLoading = false;
        }
    }

    protected virtual async Task OnFormSelectedAsync(string? key, bool updateUrl = true)
    {
        var nextKey = key ?? string.Empty;
        if (string.Equals(nextKey, ActiveFormKey, StringComparison.Ordinal) &&
            (string.IsNullOrWhiteSpace(nextKey) || ActiveDefinition != null))
        {
            if (updateUrl)
            {
                SyncFormRoute(nextKey);
            }

            return;
        }

        ActiveFormKey = nextKey;
        PageIndex = 0;
        Records = [];
        TotalCount = 0;
        DisplayFields = [];
        ActiveDefinition = null;

        if (updateUrl)
        {
            SyncFormRoute(ActiveFormKey);
        }

        if (string.IsNullOrWhiteSpace(ActiveFormKey))
        {
            return;
        }

        try
        {
            ActiveDefinition = await FormDefinitionIntegrationService.FindByKeyAsync(ActiveFormKey)
                ?? throw new Volo.Abp.BusinessException(SufiFormsErrorCodes.FormDefinitionNotFound)
                    .WithData("formKey", ActiveFormKey);
            (PageLayout as IPageTrail).SetEntity(ActiveFormDisplayName);
            DisplayFields = ActiveDefinition.Fields
                .Where(f => !IsLayoutType(f.FieldType))
                .Take(6)
                .ToList();
            await LoadRecordsAsync();
        }
        catch (Exception exception)
        {
            await HandleErrorAsync(exception);
        }
    }

    protected virtual void SyncFormRoute(string formKey)
    {
        var target = string.IsNullOrWhiteSpace(formKey)
            ? "/panel/forms/records"
            : $"/panel/forms/records/{Uri.EscapeDataString(formKey)}";

        var currentPath = "/" + NavigationManager
            .ToBaseRelativePath(NavigationManager.Uri)
            .Split('?', '#')[0]
            .Trim('/');
        var targetPath = target.TrimEnd('/');

        if (!string.Equals(currentPath, targetPath, StringComparison.OrdinalIgnoreCase))
        {
            NavigationManager.NavigateTo(target);
        }
    }

    protected virtual async Task LoadRecordsAsync()
    {
        if (string.IsNullOrWhiteSpace(ActiveFormKey)) return;

        IsLoading = true;
        try
        {
            var result = await FormRecordAppService.QueryAsync(ActiveFormKey, new FormQueryInput
            {
                SkipCount = PageIndex * PageSize,
                MaxResultCount = PageSize,
                SortDirection = "desc"
            });

            Records = result.Items.ToList();
            TotalCount = result.TotalCount;
        }
        catch (Exception exception)
        {
            await HandleErrorAsync(exception);
        }
        finally
        {
            IsLoading = false;
        }
    }

    protected virtual Task OnPageIndexChangedAsync(int pageIndex)
    {
        PageIndex = pageIndex;
        return LoadRecordsAsync();
    }

    protected virtual Task OnPageSizeChangedAsync(int pageSize)
    {
        PageSize = pageSize;
        PageIndex = 0;
        return LoadRecordsAsync();
    }

    protected virtual Task OpenCreateRecordDialogAsync()
    {
        if (!CanAcceptNewRecords)
        {
            return Task.CompletedTask;
        }

        ResetCreateForm();
        IsCreateRecordDialogOpen = true;
        return Task.CompletedTask;
    }

    protected virtual Task CloseCreateRecordDialogAsync()
    {
        IsCreateRecordDialogOpen = false;
        ResetCreateForm();
        return Task.CompletedTask;
    }

    protected virtual Task CreateRecordAsync()
        => CreateRecordInternalAsync(stayOpen: false);

    protected virtual Task CreateRecordAndNextAsync()
        => CreateRecordInternalAsync(stayOpen: true);

    protected virtual async Task CreateRecordInternalAsync(bool stayOpen)
    {
        if (string.IsNullOrWhiteSpace(ActiveFormKey) || !CanAcceptNewRecords) return;

        IsSaving = true;
        try
        {
            await FormRecordAppService.CreateAsync(ActiveFormKey, new CreateUpdateFormRecordDto
            {
                Values = NewRecordValues
            });

            await Message.SuccessAsync(L["SavedSuccessfully"]);
            await LoadRecordsAsync();

            if (stayOpen)
            {
                ResetCreateForm();
            }
            else
            {
                IsCreateRecordDialogOpen = false;
                ResetCreateForm();
            }
        }
        catch (Exception exception)
        {
            await HandleErrorAsync(exception);
        }
        finally
        {
            IsSaving = false;
        }
    }

    protected virtual void ResetCreateForm()
    {
        NewRecordValues = new Dictionary<string, object?>();
        CreateFormKey = Guid.NewGuid();
    }

    protected virtual Task OpenEditRecordDialogAsync(FormRecordDto record)
    {
        EditingRecordId = record.Id;
        EditingChatSessionId = ResolveChatSessionId(record);
        EditingRecordValues = new Dictionary<string, object?>(record.Values);
        IsEditRecordDialogOpen = true;
        return Task.CompletedTask;
    }

    protected virtual Task CloseEditRecordDialogAsync()
    {
        IsEditRecordDialogOpen = false;
        EditingRecordValues = new Dictionary<string, object?>();
        EditingRecordId = Guid.Empty;
        EditingChatSessionId = null;
        return Task.CompletedTask;
    }

    protected static Guid? ResolveChatSessionId(FormRecordDto record)
    {
        if (record.ChatSessionId is Guid sessionId && sessionId != Guid.Empty)
        {
            return sessionId;
        }

        return Guid.TryParse(record.ExternalReference, out var linked) && linked != Guid.Empty
            ? linked
            : null;
    }

    protected virtual async Task UpdateRecordAsync()
    {
        IsSaving = true;
        try
        {
            await FormRecordAppService.UpdateAsync(EditingRecordId, new CreateUpdateFormRecordDto
            {
                Values = EditingRecordValues
            });

            IsEditRecordDialogOpen = false;
            await Message.SuccessAsync(L["SavedSuccessfully"]);
            await LoadRecordsAsync();
        }
        catch (Exception exception)
        {
            await HandleErrorAsync(exception);
        }
        finally
        {
            IsSaving = false;
        }
    }

    protected virtual Task PromptDeleteRecordAsync(FormRecordDto record)
    {
        PendingDeleteRecord = record;
        DeleteRecordConfirmDialog?.Show();
        return Task.CompletedTask;
    }

    protected virtual Task CancelDeleteRecordAsync()
    {
        PendingDeleteRecord = null;
        return Task.CompletedTask;
    }

    protected virtual async Task DeleteRecordConfirmedAsync()
    {
        if (PendingDeleteRecord == null)
        {
            return;
        }

        IsSaving = true;
        try
        {
            await FormRecordAppService.DeleteAsync(PendingDeleteRecord.Id);
            await Message.SuccessAsync(L["DeletedSuccessfully"]);
            await CancelDeleteRecordAsync();
            await LoadRecordsAsync();
        }
        catch (Exception exception)
        {
            await HandleErrorAsync(exception);
        }
        finally
        {
            IsSaving = false;
        }
    }

    protected virtual Task OpenExportDialogAsync()
    {
        IsExportDialogOpen = true;
        return Task.CompletedTask;
    }

    protected virtual Task CloseExportDialogAsync()
    {
        IsExportDialogOpen = false;
        return Task.CompletedTask;
    }

    protected virtual Task CloseImportDialogAsync()
    {
        IsImportDialogOpen = false;
        ImportSourceFileItemId = null;
        ImportUploadedFileName = null;
        return Task.CompletedTask;
    }

    protected virtual Task CloseJobHistoryAsync()
    {
        IsJobHistoryOpen = false;
        return Task.CompletedTask;
    }

    protected virtual SbColor GetJobStatusColor(FormDataJobStatus status)
    {
        return status switch
        {
            FormDataJobStatus.Succeeded => SbColor.Success,
            FormDataJobStatus.Failed => SbColor.Danger,
            FormDataJobStatus.Running => SbColor.Info,
            FormDataJobStatus.Pending => SbColor.Warning,
            FormDataJobStatus.Cancelled => SbColor.Secondary,
            _ => SbColor.Default
        };
    }

    protected virtual async Task EnqueueExportAsync()
    {
        if (string.IsNullOrWhiteSpace(ActiveFormKey)) return;

        IsSaving = true;
        try
        {
            await FormDataJobAppService.EnqueueExportAsync(ActiveFormKey, new EnqueueExportJobDto());
            IsExportDialogOpen = false;
            await Message.SuccessAsync(L["Forms.ExportEnqueued"]);
        }
        catch (Exception exception)
        {
            await HandleErrorAsync(exception);
        }
        finally
        {
            IsSaving = false;
        }
    }

    protected virtual Task OpenImportDialogAsync()
    {
        if (!CanAcceptNewRecords)
        {
            return Task.CompletedTask;
        }

        ImportSourceFileItemId = null;
        ImportUploadedFileName = null;
        ImportUploaderKey = Guid.NewGuid();
        IsImportDialogOpen = true;
        return Task.CompletedTask;
    }

    protected virtual string GetImportFolderPath()
        => SufiFormsFileStructurePaths.Import(ActiveFormKey);

    protected virtual Task OnImportFileUploadedAsync(List<FileItemDto> uploadedFiles)
    {
        var file = uploadedFiles.LastOrDefault();
        if (file == null)
        {
            return Task.CompletedTask;
        }

        ImportSourceFileItemId = file.Id;
        ImportUploadedFileName = string.IsNullOrWhiteSpace(file.OriginalName) ? file.Name : file.OriginalName;
        return InvokeAsync(StateHasChanged);
    }

    protected virtual async Task DownloadImportTemplateAsync()
    {
        if (ActiveDefinition == null)
        {
            await Message.ErrorAsync(L["Forms.SelectFormPlaceholder"]);
            return;
        }

        var fieldNames = ActiveDefinition.Fields
            .Where(f => !IsLayoutType(f.FieldType))
            .Where(f => f.FieldType != FormFieldType.Password)
            .OrderBy(f => f.DisplayOrder)
            .Select(f => EscapeCsv(f.Name))
            .ToList();

        var header = string.Join(",", fieldNames.Prepend(EscapeCsv("Id")));
        var template = header + "\n";
        var bytes = Encoding.UTF8.GetBytes(template);
        var base64 = Convert.ToBase64String(bytes);
        var fileName = $"{ActiveFormKey}-import-template.csv";

        await JsRuntime.InvokeVoidAsync(
            "SufiBlazor.dataGrid.downloadFile",
            fileName,
            base64,
            MediaTypeNames.Text.Plain);
    }

    protected virtual async Task EnqueueImportAsync()
    {
        if (string.IsNullOrWhiteSpace(ActiveFormKey) || !CanAcceptNewRecords) return;

        if (ImportSourceFileItemId == null)
        {
            await Message.ErrorAsync(L["Forms.ImportFileRequired"]);
            return;
        }

        IsSaving = true;
        try
        {
            await FormDataJobAppService.EnqueueImportAsync(ActiveFormKey, new EnqueueImportJobDto
            {
                SourceFileItemId = ImportSourceFileItemId.Value
            });
            IsImportDialogOpen = false;
            ImportSourceFileItemId = null;
            ImportUploadedFileName = null;
            await Message.SuccessAsync(L["Forms.ImportEnqueued"]);
        }
        catch (Exception exception)
        {
            await HandleErrorAsync(exception);
        }
        finally
        {
            IsSaving = false;
        }
    }

    protected virtual async Task OpenJobHistoryAsync()
    {
        IsJobHistoryOpen = true;
        IsLoadingJobs = true;
        try
        {
            var result = await FormDataJobAppService.GetListAsync(new GetFormDataJobsInput
            {
                MaxResultCount = 50,
                FormKey = string.IsNullOrWhiteSpace(ActiveFormKey) ? null : ActiveFormKey
            });
            Jobs = result.Items.ToList();
        }
        catch (Exception exception)
        {
            await HandleErrorAsync(exception);
        }
        finally
        {
            IsLoadingJobs = false;
        }
    }

    protected virtual async Task CancelJobAsync(FormDataJobDto job)
    {
        try
        {
            await FormDataJobAppService.CancelAsync(job.Id);
            await Message.SuccessAsync(L["Forms.JobCancelled"]);
            await OpenJobHistoryAsync();
        }
        catch (Exception exception)
        {
            await HandleErrorAsync(exception);
        }
    }

    protected virtual Task ToggleHooshvareWidgetAsync()
    {
        IsHooshvareWidgetOpen = !IsHooshvareWidgetOpen;
        return Task.CompletedTask;
    }

    protected virtual Task OnHooshvareWidgetOpenChangedAsync(bool open)
    {
        IsHooshvareWidgetOpen = open;
        return Task.CompletedTask;
    }

    protected virtual Task OnHooshvareModeChangedAsync(FormsHooshvareMode mode)
    {
        ActiveHooshvareMode = mode;
        return Task.CompletedTask;
    }

    protected virtual string GetFieldDisplayValue(FormRecordDto record, FormFieldDto field)
    {
        return FormRecordLookupText.Format(record, field.Name);
    }

    protected static bool IsLayoutType(FormFieldType fieldType)
    {
        return fieldType is FormFieldType.Section or FormFieldType.Divider
            or FormFieldType.HelpText or FormFieldType.PageBreak
            or FormFieldType.WizardStep or FormFieldType.Columns;
    }

    protected static string EscapeCsv(string? value)
    {
        value ??= string.Empty;
        if (value.Contains('"') || value.Contains(',') || value.Contains('\n') || value.Contains('\r'))
        {
            return $"\"{value.Replace("\"", "\"\"")}\"";
        }

        return value;
    }
}
