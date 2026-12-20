using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.Logging;
using Microsoft.AspNetCore.Components.Forms;
using SufiChain.SufiPlatform.SufiCMS;
using SufiChain.SufiPlatform.SufiCMS.Blazor.Components.Hooshvare;
using SufiChain.SufiPlatform.SufiCMS.Html;
using SufiChain.SufiPlatform.SufiCMS.Pages;
using SufiChain.SufiPlatform.SufiCMS.Permissions;
using SufiChain.SufiPlatform.SufiCMS.Site;
using SufiChain.SufiPlatform.SufiCom.Chat.Composer;
using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiCMS.Blazor.Pages;

/// <summary>
/// One content list: pages, posts, templates, partials, or section templates.
/// </summary>
public partial class CmsContentList : CMSComponentBase
{
    [Inject] protected IPageAppService PageAppService { get; set; } = default!;
    [Inject] protected ISiteSettingsAppService SiteSettingsAppService { get; set; } = default!;
    [Inject] protected NavigationManager Navigation { get; set; } = default!;
    [Inject] protected CmsHooshvareConversationFactory ConversationFactory { get; set; } = default!;

    [Parameter] public PageKind Kind { get; set; } = PageKind.Page;

    /// <summary>When true, the list is section-template partials. Otherwise those partials are excluded.</summary>
    [Parameter] public bool SectionTemplates { get; set; }

    protected List<PageListItemDto> Items { get; set; } = [];
    protected bool LoadFailed { get; set; }
    protected long TotalCount { get; set; }
    protected int PageIndex { get; set; }
    protected int PageSize { get; set; } = 20;

    protected string? Filter { get; set; }
    protected PageStatus? StatusFilter { get; set; }
    protected PageReviewStatus? ReviewFilter { get; set; }

    protected bool CanCreate { get; set; }
    protected bool CanDelete { get; set; }

    protected SiteSettingsDto? Site { get; set; }

    protected static SiteSettingsDto ToSite(CmsPageListDefaultsDto defaults) => new()
    {
        DefaultCulture = defaults.DefaultCulture,
        OnboardingCompleted = defaults.OnboardingCompleted,
        EnabledCultures = defaults.EnabledCultures
    };
    protected List<SectionTemplateDto> SectionTemplatesList { get; set; } = [];

    protected bool IsCreateOpen { get; set; }
    protected CreatePageDto NewPage { get; set; } = new();
    protected HashSet<Guid> SelectedTemplateIds { get; } = [];
    private readonly CmsNewPageSlugSync _newPageSlug = new();
    private CancellationTokenSource? _slugDebounce;
    protected bool SlugEdited => _newPageSlug.Edited;
    private readonly CmsCreateGate _saveGate = new();
    protected bool IsSaving => _saveGate.IsBusy;
    protected int CreateStep { get; set; }
    protected bool WriteWithHooshvare { get; set; } = true;
    protected string? CreateBrief { get; set; }
    protected string? WriteError { get; set; }

    private Guid? _createdId;
    private CmsCreateAndEditSession _createSession = new();
    private CmsHooshvareConversation? _wizardConversation;

    protected string WizardHooshvareKey =>
        Kind == PageKind.Post ? SufiCMSHooshvareKeys.Writer : SufiCMSHooshvareKeys.SiteBuilder;

    protected bool IsDuplicateOpen { get; set; }
    protected PageListItemDto? DuplicateSource { get; set; }
    protected DuplicatePageDto DuplicateInput { get; set; } = new();

    protected static readonly PageStatus[] Statuses = Enum.GetValues<PageStatus>();
    protected static readonly PageReviewStatus[] ReviewStatuses = Enum.GetValues<PageReviewStatus>();

    protected string ListKey => Kind switch
    {
        PageKind.Post => "Post",
        PageKind.Template => "Template",
        PageKind.Partial when SectionTemplates => "SectionTemplate",
        PageKind.Partial => "Partial",
        _ => "Page"
    };

