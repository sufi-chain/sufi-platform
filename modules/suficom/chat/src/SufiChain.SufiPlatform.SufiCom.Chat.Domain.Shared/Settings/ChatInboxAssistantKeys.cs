using System;

using System.Collections.Generic;

using System.Linq;

using System.Text.Json;

using SufiChain.SufiPlatform.SufiCom.Chat.Hooshvare;



namespace SufiChain.SufiPlatform.SufiCom.Chat.Settings;



public static class ChatInboxAssistantKeys

{

    public static IReadOnlyList<string> DefaultKeys { get; } = new[] { ChatHooshvareKeys.PublicAssistant.Key };



    public static string DefaultJson => Serialize(DefaultKeys);



    public static List<string> Parse(string? value)

    {

        if (string.IsNullOrWhiteSpace(value))

        {

            return DefaultKeys.ToList();

        }



        try

        {

            var keys = JsonSerializer.Deserialize<List<string>>(value);

            if (keys == null || keys.Count == 0)

            {

                return DefaultKeys.ToList();

            }



            return keys

                .Where(key => !string.IsNullOrWhiteSpace(key))

                .Select(key => key.Trim())

                .Distinct(StringComparer.Ordinal)

                .ToList();

        }

        catch (JsonException)

        {

            return DefaultKeys.ToList();

        }

    }



    public static string Serialize(IEnumerable<string>? keys)

    {

        return SerializeCore(keys, useDefaultWhenEmpty: true);

    }



    public static string SerializeConfigured(IEnumerable<string>? keys)

    {

        return SerializeCore(keys, useDefaultWhenEmpty: false);

    }



    private static string SerializeCore(IEnumerable<string>? keys, bool useDefaultWhenEmpty)

    {

        var normalized = (keys ?? Array.Empty<string>())

            .Where(key => !string.IsNullOrWhiteSpace(key))

            .Select(key => key.Trim())

            .Distinct(StringComparer.Ordinal)

            .ToList();



        if (normalized.Count == 0 && useDefaultWhenEmpty)

        {

            normalized = DefaultKeys.ToList();

        }



        return JsonSerializer.Serialize(normalized);

    }

}

