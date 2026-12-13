using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.SufiCMS.Html;
using SufiChain.SufiPlatform.SufiCMS.Localization;
using SufiChain.SufiPlatform.SufiCMS.Pages;
using SufiChain.SufiPlatform.SufiCMS.Permissions;
using Volo.Abp;
using Volo.Abp.Localization;

namespace SufiChain.SufiPlatform.SufiCMS.Site;

[Authorize(CMSPermissions.SiteSettings.Default)]
public class SiteSettingsAppService : SufiApplicationService, ISiteSettingsAppService
{
    protected ISiteSettingsRepository Repository { get; }
    protected CmsSiteSettingsProvider Provider { get; }
    protected CmsPageDraftService DraftService { get; }
    protected CmsPagePublisher Publisher { get; }
    protected CmsQuotaService QuotaService { get; }
    protected ILanguageProvider LanguageProvider { get; }

    public SiteSettingsAppService(
        ISiteSettingsRepository repository,
        CmsSiteSettingsProvider provider,
        CmsPageDraftService draftService,
        CmsPagePublisher publisher,
        CmsQuotaService quotaService,
        ILanguageProvider languageProvider)
    {
        Repository = repository;
        Provider = provider;
        DraftService = draftService;
        Publisher = publisher;
        QuotaService = quotaService;
        LanguageProvider = languageProvider;
        LocalizationResource = typeof(SufiCMSResource);
        ObjectMapperContext = typeof(SufiCMSApplicationModule);
    }

    public virtual async Task<SiteSettingsDto> GetAsync()
    {
        return await MapAsync(await Provider.GetOrCreateAsync());
    }

    public virtual async Task<List<CmsCultureDto>> GetAvailableCulturesAsync()
    {
        var languages = await LanguageProvider.GetLanguagesAsync();
        return languages
            .Select(l => ToCulture(l.CultureName, l.DisplayName))
            .GroupBy(c => c.Name, StringComparer.OrdinalIgnoreCase)
            .Select(g => g.First())
            .OrderBy(c => c.DisplayName)
            .ToList();
    }

    [Authorize(CMSPermissions.SiteSettings.EditDesignSystem)]
    public virtual async Task<SiteSettingsDto> UpdateAssetsAsync(UpdateSiteAssetsDto input)
    {
        var settings = await Provider.GetOrCreateAsync();
        await DraftService.EnsureScriptPermissionAsync(settings.DraftJs, input.Js);
        var externalScriptsChanged = !settings.GetExternalScripts().SequenceEqual(Clean(input.ExternalScriptUrls));
        if (externalScriptsChanged)
        {
            await CheckPolicyAsync(CMSPermissions.Pages.EditScripts);
        }

        settings.SetDraftAssets(input.Css, input.Js);
        settings.SetExternalUrls(Clean(input.ExternalStylesheetUrls), Clean(input.ExternalScriptUrls));
        await Repository.UpdateAsync(settings, autoSave: true);
        await DraftService.RecordRevisionAsync(null, CmsPageDraftService.SiteRevisionCulture, string.Empty, settings.DraftCss, settings.DraftJs, PageRevisionSource.Manual);

        if (externalScriptsChanged)
        {
            // External URLs are not draft-versioned; they apply to the live site immediately.
            await Publisher.PublishSiteChangedAsync();
        }

        return await MapAsync(settings);
    }

    [Authorize(CMSPermissions.Pages.Publish)]
    public virtual async Task<SiteSettingsDto> PublishAssetsAsync()
    {
        var settings = await Provider.GetOrCreateAsync();
        if (settings.DraftScriptDiffersFromPublished())
        {
            await CheckPolicyAsync(CMSPermissions.Pages.EditScripts);
        }

        settings.PublishAssets(CmsHtml.Hash(settings.DraftCss, settings.DraftJs), Clock.Now);
        await Repository.UpdateAsync(settings, autoSave: true);
        await DraftService.RecordRevisionAsync(null, CmsPageDraftService.SiteRevisionCulture, string.Empty, settings.DraftCss, settings.DraftJs, PageRevisionSource.Publish);
        await Publisher.PublishSiteChangedAsync();
        return await MapAsync(settings);
    }

    [Authorize(CMSPermissions.SiteSettings.EditDesignSystem)]
    public virtual async Task<SiteSettingsDto> DiscardAssetsDraftAsync()
    {
        var settings = await Provider.GetOrCreateAsync();
        if (SiteAssetDiscard.RequiresEditScripts(settings))
        {
            await CheckPolicyAsync(CMSPermissions.Pages.EditScripts);
        }

        var (css, js) = SiteAssetDiscard.Apply(settings);
        await Repository.UpdateAsync(settings, autoSave: true);
        await DraftService.RecordRevisionAsync(
            null,
            CmsPageDraftService.SiteRevisionCulture,
            string.Empty,
            css,
            js,
            PageRevisionSource.Manual,
            allowMerge: false);
        return await MapAsync(settings);
    }

    [Authorize(CMSPermissions.SiteSettings.EditDesignSystem)]
    public virtual async Task<SiteSettingsDto> UpdateDesignSystemAsync(UpdateDesignSystemDto input)
    {
        CmsStyleGuard.ReadTokenNames(input.DesignTokens);
        var settings = await Provider.GetOrCreateAsync();
        settings.SetDesignSystem(input.DesignTokens, input.DesignNotes, input.AllowPageLevelStyles);
        await Repository.UpdateAsync(settings, autoSave: true);
        await Publisher.PublishSiteChangedAsync();
        return await MapAsync(settings);
    }

