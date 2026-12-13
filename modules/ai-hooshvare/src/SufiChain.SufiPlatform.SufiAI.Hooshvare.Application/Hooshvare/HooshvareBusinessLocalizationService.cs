using System.Globalization;
using Microsoft.Extensions.Localization;
using SufiChain.SufiPlatform.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Localization;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

public class HooshvareBusinessLocalizationService : ITransientDependency
{
    protected IStringLocalizerFactory StringLocalizerFactory { get; }

    public HooshvareBusinessLocalizationService(IStringLocalizerFactory stringLocalizerFactory)
    {
        StringLocalizerFactory = stringLocalizerFactory;
    }

    public virtual string ResolveDisplayName(HooshvareDefinition definition)
    {
        return ResolveBusinessText(
            definition.DisplayName,
            definition.LocalizationResourceName,
            definition.Key);
    }

    public virtual string ResolveSystemPrompt(HooshvareDefinition definition)
    {
        return ResolveBusinessText(
            definition.SystemPrompt,
            definition.LocalizationResourceName,
            definition.Key);
    }

    public virtual string ResolveText(string? localizationResourceName, string? storedKeyOrText)
    {
        return ResolveBusinessText(storedKeyOrText, localizationResourceName, hooshvareKey: null);
    }

    /// <summary>
    /// Returns the translated label of a RAG source identifier, or the raw identifier when no translation exists.
    /// </summary>
    public virtual string ResolveRagSourceDisplayName(string? sourceName)
    {
        if (string.IsNullOrWhiteSpace(sourceName))
        {
            return string.Empty;
        }

        var trimmed = sourceName.Trim();
        var key = HooshvareRagSourceNames.GetDisplayNameKey(trimmed);
        var resolved = TryLocalize(HooshvareConsts.DefaultLocalizationResourceName, key);
        return string.Equals(resolved, key, StringComparison.Ordinal) ? trimmed : resolved;
    }

    public static bool IsBusinessLocalizationKey(string value)
    {
        return value.StartsWith("Hooshvare:", StringComparison.Ordinal);
    }

    public static string BuildDisplayNameKey(string hooshvareKey) =>
        BusinessLocalizationKeys.HooshvareDisplayName(hooshvareKey);

    public static string BuildSystemPromptKey(string hooshvareKey) =>
        BusinessLocalizationKeys.HooshvareSystemPrompt(hooshvareKey);

    public static string BuildShortcutKey(string hooshvareKey, string shortcutId) =>
        BusinessLocalizationKeys.HooshvareShortcut(hooshvareKey, shortcutId);

    protected virtual string ResolveBusinessText(
        string? storedKeyOrText,
        string? localizationResourceName,
        string? hooshvareKey)
    {
        if (string.IsNullOrWhiteSpace(storedKeyOrText))
        {
            return string.Empty;
        }

        if (!IsBusinessLocalizationKey(storedKeyOrText))
        {
            return storedKeyOrText;
        }

        foreach (var resourceName in GetResourceCandidates(localizationResourceName, hooshvareKey, storedKeyOrText))
        {
            var resolved = TryLocalize(resourceName, storedKeyOrText);
            if (!string.Equals(resolved, storedKeyOrText, StringComparison.Ordinal))
            {
                return resolved;
            }
        }

        return storedKeyOrText;
    }

    protected virtual string TryLocalize(string resourceName, string storedKeyOrText)
    {
        using (CultureHelper.Use(CultureInfo.CurrentUICulture))
        {
            var localizer = StringLocalizerFactory.CreateByResourceNameOrNull(resourceName);
            if (localizer == null)
            {
                return storedKeyOrText;
            }

            var value = localizer[storedKeyOrText].Value;
            if (string.IsNullOrWhiteSpace(value) || string.Equals(value, storedKeyOrText, StringComparison.Ordinal))
            {
                return storedKeyOrText;
            }

            return value.Trim();
        }
    }

    protected virtual IReadOnlyList<string> GetResourceCandidates(
        string? localizationResourceName,
        string? hooshvareKey,
        string storedKeyOrText)
    {
        var candidates = new List<string>(4);

        void AddCandidate(string? resourceName)
        {
            if (string.IsNullOrWhiteSpace(resourceName))
            {
                return;
            }

            if (candidates.Contains(resourceName, StringComparer.Ordinal))
            {
                return;
            }

            candidates.Add(resourceName);
        }

        AddCandidate(localizationResourceName);
        AddCandidate(PlatformHooshvareKeys.GetLocalizationResourceNameOrNull(hooshvareKey));

        if (TryExtractHooshvareKeyFromBusinessKey(storedKeyOrText, out var extractedHooshvareKey))
        {
            AddCandidate(PlatformHooshvareKeys.GetLocalizationResourceNameOrNull(extractedHooshvareKey));
        }

        AddCandidate(HooshvareConsts.DefaultLocalizationResourceName);
        return candidates;
    }

    protected static bool TryExtractHooshvareKeyFromBusinessKey(string? businessKey, out string hooshvareKey)
    {
        hooshvareKey = string.Empty;

        if (string.IsNullOrWhiteSpace(businessKey) || !IsBusinessLocalizationKey(businessKey))
        {
            return false;
        }

        var parts = businessKey.Split(':');
        if (parts.Length < 3)
        {
            return false;
        }

        hooshvareKey = string.Join(':', parts.Skip(1).Take(parts.Length - 2));
        return !string.IsNullOrWhiteSpace(hooshvareKey);
    }
}
