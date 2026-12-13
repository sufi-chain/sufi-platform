using System;

using System.Collections.Generic;

using System.Linq;

using System.Text.Json;

using System.Text.Json.Serialization;



namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;



/// <summary>

/// Compact per-user shortcut prompt lists stored as JSON setting values,

/// one setting name per hooshvare key.

/// </summary>

public static class HooshvareUserShortcutList

{

    public const string SettingNamePrefix = "SufiAI.Hooshvare.UserShortcuts:";



    private static readonly JsonSerializerOptions JsonOptions = new()

    {

        PropertyNamingPolicy = null,

        WriteIndented = false,

        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull

    };



    public static string SettingName(string hooshvareKey)

    {

        return SettingNamePrefix + hooshvareKey.Trim();

    }



    public static bool TryParse(string? json, out List<string> items)

    {

        items = [];

        if (string.IsNullOrWhiteSpace(json))

        {

            return false;

        }



        try

        {

            var parsed = JsonSerializer.Deserialize<List<string>>(json, JsonOptions);

            if (parsed == null)

            {

                return false;

            }



            items = NormalizeStored(parsed);

            return true;

        }

        catch (JsonException)

        {

            return false;

        }

    }



    public static string Serialize(IReadOnlyList<string> items)

    {

        return JsonSerializer.Serialize(NormalizeStored(items), JsonOptions);

    }



    public static List<string> NormalizeStored(IEnumerable<string>? items)

    {

        var result = new List<string>();

        if (items == null)

        {

            return result;

        }



        foreach (var item in items)

        {

            var text = item?.Trim() ?? string.Empty;

            if (text.Length == 0)

            {

                continue;

            }



            if (text.Length > HooshvareConsts.MaxUserShortcutPromptLength)

            {

                text = text[..HooshvareConsts.MaxUserShortcutPromptLength].Trim();

            }



            if (result.Exists(existing => string.Equals(existing, text, StringComparison.OrdinalIgnoreCase)))

            {

                continue;

            }



            result.Add(text);

            if (result.Count >= HooshvareConsts.MaxUserShortcutsPerHooshvare)

            {

                break;

            }

        }



        return result;

    }

}