    public virtual async Task<SiteSettingsDto> UpdateLayoutAsync(UpdateSiteLayoutDto input)
    {
        var settings = await Provider.GetOrCreateAsync();
        settings.SetLayout(input.HeaderPartialId, input.FooterPartialId, input.NavigationMenuId);
        await Repository.UpdateAsync(settings, autoSave: true);
        await Publisher.PublishSiteChangedAsync();
        return await MapAsync(settings);
    }

    public virtual async Task<SiteSettingsDto> UpdateCulturesAsync(UpdateSiteCulturesDto input)
    {
        var cultures = input.EnabledCultures
            .Append(input.DefaultCulture)
            .Where(c => !string.IsNullOrWhiteSpace(c))
            .Select(c => c.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        await QuotaService.EnsureCultureCountAllowedAsync(cultures.Count);

        var available = (await GetAvailableCulturesAsync()).Select(c => c.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var unknown = cultures.FirstOrDefault(c => !available.Contains(c));
        if (unknown != null)
        {
            throw new BusinessException(CMSErrorCodes.CultureNotEnabled).WithData("culture", unknown);
        }

        var settings = await Provider.GetOrCreateAsync();
        settings.SetCultures(input.DefaultCulture.Trim(), cultures);
        await Repository.UpdateAsync(settings, autoSave: true);
        await Publisher.PublishSiteChangedAsync();
        return await MapAsync(settings);
    }

    public virtual async Task<SiteSettingsDto> UpdateGeneralAsync(UpdateSiteGeneralDto input)
    {
        var settings = await Provider.GetOrCreateAsync();
        settings.SetLayout(settings.HeaderPartialId, settings.FooterPartialId, input.NavigationMenuId);
        settings.SetStatusPages(input.NotFoundPageId, input.ErrorPageId);
        settings.SetPrivacy(input.CookieConsentEnabled);
        settings.SetDelivery(Clean(input.DeliveryCorsOrigins), input.SharePreviewTtlHours);
        if (input.PublicHosts != null)
        {
            settings.SetPublicHosts(input.PublicHosts);
        }
        await Repository.UpdateAsync(settings, autoSave: true);
        await Publisher.PublishSiteChangedAsync();
        return await MapAsync(settings);
    }

    public virtual Task<CmsAiUsageDto> GetAiUsageAsync() => QuotaService.GetUsageAsync();

    public virtual async Task CompleteOnboardingAsync()
    {
        var settings = await Provider.GetOrCreateAsync();
        settings.CompleteOnboarding();
        await Repository.UpdateAsync(settings, autoSave: true);
    }

    protected virtual async Task<SiteSettingsDto> MapAsync(SiteSettings settings)
    {
        var available = (await GetAvailableCulturesAsync()).ToDictionary(c => c.Name, StringComparer.OrdinalIgnoreCase);
        return new SiteSettingsDto
        {
            Id = settings.Id,
            CreationTime = settings.CreationTime,
            CreatorId = settings.CreatorId,
            LastModificationTime = settings.LastModificationTime,
            LastModifierId = settings.LastModifierId,
            DraftCss = settings.DraftCss,
            DraftJs = settings.DraftJs,
            PublishedCss = settings.PublishedCss,
            PublishedJs = settings.PublishedJs,
            PublishedHash = settings.PublishedHash,
            PublishedAt = settings.PublishedAt,
            HasUnpublishedAssets = !string.Equals(settings.DraftCss ?? string.Empty, settings.PublishedCss ?? string.Empty, StringComparison.Ordinal)
                                   || settings.DraftScriptDiffersFromPublished(),
            ExternalStylesheetUrls = settings.GetExternalStylesheets().ToList(),
            ExternalScriptUrls = settings.GetExternalScripts().ToList(),
            HeaderPartialId = settings.HeaderPartialId,
            FooterPartialId = settings.FooterPartialId,
            NavigationMenuId = settings.NavigationMenuId,
            DesignTokens = settings.DesignTokens,
            DesignNotes = settings.DesignNotes,
            AllowPageLevelStyles = settings.AllowPageLevelStyles,
            DefaultCulture = settings.DefaultCulture,
            EnabledCultures = settings.GetEnabledCultures()
                .Select(c => available.TryGetValue(c, out var known) ? known : ToCulture(c, null))
                .ToList(),
            NotFoundPageId = settings.NotFoundPageId,
            ErrorPageId = settings.ErrorPageId,
            CookieConsentEnabled = settings.CookieConsentEnabled,
            DeliveryCorsOrigins = settings.GetDeliveryCorsOrigins().ToList(),
            PublicHosts = settings.GetPublicHosts().ToList(),
            SharePreviewTtlHours = settings.SharePreviewTtlHours,
            OnboardingCompleted = settings.OnboardingCompleted
        };
    }

    protected static CmsCultureDto ToCulture(string name, string? displayName)
    {
        string resolved;
        try
        {
            resolved = displayName ?? CultureInfo.GetCultureInfo(name).NativeName;
        }
        catch (CultureNotFoundException)
        {
            resolved = name;
        }

        return new CmsCultureDto { Name = name, DisplayName = resolved, IsRightToLeft = SiteSettings.IsRightToLeft(name) };
    }

    protected static List<string> Clean(IEnumerable<string>? values)
    {
        return (values ?? Enumerable.Empty<string>())
            .Where(v => !string.IsNullOrWhiteSpace(v))
            .Select(v => v.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }
}
