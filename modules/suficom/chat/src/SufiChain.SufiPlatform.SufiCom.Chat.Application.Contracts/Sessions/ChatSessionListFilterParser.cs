namespace SufiChain.SufiPlatform.SufiCom.Chat.Sessions;

public static class ChatSessionListFilterParser
{
    /// <summary>
    /// Accepts an enum name. Numeric text such as "0" is rejected so it cannot
    /// silently select the first member (Direct / Open) and hide other sessions.
    /// </summary>
    public static bool TryParseDefined<TEnum>(string? value, out TEnum parsed)
        where TEnum : struct, Enum
    {
        parsed = default;
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        var text = value.Trim();
        if (text[0] is '+' or '-' or >= '0' and <= '9')
        {
            return false;
        }

        return Enum.TryParse(text, ignoreCase: false, out parsed) && Enum.IsDefined(typeof(TEnum), parsed);
    }
}