    protected bool CanStartFromSections =>
        Kind is PageKind.Page or PageKind.Template && SectionTemplatesList.Count > 0;

    protected string SlugHelpKey =>
        Kind is PageKind.Page or PageKind.Post ? "CmsPages:SlugHelp" : "CmsList:SlugHelp:Internal";

    protected override async Task OnInitializedAsync()
    {
        IsLoading = true;
        var createGrant = IsGrantedAsync(CMSPermissions.Pages.Create);
        var deleteGrant = IsGrantedAsync(CMSPermissions.Pages.Delete);
        try
        {
            await Task.WhenAll(createGrant, deleteGrant);
            CanCreate = await createGrant;
            CanDelete = await deleteGrant;
        }
        catch (Exception exception)
        {
            await HandleErrorAsync(exception);
        }

        try
        {
            Site = ToSite(await PageAppService.GetListDefaultsAsync());
            if (Kind == PageKind.Page && Site is { OnboardingCompleted: false } && await IsGrantedAsync(CMSPermissions.SiteSettings.Default))
            {
                IsLoading = false;
                Navigation.NavigateTo(CmsUi.OnboardingRoute);
                return;
            }
        }
        catch (Exception exception)
        {
            Logger.LogWarning(exception, "CMS list defaults could not be loaded.");
        }

        await LoadAsync();
    }

    protected virtual async Task LoadAsync()
    {
        IsLoading = true;
        LoadFailed = false;
        try
        {
            var result = await PageAppService.GetListAsync(new GetPagesInput
            {
                Filter = string.IsNullOrWhiteSpace(Filter) ? null : Filter.Trim(),
                Kind = Kind,
                Status = StatusFilter,
                ReviewStatus = ReviewFilter,
                IsSectionTemplate = SectionTemplates,
                SkipCount = PageIndex * PageSize,
                MaxResultCount = PageSize
            });
            Items = result.Items.ToList();
            TotalCount = result.TotalCount;
        }
        catch (Exception exception)
        {
            LoadFailed = true;
            Items = [];
            TotalCount = 0;
            Logger.LogWarning(exception, "CMS list could not be loaded.");
        }
        finally
        {
            IsLoading = false;
        }
    }

    protected Task ApplyFiltersAsync()
    {
        PageIndex = 0;
        return LoadAsync();
    }

    protected Task OnPageIndexChangedAsync(int index)
    {
        PageIndex = index;
        return LoadAsync();
    }

    protected Task OnPageSizeChangedAsync(int size)
    {
        PageSize = size;
        PageIndex = 0;
        return LoadAsync();
    }

    protected async Task OnStatusFilterChangedAsync(PageStatus? status)
    {
        StatusFilter = status;
        await ApplyFiltersAsync();
    }

    protected async Task OnReviewFilterChangedAsync(PageReviewStatus? status)
    {
        ReviewFilter = status;
        await ApplyFiltersAsync();
    }

    protected void OpenEditor(PageListItemDto item) => Navigation.NavigateTo(EditorUrl(item.Id));

    protected string EditorUrl(Guid id)
    {
        if (SectionTemplates)
        {
            return CmsUi.SectionTemplateEditor(id);
        }

        if (Kind is PageKind.Template or PageKind.Partial)
        {
            return CmsUi.PageEditor(id);
        }

        return CmsUi.WorkplacePageEditor(id);
    }

    protected bool IsLockedByOther(PageListItemDto item) =>
        CmsUi.IsLockedByOther(item.EditLockUserId, item.EditLockExpiresAt, CurrentUser.Id);

