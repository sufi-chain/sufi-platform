using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.Data;
using SufiChain.SufiPlatform.FileManager.Configuration;
using SufiChain.SufiPlatform.FileManager.FileStructures;
using SufiChain.SufiPlatform.FileManager.FileTypes;
using SufiChain.SufiPlatform.FileManager.Localization;
using SufiChain.SufiPlatform.UI.Blazor;
using Volo.Abp;
using Volo.Abp.Authorization;
using AbpFeatureChecker = Volo.Abp.Features.IFeatureChecker;
using RequiresFeatureAttribute = Volo.Abp.Features.RequiresFeatureAttribute;

namespace SufiChain.SufiPlatform.FileManager.Blazor;

/// <summary>
/// Base class for Blazor components in the File Manager module.
/// Provides module localization via FileManagerResource.
/// </summary>
public abstract class FileManagerComponentBase : SufiComponentBase
{
    protected FileManagerComponentBase()
    {
        LocalizationResource = typeof(SufiFileManagerResource);
    }

    protected override async Task OnInitializedAsync()
    {
        await EnsureRequiredFeaturesAsync();
        await base.OnInitializedAsync();
    }

    /// <summary>
    /// Pages declare <see cref="RequiresFeatureAttribute"/>. The application-service interceptor
    /// does not run for Blazor routes, so the page checks the same attribute before it loads.
    /// </summary>
    protected virtual async Task EnsureRequiredFeaturesAsync()
    {
        var features = GetType()
            .GetCustomAttributes(inherit: true)
            .OfType<RequiresFeatureAttribute>()
            .SelectMany(attribute => attribute.Features)
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        if (features.Length == 0)
        {
            return;
        }

        var checker = ScopedServices.GetRequiredService<AbpFeatureChecker>();
        var results = await checker.IsEnabledAsync(features);
        foreach (var feature in features)
        {
            if (!results.TryGetValue(feature, out var enabled) || !enabled)
            {
                throw new AbpAuthorizationException(code: Volo.Abp.Features.AbpFeatureErrorCodes.FeatureIsNotEnabled)
                    .WithData("FeatureName", feature);
            }
        }
    }

    protected async Task NotifyOperationFailedAsync(Exception exception, string localizationKey)
    {
        Logger.LogError(exception, "File Manager UI operation failed: {LocalizationKey}", localizationKey);
        if (exception is BusinessException business && !string.IsNullOrWhiteSpace(business.Code))
        {
            var text = L[business.Code].Value;
            if (business.Data != null)
            {
                foreach (System.Collections.DictionaryEntry entry in business.Data)
                {
                    text = text.Replace("{" + entry.Key + "}", entry.Value?.ToString() ?? string.Empty, StringComparison.Ordinal);
                }
            }

            await Notify.ErrorAsync(text);
            return;
        }

        if (exception is UserFriendlyException friendly)
        {
            await Notify.ErrorAsync(friendly.Message);
            return;
        }

        if (exception is AbpAuthorizationException)
        {
            await Notify.ErrorAsync(L["OperationNotPermitted"]);
            return;
        }

        await Notify.ErrorAsync(L[localizationKey]);
    }

    protected string ResolveBusinessText(string resourceName, string? keyOrText, string fallback = "")
    {
        return FileStructureLocalizationHelper.ResolveText(
            StringLocalizerFactory,
            resourceName,
            keyOrText,
            string.IsNullOrWhiteSpace(fallback) ? keyOrText ?? string.Empty : fallback);
    }

    protected string ResolveStructureText(FileStructureDto structure)
    {
        return ResolveStructureText(
            structure.Key,
            structure.DisplayName,
            structure.LocalizationResourceName);
    }

    protected string ResolveStructureText(
        string structureKey,
        string? displayNameKey,
        string? localizationResourceName = null)
    {
        var resourceName = localizationResourceName
            ?? Configuration.FileStructureLocalizationRegistry.GetResourceName(structureKey);
        var key = string.IsNullOrWhiteSpace(displayNameKey)
            ? BusinessLocalizationKeys.FileStructureDisplayName(structureKey)
            : displayNameKey;

        return ResolveBusinessText(resourceName, key, structureKey);
    }

