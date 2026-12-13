namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;



/// <summary>

/// Host-sent placeholder values that are valid for Json/text context keys.

/// </summary>

public static class HooshvareContextSentinels

{

    public const string Empty = "(empty)";

    public const string None = "(none)";

    public const string NoCommentsYet = "(no comments yet)";



    public static bool IsSentinel(string? value) =>

        !string.IsNullOrWhiteSpace(value)

        && (string.Equals(value.Trim(), Empty, StringComparison.OrdinalIgnoreCase)

            || string.Equals(value.Trim(), None, StringComparison.OrdinalIgnoreCase)

            || string.Equals(value.Trim(), NoCommentsYet, StringComparison.OrdinalIgnoreCase));

}