    protected async Task OpenCreateAsync()
    {
        try
        {
            Site ??= ToSite(await PageAppService.GetListDefaultsAsync());
            SectionTemplatesList = Kind is PageKind.Page or PageKind.Template
                ? await PageAppService.GetSectionTemplatesAsync()
                : [];
        }
        catch (Exception exception)
        {
            await HandleErrorAsync(exception);
            return;
        }

        NewPage = new CreatePageDto
        {
            Kind = Kind,
            Culture = Site.DefaultCulture,
            IsSectionTemplate = SectionTemplates
        };
        SelectedTemplateIds.Clear();
        CancelSlugDebounce();
        _newPageSlug.Reset();
        CreateStep = 0;
        WriteWithHooshvare = true;
        CreateBrief = null;
        WriteError = null;
        _createdId = null;
        _createSession.Reset();
        _wizardConversation = null;
        IsCreateOpen = true;
    }

    protected void SetWriteWithHooshvare(bool write)
    {
        WriteWithHooshvare = write;
        if (!write && CreateStep > 1)
        {
            CreateStep = 1;
        }
    }

    protected void BackCreateStep()
    {
        if (CreateStep == 0 || IsSaving)
        {
            return;
        }

        WriteError = null;
        CreateStep--;
    }

    protected async Task NextCreateStepAsync()
    {
        if (CreateStep == 0)
        {
            if (WriteWithHooshvare && string.IsNullOrWhiteSpace(CreateBrief))
            {
                await Message.WarnAsync(L["CmsWizard:BriefRequired"]);
                return;
            }

            CreateStep = 1;
            return;
        }

        if (!WriteWithHooshvare && !HasCreateIdentity())
        {
            await Message.WarnAsync(L["CmsPages:TitleAndSlugRequired"]);
            return;
        }

        if (!WriteWithHooshvare)
        {
            await CreateOrOpenAsync();
            return;
        }

        CreateStep = 2;
    }

    protected async Task CreateOrOpenAsync()
    {
        EnsureCreateSlug();
        if (!HasCreateIdentity())
        {
            await Message.WarnAsync(L["CmsPages:TitleAndSlugRequired"]);
            return;
        }

        if (_createdId.HasValue)
        {
            IsCreateOpen = false;
            Navigation.NavigateTo(EditorUrl(_createdId.Value));
            return;
        }

        await CreateAsync();
    }

    protected Task OnCreateKeyDown(KeyboardEventArgs args)
    {
        if (!CmsCreateGate.AcceptsCreateShortcut(CreateStep, WriteWithHooshvare, IsSaving, args.Key, args.ShiftKey))
        {
            return Task.CompletedTask;
        }

        return CreateOrOpenAsync();
    }

