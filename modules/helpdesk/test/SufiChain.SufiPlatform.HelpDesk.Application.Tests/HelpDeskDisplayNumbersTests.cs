using System.Globalization;
using Shouldly;
using SufiChain.SufiPlatform.HelpDesk;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk;

public class HelpDeskDisplayNumbersTests
{
    [Fact]
    public void Persian_ui_uses_persian_digits_and_other_cultures_stay_latin()
    {
        HelpDeskDisplayNumbers.FormatCount(12, CultureInfo.GetCultureInfo("fa")).ShouldBe("۱۲");
        HelpDeskDisplayNumbers.FormatCount(12, CultureInfo.GetCultureInfo("en")).ShouldBe("12");
        HelpDeskDisplayNumbers.FormatTemplate("{0} of {1}", 3, 10, CultureInfo.GetCultureInfo("fa"))
            .ShouldBe("۳ of ۱۰");
    }
}
