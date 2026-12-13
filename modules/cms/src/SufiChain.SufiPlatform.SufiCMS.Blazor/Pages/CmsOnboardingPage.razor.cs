using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.Branding.Branding;
using SufiChain.SufiPlatform.FileManager.FileItems;
using SufiChain.SufiPlatform.SufiCMS.Blazor.Components.Hooshvare;
using SufiChain.SufiPlatform.SufiCMS.PendingActions;
using SufiChain.SufiPlatform.SufiCMS.Permissions;
using SufiChain.SufiPlatform.SufiCMS.Site;
using SufiChain.SufiPlatform.SufiCMS.Transfer;

namespace SufiChain.SufiPlatform.SufiCMS.Blazor.Pages;

/// <summary>
/// First-run wizard. Branding is saved immediately; starter install, AI drafts and URL imports stay as
/// drafts or confirmation cards until the user accepts them.
/// </summary>
public partial class CmsOnboardingPage : CMSComponentBase
{
    [Inject] protected ISiteSettingsAppService SiteSettingsAppService { get; set; } = default!;
    [Inject] protected ICmsSiteTransferAppService TransferAppService { get; set; } = default!;
    [Inject] protected ITenantBrandingAppService BrandingAppService { get; set; } = default!;
    [Inject] protected NavigationManager Navigation { get; set; } = default!;

    protected int Step { get; set; }
    protected string BusinessName { get; set; } = string.Empty;
    protected string BusinessType { get; set; } = string.Empty;
    protected string? PrimaryColor { get; set; }
    protected Guid? LogoFileId { get; set; }
    protected string StartMode { get; set; } = "starter";
    protected string? ImportUrl { get; set; }
    protected List<CmsStarterSiteDto> Starters { get; set; } = [];
    protected string? SelectedStarter { get; set; }

    protected void OnSelectedStarterChanged(string value)
    {
        SelectedStarter = value;
    }
    protected bool CanCreate { get; private set; }
    protected bool CanEditDesign { get; private set; }
    protected bool Busy { get; private set; }

    private CmsAssistantWidget? _assistant;
    private bool _assistantOpen;

    protected string? LogoUrl => LogoFileId is { } id ? CmsUrls.Media(id) : null;

    protected IReadOnlyList<string> AssistantShortcuts =>
        CmsHooshvareShortcuts.For(SufiCMSHooshvareKeys.SiteBuilder, L,
            SufiCMSHooshvareKeys.Shortcuts.SiteBuilder.ProposeDesignSystem);

    protected override async Task OnInitializedAsync()
    {
        CanCreate = await IsGrantedAsync(CMSPermissions.Pages.Create);
        CanEditDesign = await IsGrantedAsync(CMSPermissions.SiteSettings.EditDesignSystem);
        try
        {
            var branding = await BrandingAppService.GetAsync();
            BusinessName = branding.AppName ?? string.Empty;
            PrimaryColor = branding.ThemeColor;
            Starters = await TransferAppService.GetStarterSitesAsync();
            SelectedStarter = Starters.FirstOrDefault()?.Key;
        }
        catch (Exception exception)
        {
            await HandleErrorAsync(exception);
        }
    }

    protected IDictionary<string, string> BuildAssistantContext()
    {
        var context = new Dictionary<string, string>
        {
            ["businessName"] = BusinessName.Trim(),
            ["businessType"] = BusinessType.Trim(),
            [SufiCMSHooshvareKeys.Context.Operation] = StartMode
        };
        if (!string.IsNullOrWhiteSpace(PrimaryColor))
        {
            context["primaryColor"] = PrimaryColor.Trim();
        }

        if (!string.IsNullOrWhiteSpace(ImportUrl))
        {
            context["importUrl"] = ImportUrl.Trim();
        }

        return context;
    }

    protected Task OnAssistantActionResolvedAsync(CmsPendingActionDto action)
    {
        StateHasChanged();
        return Task.CompletedTask;
    }

    protected async Task NextAsync()
    {
        if (Step == 0 && string.IsNullOrWhiteSpace(BusinessName))
        {
            await Message.WarnAsync(L["CmsOnboarding:NameRequired"]);
            return;
        }

        if (Step == 0 || Step == 1)
        {
            await SaveBrandingAsync();
        }

        Step = Math.Min(Step + 1, 3);
    }

    protected void Back() => Step = Math.Max(Step - 1, 0);