    protected async Task WriteCreatedItemAsync()
    {
        if (!BeginSave())
        {
            return;
        }

        WriteError = null;
        try
        {
            var hooshvareChoosesName = !HasCreateIdentity();
            Guid? pageId = _createdId;
            if (!hooshvareChoosesName)
            {
                pageId = await EnsureCreatedAsync();
            }

            _wizardConversation ??= ConversationFactory.Create(WizardHooshvareKey);
            var culture = string.IsNullOrWhiteSpace(NewPage.Culture) ? Site?.DefaultCulture : NewPage.Culture;
            var context = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                [SufiCMSHooshvareKeys.Context.Surface] = SufiCMSHooshvareKeys.Context.Surfaces.ContentWizard,
                [SufiCMSHooshvareKeys.Context.PageKind] = Kind.ToString()
            };
            if (pageId.HasValue)
            {
                context[SufiCMSHooshvareKeys.Context.PageId] = pageId.Value.ToString("D");
            }

            if (SectionTemplates)
            {
                context[SufiCMSHooshvareKeys.Context.IsSectionTemplate] = "true";
            }

            if (!string.IsNullOrWhiteSpace(culture))
            {
                context[SufiCMSHooshvareKeys.Context.Culture] = culture;
            }

            var sent = await _wizardConversation.SendAsync(
                new ChatComposerSendRequest { Body = BuildWriteMessage(pageId.HasValue) },
                context,
                ex => CmsHooshvareTurnPolicy.TurnFailureText(ex, key => L[key].Value, "CmsWizard:WriteFailed"));
            if (sent && _wizardConversation.CreatedPageId is null)
            {
                await _wizardConversation.SendAsync(
                    new ChatComposerSendRequest { Body = L["CmsWizard:SaveDraftRetry"] },
                    context,
                    ex => CmsHooshvareTurnPolicy.TurnFailureText(ex, key => L[key].Value, "CmsWizard:WriteFailed"));
            }

            if (_wizardConversation.CreatedPageId is Guid createdId)
            {
                _createdId = createdId;
                IsCreateOpen = false;
                Navigation.NavigateTo(EditorUrl(createdId));
                return;
            }

            WriteError = L["CmsWizard:WriteFailed"];
        }
        catch (Exception exception)
        {
            if (_wizardConversation?.CreatedPageId is Guid createdId)
            {
                _createdId = createdId;
            }

            WriteError = L["CmsWizard:WriteFailed"];
            await HandleErrorAsync(exception);
        }
        finally
        {
            EndSave();
        }
    }

    private bool BeginSave()
    {
        if (!_saveGate.TryEnter())
        {
            return false;
        }

        StateHasChanged();
        return true;
    }

    private void EndSave()
    {
        _saveGate.Exit();
        StateHasChanged();
    }

    private bool HasCreateIdentity() =>
        !string.IsNullOrWhiteSpace(NewPage.Title) && !string.IsNullOrWhiteSpace(NewPage.Slug);

    private void EnsureCreateSlug()
    {
        CancelSlugDebounce();
        if (_newPageSlug.Edited || !string.IsNullOrWhiteSpace(NewPage.Slug) || string.IsNullOrWhiteSpace(NewPage.Title))
        {
            return;
        }

        NewPage.Slug = CmsUi.Slugify(NewPage.Title);
    }

    private async Task<Guid> EnsureCreatedAsync()
    {
        if (_createdId.HasValue)
        {
            return _createdId.Value;
        }

        AssignSectionTemplates();
        var created = await PageAppService.CreateAsync(NewPage);
        _createdId = created.Id;
        return created.Id;
    }

    private void AssignSectionTemplates()
    {
        NewPage.SectionTemplateIds = SectionTemplatesList
            .Where(template => SelectedTemplateIds.Contains(template.Id))
            .Select(template => template.Id)
            .ToList();
    }

    private string BuildWriteMessage(bool itemExists)
    {
        var kind = Kind.ToString();
        var brief = CreateBrief?.Trim();
        if (!itemExists)
        {
            var title = string.IsNullOrWhiteSpace(NewPage.Title) ? string.Empty : NewPage.Title;
            var slug = string.IsNullOrWhiteSpace(NewPage.Slug) ? string.Empty : NewPage.Slug;
            return string.Format(L["CmsWizard:WritePromptChooseName"], kind, title, slug, brief);
        }

        return string.Format(L["CmsWizard:WritePrompt"], NewPage.Title, kind, brief);
    }

    protected async Task OnNewTitleChanged(string? title)
    {
        NewPage.Title = title ?? string.Empty;
        var generation = _newPageSlug.BeginTitleChange();
        if (generation < 0)
        {
            return;
        }

        CancelSlugDebounce();
        var debounce = new CancellationTokenSource();
        _slugDebounce = debounce;
        try
        {
            await Task.Delay(CmsNewPageSlugSync.DebounceMilliseconds, debounce.Token);
            var slug = _newPageSlug.Apply(generation, NewPage.Title);
            if (slug == null)
            {
                return;
            }

            NewPage.Slug = slug;
            await InvokeAsync(StateHasChanged);
        }
        catch (OperationCanceledException)
        {
        }
    }

    protected void OnNewSlugFocused()
    {
        _newPageSlug.MarkEdited();
        CancelSlugDebounce();
    }

    protected void OnNewSlugChanged(string? slug)
    {
        NewPage.Slug = slug ?? string.Empty;
        _newPageSlug.MarkEdited();
        CancelSlugDebounce();
    }

    private void CancelSlugDebounce()
    {
        if (_slugDebounce == null)
        {
            return;
        }

        _slugDebounce.Cancel();
        _slugDebounce.Dispose();
        _slugDebounce = null;
    }

    protected void ToggleTemplate(Guid id, bool selected)
    {
        if (selected)
        {
            SelectedTemplateIds.Add(id);
        }
        else
        {
            SelectedTemplateIds.Remove(id);
        }
    }

    protected async Task ImportSectionAsync(InputFileChangeEventArgs args)
    {
        var file = args.File;
        if (!BeginSave())
        {
            return;
        }

        try
        {
            if (file.Size > CMSConsts.MaxHtmlLength)
            {
                throw new BusinessException(CMSErrorCodes.HtmlSectionTooLarge).WithData("max", CMSConsts.MaxHtmlLength);
            }

            await using var stream = file.OpenReadStream(maxAllowedSize: CMSConsts.MaxHtmlLength);
            var html = await CmsHtmlSectionText.ReadAllTextAsync(stream);
            var created = await PageAppService.ImportSectionTemplateAsync(new ImportSectionTemplateDto
            {
                Html = html,
                FileName = file.Name
            });
            await Message.SuccessAsync(L["CmsSections:Imported"]);
            Navigation.NavigateTo(CmsUi.PageEditor(created.Id));
        }
        catch (IOException)
        {
            await HandleErrorAsync(new BusinessException(CMSErrorCodes.HtmlSectionTooLarge).WithData("max", CMSConsts.MaxHtmlLength));
        }
        catch (Exception exception)
        {
            await HandleErrorAsync(exception);
        }
        finally
        {
            EndSave();
        }
    }

    protected async Task CreateAsync()
    {
        EnsureCreateSlug();
        if (string.IsNullOrWhiteSpace(NewPage.Title) || string.IsNullOrWhiteSpace(NewPage.Slug))
        {
            await Message.WarnAsync(L["CmsPages:TitleAndSlugRequired"]);
            return;
        }

        if (!BeginSave())
        {
            return;
        }

        try
        {
            AssignSectionTemplates();
            await _createSession.CompleteAsync(
                async () =>
                {
                    var created = await PageAppService.CreateAsync(NewPage);
                    _createdId = created.Id;
                    return created.Id;
                },
                id =>
                {
                    IsCreateOpen = false;
                    Navigation.NavigateTo(EditorUrl(id));
                    return Task.CompletedTask;
                });
            if (_createSession.OpenError != null)
            {
                await Message.ErrorAsync(L["CmsPages:OpenEditorFailed"]);
            }
        }
        catch (Exception exception)
        {
            await HandleErrorAsync(exception);
        }
        finally
        {
            EndSave();
        }
    }

    protected void OpenDuplicate(PageListItemDto item)
    {
        DuplicateSource = item;
        DuplicateInput = new DuplicatePageDto
        {
            Slug = CmsUi.Slugify(item.Slug + "-copy"),
            Title = string.Format(L["CmsPages:CopyOf"], item.Title)
        };
        IsDuplicateOpen = true;
    }

    protected async Task DuplicateAsync()
    {
        if (DuplicateSource == null || !BeginSave())
        {
            return;
        }

        try
        {
            var copy = await PageAppService.DuplicateAsync(DuplicateSource.Id, DuplicateInput);
            IsDuplicateOpen = false;
            Navigation.NavigateTo(EditorUrl(copy.Id));
        }
        catch (Exception exception)
        {
            await HandleErrorAsync(exception);
        }
        finally
        {
            EndSave();
        }
    }

    protected async Task DeleteAsync(PageListItemDto item)
    {
        if (!await Message.ConfirmAsync(string.Format(L["CmsPages:DeleteConfirm"], item.Title)))
        {
            return;
        }

        try
        {
            await PageAppService.DeleteAsync(item.Id);
            await Message.SuccessAsync(L["DeletedSuccessfully"]);
            await LoadAsync();
        }
        catch (Exception exception)
        {
            await HandleErrorAsync(exception);
        }
    }
}
