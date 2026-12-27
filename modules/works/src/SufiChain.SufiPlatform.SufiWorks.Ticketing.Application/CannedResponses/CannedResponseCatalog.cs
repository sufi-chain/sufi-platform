using System.Text.Json;
using SufiChain.SufiPlatform.SufiWorks.Settings;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.CannedResponses;

public static class CannedResponseCatalog
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public static string Serialize(IReadOnlyList<CannedResponseDto> items)
    {
        return JsonSerializer.Serialize(items, JsonOptions);
    }

    public static List<CannedResponseDto> Deserialize(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return new List<CannedResponseDto>();
        }

        return JsonSerializer.Deserialize<List<CannedResponseDto>>(json, JsonOptions)
            ?? new List<CannedResponseDto>();
    }

    public static string Join(IReadOnlyList<string?> chunks)
    {
        return string.Concat(chunks.Select(chunk => chunk ?? string.Empty));
    }

    public static string[] Split(string json)
    {
        var capacity = HelpDeskSettings.TicketingCannedResponsesChunkCount
            * HelpDeskSettings.TicketingCannedResponsesChunkLength;
        if (json.Length > capacity)
        {
            throw new CannedResponseCatalogTooLargeException(json.Length, capacity);
        }

        var chunks = new string[HelpDeskSettings.TicketingCannedResponsesChunkCount];
        for (var index = 0; index < chunks.Length; index++)
        {
            var start = index * HelpDeskSettings.TicketingCannedResponsesChunkLength;
            if (start >= json.Length)
            {
                chunks[index] = string.Empty;
                continue;
            }

            var length = Math.Min(
                HelpDeskSettings.TicketingCannedResponsesChunkLength,
                json.Length - start);
            chunks[index] = json.Substring(start, length);
        }

        return chunks;
    }
}

public class CannedResponseCatalogTooLargeException : Exception
{
    public CannedResponseCatalogTooLargeException(int length, int capacity)
        : base($"Canned response catalog is {length} characters and the limit is {capacity}.")
    {
        Length = length;
        Capacity = capacity;
    }

    public int Length { get; }

    public int Capacity { get; }
}
