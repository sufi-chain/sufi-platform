using System.Globalization;
using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Tests;

/// <summary>#464 scope 7: chat times show Persian digits on fa, unchanged elsewhere.</summary>
public class ChatDisplayDigitsTests
{
    [Fact]
    public void Persian_culture_gets_persian_digits()
    {
        Assert.Equal("۱۴:۰۵", ChatDisplayDigits.Localize("14:05", new CultureInfo("fa-IR")));
    }

    [Fact]
    public void Other_cultures_keep_ascii_digits()
    {
        Assert.Equal("2:05 PM", ChatDisplayDigits.Localize("2:05 PM", new CultureInfo("en-US")));
        Assert.Equal("14:05", ChatDisplayDigits.Localize("14:05", new CultureInfo("ar")));
    }

    [Fact]
    public void Empty_text_is_safe()
    {
        Assert.Equal(string.Empty, ChatDisplayDigits.Localize(null, new CultureInfo("fa")));
    }
}
