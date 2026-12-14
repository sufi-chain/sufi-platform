using System.Text.Json;

using SufiChain.SufiPlatform.SufiCom.Chat.Hooshvare;



namespace SufiChain.SufiPlatform.SufiCom.Chat.Settings;



public class ChatInboxAssistantAccessRule

{

    public string Key { get; set; } = string.Empty;



    public List<Guid> RoleIds { get; set; } = new();

}



public static class ChatInboxAssistantAccessRules

{

    public static IReadOnlyList<ChatInboxAssistantAccessRule> DefaultRules { get; } =

    new ChatInboxAssistantAccessRule[]

    {

        new()

        {

            Key = ChatHooshvareKeys.PublicAssistant.Key

        }

    };



    public static string DefaultJson => Serialize(DefaultRules);



    public static List<ChatInboxAssistantAccessRule> Parse(

        string? value,

        IEnumerable<string>? legacyKeys = null)

    {

        if (string.IsNullOrWhiteSpace(value))

        {

            return FromLegacyKeys(legacyKeys);

        }



        try

        {

            var rules = JsonSerializer.Deserialize<List<ChatInboxAssistantAccessRule>>(value);

            if (rules == null)

            {

                return FromLegacyKeys(legacyKeys);

            }



            return Normalize(rules);

        }

        catch (JsonException)

        {

            return FromLegacyKeys(legacyKeys);

        }

    }



    public static string Serialize(IEnumerable<ChatInboxAssistantAccessRule>? rules)

    {

        var normalized = Normalize(rules ?? Array.Empty<ChatInboxAssistantAccessRule>());

        return JsonSerializer.Serialize(normalized);

    }



    public static List<ChatInboxAssistantAccessRule> FromLegacyKeys(IEnumerable<string>? keys)

    {

        var normalizedKeys = (keys ?? ChatInboxAssistantKeys.DefaultKeys)

            .Where(key => !string.IsNullOrWhiteSpace(key))

            .Select(key => key.Trim())

            .Distinct(StringComparer.Ordinal)

            .ToList();



        if (normalizedKeys.Count == 0)

        {

            normalizedKeys = ChatInboxAssistantKeys.DefaultKeys.ToList();

        }



        return normalizedKeys

            .Select(key => new ChatInboxAssistantAccessRule { Key = key })

            .ToList();

    }



    private static List<ChatInboxAssistantAccessRule> Normalize(

        IEnumerable<ChatInboxAssistantAccessRule> rules)

    {

        return rules

            .Where(rule => !string.IsNullOrWhiteSpace(rule.Key))

            .GroupBy(rule => rule.Key.Trim(), StringComparer.Ordinal)

            .Select(group => new ChatInboxAssistantAccessRule

            {

                Key = group.Key,

                RoleIds = group

                    .SelectMany(rule => rule.RoleIds ?? new List<Guid>())

                    .Where(roleId => roleId != Guid.Empty)

                    .Distinct()

                    .ToList()

            })

            .ToList();

    }

}