    protected string ResolveStructureDisplayName(string structureKey, string? storedKeyOrText = null)
    {
        var seededKey = BusinessLocalizationKeys.FileStructureDisplayName(structureKey);
        if (!string.IsNullOrWhiteSpace(structureKey) &&
            (string.IsNullOrWhiteSpace(storedKeyOrText) ||
             !FileStructureLocalizationHelper.IsBusinessLocalizationKey(storedKeyOrText)))
        {
            var localized = ResolveStructureText(structureKey, seededKey, null);
            if (!string.IsNullOrWhiteSpace(localized) &&
                !string.Equals(localized, structureKey, StringComparison.Ordinal) &&
                !string.Equals(localized, seededKey, StringComparison.Ordinal))
            {
                return localized;
            }
        }

        return ResolveStructureText(structureKey, storedKeyOrText, null);
    }

    protected string ResolveFolderDisplayName(
        string? structureKey,
        string? name,
        bool isStructureFolder,
        string? localizationResourceName = null)
    {
        if (isStructureFolder && !string.IsNullOrWhiteSpace(structureKey))
        {
            return ResolveStructureDisplayName(structureKey, name);
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            return string.Empty;
        }

        if (!string.IsNullOrWhiteSpace(localizationResourceName) &&
            FileStructureLocalizationHelper.IsBusinessLocalizationKey(name))
        {
            return ResolveBusinessText(localizationResourceName, name, name);
        }

        if (!string.IsNullOrWhiteSpace(structureKey) &&
            FileStructureLocalizationHelper.IsBusinessLocalizationKey(name))
        {
            var resourceName = FileStructureLocalizationRegistry.GetResourceName(structureKey);
            return ResolveBusinessText(resourceName, name, name);
        }

        return name;
    }

    protected string ResolveStructureDescription(string structureKey, string? storedDescriptionKey)
    {
        if (string.IsNullOrWhiteSpace(storedDescriptionKey))
        {
            return string.Empty;
        }

        var resourceName = FileStructureLocalizationRegistry.GetResourceName(structureKey);
        return ResolveBusinessText(resourceName, storedDescriptionKey, storedDescriptionKey);
    }

    protected string ResolveStructureDescription(FileStructureDto structure)
    {
        var resourceName = structure.LocalizationResourceName
            ?? Configuration.FileStructureLocalizationRegistry.GetResourceName(structure.Key);
        var key = FileStructureDescriptionResolve.KeyToLocalize(structure.Key, structure.Description);
        if (string.IsNullOrWhiteSpace(key))
        {
            return string.Empty;
        }

        var localized = ResolveBusinessText(resourceName, key, string.Empty);
        if (!string.IsNullOrWhiteSpace(localized) &&
            !string.Equals(localized, key, StringComparison.Ordinal))
        {
            return localized;
        }

        return FileStructureLocalizationHelper.IsBusinessLocalizationKey(structure.Description)
            ? localized
            : structure.Description ?? string.Empty;
    }

    protected string ResolveStructureText(FileStructureDefaultDto config)
    {
        return ResolveStructureText(
            config.Key,
            config.DisplayName,
            config.LocalizationResourceName);
    }

    protected string FormatFileType(FileType fileType) => fileType switch
    {
        FileType.Image => L["FileTypeImage"],
        FileType.Video => L["FileTypeVideo"],
        FileType.Audio => L["FileTypeAudio"],
        FileType.Document => L["FileTypeDocument"],
        _ => L["FileItem"]
    };

    protected string ResolveStructureDescription(FileStructureDefaultDto config)
    {
        if (string.IsNullOrWhiteSpace(config.Description))
        {
            return string.Empty;
        }

        var resourceName = config.LocalizationResourceName
            ?? Configuration.FileStructureLocalizationRegistry.GetResourceName(config.Key);

        return ResolveBusinessText(
            resourceName,
            config.Description,
            config.Description);
    }
}