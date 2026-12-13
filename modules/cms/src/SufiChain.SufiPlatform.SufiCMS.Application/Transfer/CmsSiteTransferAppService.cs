using System.IO.Compression;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.FileManager;
using SufiChain.SufiPlatform.SufiCMS.Localization;
using SufiChain.SufiPlatform.SufiCMS.Media;
using SufiChain.SufiPlatform.SufiCMS.Pages;
using SufiChain.SufiPlatform.SufiCMS.Permissions;
using SufiChain.SufiPlatform.SufiCMS.Site;
using Volo.Abp;
using Volo.Abp.Content;

namespace SufiChain.SufiPlatform.SufiCMS.Transfer;

[Authorize(CMSPermissions.SiteSettings.Default)]
public class CmsSiteTransferAppService : SufiApplicationService, ICmsSiteTransferAppService
{
    public const string ManifestEntry = "manifest.json";
    public const string StarterResourcePrefix = "SufiChain.SufiPlatform.SufiCMS.Transfer.StarterSites.";
    private const long MaxPackageBytes = 200L * 1024 * 1024;

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web) { WriteIndented = true };

    protected IPageRepository PageRepository { get; }
    protected ISiteSettingsRepository SiteSettingsRepository { get; }
    protected ICmsMediaUsageRepository MediaUsageRepository { get; }
    protected IFileStorageTrustedService FileStorage { get; }
    protected CmsMediaImporter MediaImporter { get; }
    protected CmsSiteSettingsProvider SiteSettingsProvider { get; }
    protected CmsPageDraftService DraftService { get; }
    protected CmsPagePublisher Publisher { get; }
    protected CmsQuotaService QuotaService { get; }

    public CmsSiteTransferAppService(
        IPageRepository pageRepository,
        ISiteSettingsRepository siteSettingsRepository,
        ICmsMediaUsageRepository mediaUsageRepository,
        IFileStorageTrustedService fileStorage,
        CmsMediaImporter mediaImporter,
        CmsSiteSettingsProvider siteSettingsProvider,
        CmsPageDraftService draftService,
        CmsPagePublisher publisher,
        CmsQuotaService quotaService)
    {
        PageRepository = pageRepository;
        SiteSettingsRepository = siteSettingsRepository;
        MediaUsageRepository = mediaUsageRepository;
        FileStorage = fileStorage;
        MediaImporter = mediaImporter;
        SiteSettingsProvider = siteSettingsProvider;
        DraftService = draftService;
        Publisher = publisher;
        QuotaService = quotaService;
        LocalizationResource = typeof(SufiCMSResource);
        ObjectMapperContext = typeof(SufiCMSApplicationModule);
    }

    [Authorize(CMSPermissions.SiteTransfer.Default)]
    public virtual async Task<IRemoteStreamContent> ExportAsync()
    {
        var settings = await SiteSettingsProvider.GetOrCreateAsync();
        var pages = await PageRepository.GetFilteredListAsync(new PageListFilter(), "slug");
        var slugById = pages.ToDictionary(p => p.Id, p => p.Slug);

        var package = new CmsSitePackage
        {
            ExportedAt = Clock.Now,
            Site = new CmsSitePackageSite
            {
                DesignTokens = settings.DesignTokens,
                DesignNotes = settings.DesignNotes,
                AllowPageLevelStyles = settings.AllowPageLevelStyles,
                Css = settings.DraftCss,
                Js = settings.DraftJs,
                ExternalStylesheets = settings.GetExternalStylesheets().ToList(),
                ExternalScripts = settings.GetExternalScripts().ToList(),
                DefaultCulture = settings.DefaultCulture,
                Cultures = settings.GetEnabledCultures().ToList(),
                HeaderSlug = settings.HeaderPartialId.HasValue ? slugById.GetValueOrDefault(settings.HeaderPartialId.Value) : null,
                FooterSlug = settings.FooterPartialId.HasValue ? slugById.GetValueOrDefault(settings.FooterPartialId.Value) : null,
                NotFoundSlug = settings.NotFoundPageId.HasValue ? slugById.GetValueOrDefault(settings.NotFoundPageId.Value) : null
            },
            Pages = pages.Select(p => new CmsSitePackagePage
            {
                Kind = p.Kind,
                Slug = p.Slug,
                DefaultCulture = p.DefaultCulture,
                TemplateSlug = p.TemplateId.HasValue ? slugById.GetValueOrDefault(p.TemplateId.Value) : null,
                IsSectionTemplate = p.IsSectionTemplate,
                ShowInNavigation = p.ShowInNavigation,
                NavigationOrder = p.NavigationOrder,
                ShowBreadcrumb = p.ShowBreadcrumb,
                Variants = p.Variants.Select(v => new CmsSitePackageVariant
                {
                    Culture = v.Culture,
                    Title = v.Title,
                    Excerpt = v.Excerpt,
                    Html = v.DraftHtml,
                    Css = v.DraftCss,
                    Js = v.DraftJs,
                    MetaTitle = v.MetaTitle,
                    MetaDescription = v.MetaDescription,
                    NoIndex = v.NoIndex,
                    CoverImageFileId = v.CoverImageFileId,
                    OgImageFileId = v.OgImageFileId
                }).ToList()
            }).ToList()
        };

        var fileIds = new HashSet<Guid>();
        foreach (var page in pages)
        {
            foreach (var usage in await MediaUsageRepository.GetListByPageAsync(page.Id))
            {
                fileIds.Add(usage.FileId);
            }
        }

        var output = new MemoryStream();
        using (var zip = new ZipArchive(output, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var fileId in fileIds)
            {
                var reference = await FileStorage.FindAsync(fileId);
                if (reference == null)
                {
                    continue;
                }

                var content = await FileStorage.GetContentAsync(fileId);
                var entryName = $"media/{fileId:N}/{SafeName(content.FileName)}";
                await using (var entry = zip.CreateEntry(entryName, CompressionLevel.Optimal).Open())
                {
                    await entry.WriteAsync(content.Content);
                }

                package.Media.Add(new CmsSitePackageMedia { Id = fileId, FileName = content.FileName, MimeType = content.MimeType, Entry = entryName });
            }

            await using var manifest = zip.CreateEntry(ManifestEntry, CompressionLevel.Optimal).Open();
            await JsonSerializer.SerializeAsync(manifest, package, JsonOptions);
        }

        output.Position = 0;
        return new RemoteStreamContent(output, $"site-{Clock.Now:yyyyMMdd-HHmm}.zip", "application/zip");
    }

    [Authorize(CMSPermissions.SiteTransfer.Default)]
    [Authorize(CMSPermissions.Pages.Create)]
    public virtual async Task<CmsSiteImportResultDto> ImportAsync(IRemoteStreamContent package)
    {
        await using var buffer = new MemoryStream();
        await package.GetStream().CopyToAsync(buffer);
        if (buffer.Length == 0 || buffer.Length > MaxPackageBytes)
        {
            throw new BusinessException(CMSErrorCodes.ImportPackageInvalid);
        }

        buffer.Position = 0;
        try
        {
            using var zip = new ZipArchive(buffer, ZipArchiveMode.Read);
            var manifestEntry = zip.GetEntry(ManifestEntry) ?? throw new BusinessException(CMSErrorCodes.ImportPackageInvalid);
            CmsSitePackage manifest;
            await using (var stream = manifestEntry.Open())
            {
                manifest = await JsonSerializer.DeserializeAsync<CmsSitePackage>(stream, JsonOptions)
                           ?? throw new BusinessException(CMSErrorCodes.ImportPackageInvalid);
            }

            return await ImportPackageAsync(manifest, entryName =>
            {
                var entry = zip.GetEntry(entryName);
                if (entry == null || entry.Length > CMSConsts.MaxMediaFileSizeBytes)
                {
                    return null;
                }

                using var stream = entry.Open();
                using var copy = new MemoryStream();
                stream.CopyTo(copy);
                return copy.ToArray();
            }, overwriteExisting: false);
        }
        catch (InvalidDataException)
        {
            throw new BusinessException(CMSErrorCodes.ImportPackageInvalid);
        }
        catch (JsonException)
        {
            throw new BusinessException(CMSErrorCodes.ImportPackageInvalid);
        }
    }

    public virtual Task<List<CmsStarterSiteDto>> GetStarterSitesAsync()
    {
        var starters = GetStarterKeys()
            .Select(key => (Key: key, Package: ReadStarter(key)))
            .Where(x => x.Package != null)
            .Select(x => new CmsStarterSiteDto
            {
                Key = x.Key,
                Name = L["StarterSite:" + x.Key + ":Name"],
                Description = L["StarterSite:" + x.Key + ":Description"],
                PageTitles = x.Package!.Pages
                    .Where(p => p.Kind is PageKind.Page or PageKind.Post && !p.IsSectionTemplate)
                    .Select(p => p.Variants.FirstOrDefault()?.Title ?? p.Slug)
                    .ToList()
            })
            .ToList();

        return Task.FromResult(starters);
    }

    [Authorize(CMSPermissions.Pages.Create)]
    public virtual async Task<CmsSiteImportResultDto> InstallStarterSiteAsync(string key)
    {
        var package = GetStarterKeys().Contains(key, StringComparer.Ordinal) ? ReadStarter(key) : null;
        if (package == null)
        {
            throw new BusinessException(CMSErrorCodes.ImportPackageInvalid).WithData("key", key);
        }

        // Starters replace the seeded pages on a new site; content stays in draft until published.
        return await ImportPackageAsync(package, _ => null, overwriteExisting: true);
    }

    protected virtual async Task<CmsSiteImportResultDto> ImportPackageAsync(CmsSitePackage package, Func<string, byte[]?> readEntry, bool overwriteExisting)
    {
        if (package.Version > CmsSitePackage.CurrentVersion)
        {
            throw new BusinessException(CMSErrorCodes.ImportPackageInvalid).WithData("version", package.Version);
        }

        var result = new CmsSiteImportResultDto();
        var settings = await SiteSettingsProvider.GetOrCreateAsync();
        var canEditScripts = await AuthorizationService.IsGrantedAsync(CMSPermissions.Pages.EditScripts);

        var mediaMap = new Dictionary<Guid, Guid>();
        foreach (var media in package.Media)
        {
            var bytes = readEntry(media.Entry);
            if (bytes == null)
            {
                result.Warnings.Add(L["Transfer:MediaMissing", media.FileName]);
                continue;
            }

            try
            {
                var reference = await MediaImporter.ImportBytesAsync(bytes, media.FileName, media.MimeType, CMSConsts.MediaUploadsFolder, media.Alt);
                mediaMap[media.Id] = reference.Id;
                result.MediaImported++;
            }
            catch (BusinessException)
            {
                result.Warnings.Add(L["Transfer:MediaRejected", media.FileName]);
            }
        }

        if (await AuthorizationService.IsGrantedAsync(CMSPermissions.SiteSettings.EditDesignSystem))
        {
            var js = package.Site.Js;
            if (!string.IsNullOrWhiteSpace(js) && !canEditScripts)
            {
                result.Warnings.Add(L["Transfer:ScriptsSkipped"]);
                js = settings.DraftJs;
            }

            if (!string.IsNullOrWhiteSpace(package.Site.DesignTokens))
            {
                settings.SetDesignSystem(package.Site.DesignTokens, package.Site.DesignNotes, package.Site.AllowPageLevelStyles);
            }

            settings.SetDraftAssets(RemapMedia(package.Site.Css, mediaMap) ?? settings.DraftCss, js);
            if (canEditScripts)
            {
                settings.SetExternalUrls(package.Site.ExternalStylesheets, package.Site.ExternalScripts);
            }

            await SiteSettingsRepository.UpdateAsync(settings, autoSave: true);
        }
        else
        {
            result.Warnings.Add(L["Transfer:DesignSkipped"]);
        }

        var imported = new Dictionary<string, Page>(StringComparer.Ordinal);
        foreach (var source in package.Pages.Where(p => !string.IsNullOrWhiteSpace(p.Slug)))
        {
            var variants = source.Variants.Where(v => settings.IsCultureEnabled(v.Culture)).ToList();
            if (variants.Count == 0 && source.Variants.Count > 0)
            {
                var fallback = source.Variants.FirstOrDefault(v => v.Culture == source.DefaultCulture) ?? source.Variants[0];
                variants.Add(new CmsSitePackageVariant
                {
                    Culture = settings.DefaultCulture,
                    Title = fallback.Title,
                    Excerpt = fallback.Excerpt,
                    Html = fallback.Html,
                    Css = fallback.Css,
                    Js = fallback.Js,
                    MetaTitle = fallback.MetaTitle,
                    MetaDescription = fallback.MetaDescription,
                    NoIndex = fallback.NoIndex,
                    CoverImageFileId = fallback.CoverImageFileId,
                    OgImageFileId = fallback.OgImageFileId
                });
            }

            if (variants.Count == 0)
            {
                result.PagesSkipped++;
                continue;
            }

            var page = await PageRepository.FindBySlugAsync(source.Slug, source.Kind, includeDetails: true);
            if (page != null && !overwriteExisting)
            {
                result.PagesSkipped++;
                result.Warnings.Add(L["Transfer:PageExists", source.Slug]);
                continue;
            }

            if (page == null)
            {
                await QuotaService.EnsureCanCreatePageAsync(source.Kind);
                var defaultCulture = variants.Any(v => v.Culture == settings.DefaultCulture) ? settings.DefaultCulture : variants[0].Culture;
                page = new Page(GuidGenerator.Create(), source.Kind, source.Slug, defaultCulture, CurrentTenant.Id, CurrentUser.Id);
                await PageRepository.InsertAsync(page, autoSave: true);
                result.PagesCreated++;
            }

            page.SetSectionTemplate(source.IsSectionTemplate);
            page.SetNavigation(source.ShowInNavigation, source.NavigationOrder);
            page.SetBreadcrumb(source.ShowBreadcrumb);

            foreach (var sourceVariant in variants)
            {
                var variant = page.AddVariant(GuidGenerator.Create(), sourceVariant.Culture, string.IsNullOrWhiteSpace(sourceVariant.Title) ? source.Slug : sourceVariant.Title);
                variant.SetTitle(string.IsNullOrWhiteSpace(sourceVariant.Title) ? source.Slug : sourceVariant.Title);
                variant.SetSummary(sourceVariant.Excerpt, Remap(sourceVariant.CoverImageFileId, mediaMap));
                variant.SetSeo(sourceVariant.MetaTitle, sourceVariant.MetaDescription, Remap(sourceVariant.OgImageFileId, mediaMap), null, sourceVariant.NoIndex);

                var js = sourceVariant.Js;
                if (!string.IsNullOrWhiteSpace(js) && !canEditScripts)
                {
                    result.Warnings.Add(L["Transfer:PageScriptsSkipped", source.Slug]);
                    js = variant.DraftJs;
                }

                await DraftService.SaveAsync(
                    page,
                    variant,
                    RemapMedia(sourceVariant.Html, mediaMap) ?? string.Empty,
                    RemapMedia(sourceVariant.Css, mediaMap),
                    js,
                    PageRevisionSource.Import);
            }

            imported[source.Slug] = page;
        }

        foreach (var source in package.Pages.Where(p => p.TemplateSlug != null && imported.ContainsKey(p.Slug)))
        {
            var page = imported[source.Slug];
            var template = imported.GetValueOrDefault(source.TemplateSlug!)
                           ?? await PageRepository.FindBySlugAsync(source.TemplateSlug!, PageKind.Template, includeDetails: false);
            if (template != null && template.Id != page.Id)
            {
                page.SetTemplate(template.Id);
                await PageRepository.UpdateAsync(page, autoSave: true);
            }
        }

        // Partials used by the layout must be live for the header/footer to render.
        var header = FindImported(imported, package.Site.HeaderSlug);
        var footer = FindImported(imported, package.Site.FooterSlug);
        var notFound = FindImported(imported, package.Site.NotFoundSlug);
        foreach (var partial in new[] { header, footer }.Where(p => p != null))
        {
            await Publisher.PublishAsync(partial!, null, checkPermissions: false);
        }

        settings.SetLayout(header?.Id ?? settings.HeaderPartialId, footer?.Id ?? settings.FooterPartialId, settings.NavigationMenuId);
        settings.SetStatusPages(notFound?.Id ?? settings.NotFoundPageId, settings.ErrorPageId);
        await SiteSettingsRepository.UpdateAsync(settings, autoSave: true);
        await Publisher.PublishSiteChangedAsync();
        return result;
    }

    protected virtual IReadOnlyList<string> GetStarterKeys()
    {
        return typeof(CmsSiteTransferAppService).Assembly.GetManifestResourceNames()
            .Where(n => n.StartsWith(StarterResourcePrefix, StringComparison.Ordinal) && n.EndsWith(".json", StringComparison.Ordinal))
            .Select(n => n[StarterResourcePrefix.Length..^".json".Length])
            .OrderBy(n => n)
            .ToList();
    }

    protected virtual CmsSitePackage? ReadStarter(string key)
    {
        using var stream = typeof(CmsSiteTransferAppService).Assembly.GetManifestResourceStream(StarterResourcePrefix + key + ".json");
        return stream == null ? null : JsonSerializer.Deserialize<CmsSitePackage>(stream, JsonOptions);
    }

    private static Page? FindImported(Dictionary<string, Page> imported, string? slug) =>
        slug != null && imported.TryGetValue(slug, out var page) ? page : null;

    private static Guid? Remap(Guid? id, IReadOnlyDictionary<Guid, Guid> map) =>
        id.HasValue && map.TryGetValue(id.Value, out var mapped) ? mapped : null;

    private static string? RemapMedia(string? content, IReadOnlyDictionary<Guid, Guid> map)
    {
        if (string.IsNullOrEmpty(content) || map.Count == 0)
        {
            return content;
        }

        foreach (var (oldId, newId) in map)
        {
            content = content.Replace(CMSConsts.MediaUrlPrefix + oldId.ToString("D"), CMSConsts.MediaUrlPrefix + newId.ToString("D"), StringComparison.OrdinalIgnoreCase);
        }

        return content;
    }

    private static string SafeName(string fileName)
    {
        var name = Path.GetFileName(fileName);
        return string.IsNullOrWhiteSpace(name) ? "file" : string.Concat(name.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '-' : c));
    }
}
