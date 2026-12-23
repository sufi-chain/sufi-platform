using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Extensions.Configuration;

namespace SufiChain.SufiPlatform.Identity.PersonaRoles;

/// <summary>
/// Effective persona seed configuration read from <c>SufiIdentity:PersonaSeed</c>.
/// Code defaults are off: no core staff roles and no business pack personas are seeded unless configured.
/// </summary>
public sealed class PersonaSeedSettings
{
    public const string ConfigurationSection = "SufiIdentity:PersonaSeed";

    public bool SeedCoreStaffRoles { get; init; }

    public string BusinessPack { get; init; } = string.Empty;

    public IReadOnlyList<string> AdditionalPacks { get; init; } = Array.Empty<string>();

    public static PersonaSeedSettings FromConfiguration(IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        var seedCore = false;
        var seedCoreRaw = configuration[ConfigurationSection + ":SeedCoreStaffRoles"];
        if (!string.IsNullOrWhiteSpace(seedCoreRaw)
            && !bool.TryParse(seedCoreRaw.Trim(), out seedCore))
        {
            throw new InvalidOperationException(
                $"Invalid {ConfigurationSection}:SeedCoreStaffRoles value '{seedCoreRaw}'. Use true or false.");
        }

        var businessPack = NormalizePackKey(configuration[ConfigurationSection + ":BusinessPack"]);
        ValidatePackName(businessPack, "BusinessPack");

        return new PersonaSeedSettings
        {
            SeedCoreStaffRoles = seedCore,
            BusinessPack = businessPack,
            AdditionalPacks = ReadAdditionalPacks(configuration)
        };
    }

    /// <summary>
    /// Returns the primary pack first, then additional packs in order, without duplicates.
    /// </summary>
    public IReadOnlyList<string> GetSelectedPackNames()
    {
        var packs = new List<string>();
        if (BusinessPack.Length > 0)
        {
            packs.Add(BusinessPack);
        }

        foreach (var pack in AdditionalPacks)
        {
            if (pack.Length > 0 && !packs.Contains(pack, StringComparer.Ordinal))
            {
                packs.Add(pack);
            }
        }

        return packs;
    }

    public static string NormalizePackKey(string? value)
    {
        return (value ?? string.Empty).Trim().ToLowerInvariant();
    }

    public static string[] ParsePackList(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return [];
        }

        return value
            .Split([',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(NormalizePackKey)
            .Where(pack => pack.Length > 0)
            .Distinct(StringComparer.Ordinal)
            .ToArray();
    }

    public static void ValidatePackName(string packName, string optionName)
    {
        if (packName.Length == 0)
        {
            return;
        }

        if (!PersonaRoleCatalog.PackNames.Contains(packName, StringComparer.Ordinal))
        {
            throw new InvalidOperationException(
                $"Invalid {ConfigurationSection}:{optionName} value '{packName}'. " +
                $"Allowed packs: {string.Join(", ", PersonaRoleCatalog.PackNames)}. " +
                "Leave BusinessPack empty for core staff roles only.");
        }
    }

    private static List<string> ReadAdditionalPacks(IConfiguration configuration)
    {
        var packs = new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var section = configuration.GetSection(ConfigurationSection + ":AdditionalPacks");

        // The OSS setup mapper writes a comma-separated value here; appsettings.json may use a JSON array.
        IEnumerable<string?> rawValues = section.Value is { } direct
            ? direct.Split([',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            : section.GetChildren().Select(child => child.Value);

        foreach (var rawValue in rawValues)
        {
            var pack = NormalizePackKey(rawValue);
            if (pack.Length == 0)
            {
                continue;
            }

            ValidatePackName(pack, "AdditionalPacks");
            if (seen.Add(pack))
            {
                packs.Add(pack);
            }
        }

        return packs;
    }
}
