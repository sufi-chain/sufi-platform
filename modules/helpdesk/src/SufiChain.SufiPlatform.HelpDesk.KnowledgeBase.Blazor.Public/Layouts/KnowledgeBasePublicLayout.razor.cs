using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Localization;
using KbPublicPath = SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.KbPublicPath;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Projects;
using SufiChain.SufiPlatform.HelpDesk.Projects;
using SufiChain.SufiPlatform.UI.Branding;
using Volo.Abp.Domain.Entities;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Layouts;

public partial class KnowledgeBasePublicLayout : LayoutComponentBase, IHandleEvent, IDisposable
{
    [Inject] protected NavigationManager NavigationManager { get; set; } = default!;
    [Inject] protected IServiceProvider ServiceProvider { get; set; } = default!;
    [Inject] protected IKBProjectAppService ProjectAppService { get; set; } = default!;

    private KBPublicProjectDto? _project;
    private string _query = string.Empty;
    private int _loadVersion;

    private IStringLocalizer<KnowledgeBaseResource> L =>
        ServiceProvider.GetRequiredService<IStringLocalizer<KnowledgeBaseResource>>();

    private string ActiveLanguage =>
        KbPublicPath.LanguageOf(NavigationManager.Uri)
        ?? _project?.DefaultLanguage
        ?? "en";

    private string DocumentLanguage =>
        KbPublicPath.TryGetDocumentCulture(NavigationManager.Uri, out var culture) && !string.IsNullOrWhiteSpace(culture.Name)
            ? culture.Name
            : ActiveLanguage;

    private string TextDirection =>
        _project?.Languages.FirstOrDefault(language =>
            string.Equals(language.LanguageCode, ActiveLanguage, StringComparison.OrdinalIgnoreCase))?.Direction == LanguageDirection.RTL
        || (KbPublicPath.TryGetDocumentCulture(NavigationManager.Uri, out var culture) && culture.IsRightToLeft)
            ? "rtl"
            : "ltr";

    private IReadOnlyList<HelpDeskProjectLanguageDto> Languages => _project?.Languages ?? [];

    private string? LogoUrl => ServiceProvider.GetService<IBrandingProvider>()?.LogoUrl;

    private string BrandName =>
        _project?.Name
        ?? ServiceProvider.GetService<IBrandingProvider>()?.AppName
        ?? L["KnowledgeBase"].Value;

    private string HomeHref =>
        string.IsNullOrWhiteSpace(_project?.Slug)
            ? "/kb"
            : $"/kb/{_project.Slug}/{ActiveLanguage}";

    private string? SearchAction =>
        string.IsNullOrWhiteSpace(_project?.Slug)
            ? null
            : $"/kb/{_project.Slug}/{ActiveLanguage}/search";

    protected override void OnInitialized()
    {
        NavigationManager.LocationChanged += OnLocationChanged;
    }

    protected override async Task OnParametersSetAsync()
    {
        await LoadAsync();
    }

    private void OnLocationChanged(object? sender, LocationChangedEventArgs args)
    {
        _ = InvokeAsync(async () =>
        {
            await LoadAsync();
            await InvokeAsync(StateHasChanged);
        });
    }

    private async Task LoadAsync()
    {
        var version = ++_loadVersion;
        var uri = NavigationManager.ToAbsoluteUri(NavigationManager.Uri);
        _query = QueryValue(uri.Query, "q") ?? string.Empty;
        KBPublicProjectDto? project = null;
        try
        {
            project = await ResolveProjectAsync(KbPublicPath.ProjectKeyOf(uri.AbsolutePath));
        }
        catch (Exception)
        {
            project = null;
        }

        if (version != _loadVersion)
        {
            return;
        }

        _project = project is { IsActive: true, IsKnowledgeBasePublic: true } ? project : null;
    }

    private async Task<KBPublicProjectDto?> ResolveProjectAsync(string? key)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                return await ProjectAppService.GetDefaultPublicAsync();
            }

            if (Guid.TryParse(key, out var id))
            {
                return await ProjectAppService.GetPublicAsync(id);
            }

            return await ProjectAppService.GetPublicBySlugAsync(key);
        }
        catch (EntityNotFoundException)
        {
            return null;
        }
    }

    private string LanguageHref(string languageCode)
    {
        if (string.IsNullOrWhiteSpace(_project?.Slug))
        {
            return "/kb";
        }

        // HDK-11: keep article/category/search under the new language instead of dropping to home.
        return KbPublicPath.WithLanguage(NavigationManager.Uri, languageCode, _project.Slug);
    }

    private static string? QueryValue(string query, string name)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return null;
        }

        foreach (var pair in query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var parts = pair.Split('=', 2);
            if (string.Equals(Uri.UnescapeDataString(parts[0]), name, StringComparison.OrdinalIgnoreCase))
            {
                return parts.Length > 1 ? Uri.UnescapeDataString(parts[1].Replace("+", " ")) : string.Empty;
            }
        }

        return null;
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

    public void Dispose()
    {
        NavigationManager.LocationChanged -= OnLocationChanged;
    }
}