    protected async Task SaveBrandingAsync()
    {
        try
        {
            var current = await BrandingAppService.GetAsync();
            await BrandingAppService.UpdateAsync(new UpdateTenantBrandingDto
            {
                AppName = BusinessName.Trim(),
                LogoUrl = LogoUrl ?? current.LogoUrl,
                LogoReverseUrl = current.LogoReverseUrl,
                Favicon = current.Favicon,
                Copyright = current.Copyright,
                AccountWelcomeMessage = current.AccountWelcomeMessage,
                AccountBackgroundUrl = current.AccountBackgroundUrl,
                ThemeColor = string.IsNullOrWhiteSpace(PrimaryColor) ? current.ThemeColor : PrimaryColor.Trim(),
                PanelLayout = current.PanelLayout
            });

            if (CanEditDesign)
            {
                var site = await SiteSettingsAppService.GetAsync();
                var notes = string.IsNullOrWhiteSpace(site.DesignNotes)
                    ? string.Empty
                    : site.DesignNotes.Trim() + Environment.NewLine;
                var identity = string.Join(" · ", new[] { BusinessName.Trim(), BusinessType.Trim() }.Where(s => s.Length > 0));
                if (identity.Length > 0 && notes.IndexOf(identity, StringComparison.OrdinalIgnoreCase) < 0)
                {
                    await SiteSettingsAppService.UpdateDesignSystemAsync(new UpdateDesignSystemDto
                    {
                        DesignTokens = string.IsNullOrWhiteSpace(site.DesignTokens) ? "{}" : site.DesignTokens,
                        DesignNotes = (notes + identity).Trim(),
                        AllowPageLevelStyles = site.AllowPageLevelStyles
                    });
                }
            }
        }
        catch (Exception exception)
        {
            await HandleErrorAsync(exception);
        }
    }

    protected void OnLogoUploaded(List<FileItemDto> files)
    {
        var file = files.FirstOrDefault();
        if (file != null)
        {
            LogoFileId = file.Id;
        }
    }

    protected async Task InstallStarterAsync()
    {
        if (string.IsNullOrWhiteSpace(SelectedStarter) || !CanCreate)
        {
            return;
        }

        var starter = Starters.FirstOrDefault(s => s.Key == SelectedStarter);
        if (starter == null || !await Message.ConfirmAsync(string.Format(L["CmsOnboarding:InstallConfirm"], starter.Name)))
        {
            return;
        }

        Busy = true;
        try
        {
            var result = await TransferAppService.InstallStarterSiteAsync(starter.Key);
            await Message.SuccessAsync(string.Format(L["CmsOnboarding:Installed"], result.PagesCreated, result.PagesSkipped));
            foreach (var warning in result.Warnings.Take(5))
            {
                await Message.WarnAsync(warning);
            }

            Step = 3;
        }
        catch (Exception exception)
        {
            await HandleErrorAsync(exception);
        }
        finally
        {
            Busy = false;
        }
    }

    protected Task AskBuildAsync()
    {
        var prompt = string.Format(L["CmsOnboarding:BuildPrompt"],
            string.IsNullOrWhiteSpace(BusinessType) ? "business" : BusinessType.Trim(),
            BusinessName.Trim());
        return AskAssistantAsync(prompt);
    }

    protected Task AskImportAsync()
    {
        if (string.IsNullOrWhiteSpace(ImportUrl) || !Uri.TryCreate(ImportUrl.Trim(), UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp))
        {
            return Message.WarnAsync(L["CMS:ImportUrlInvalid"]);
        }

        return AskAssistantAsync(string.Format(L["CmsOnboarding:ImportPrompt"], uri));
    }

    private async Task AskAssistantAsync(string prompt)
    {
        _assistantOpen = true;
        StateHasChanged();
        await Task.Yield();
        if (_assistant != null)
        {
            await _assistant.AskAsync(prompt);
        }
    }

    protected async Task FinishAsync()
    {
        try
        {
            await SiteSettingsAppService.CompleteOnboardingAsync();
            Navigation.NavigateTo(CmsUi.PagesRoute);
        }
        catch (Exception exception)
        {
            await HandleErrorAsync(exception);
        }
    }

    protected async Task SkipAsync()
    {
        try
        {
            await SiteSettingsAppService.CompleteOnboardingAsync();
            Navigation.NavigateTo(CmsUi.PagesRoute);
        }
        catch (Exception exception)
        {
            await HandleErrorAsync(exception);
        }
    }
}
