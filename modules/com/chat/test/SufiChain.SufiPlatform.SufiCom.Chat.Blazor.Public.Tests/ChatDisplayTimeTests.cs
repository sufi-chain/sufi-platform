using System.Globalization;
using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public;
using SufiChain.SufiPlatform.UI.Blazor.Timing;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Tests;

public class ChatDisplayTimeTests
{
    private static readonly DateTime Utc = new(2026, 10, 30, 17, 55, 0, DateTimeKind.Utc);

    [Fact]
    public void CreationTime_17_55Z_displays_as_21_25_in_Tehran()
    {
        var probe = new ChatClockProbe(UserTimeZoneDisplay.Resolve("Asia/Tehran"));
        var previousCulture = CultureInfo.CurrentCulture;
        var previousUi = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;
            Assert.Equal(new DateTime(2026, 10, 30, 21, 25, 0), probe.Display(Utc));
            Assert.Equal("21:25", probe.Show(Utc, "HH:mm"));
        }
        finally
        {
            CultureInfo.CurrentCulture = previousCulture;
            CultureInfo.CurrentUICulture = previousUi;
        }
    }

    [Fact]
    public void CreationTime_does_not_drift_to_plus_three_or_raw_utc()
    {
        var probe = new ChatClockProbe(UserTimeZoneDisplay.Resolve(null));
        var previousCulture = CultureInfo.CurrentCulture;
        var previousUi = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;
            var text = probe.Show(Utc, "HH:mm");
            Assert.Equal("21:25", text);
            Assert.NotEqual("20:55", text);
            Assert.NotEqual("17:55", text);
        }
        finally
        {
            CultureInfo.CurrentCulture = previousCulture;
            CultureInfo.CurrentUICulture = previousUi;
        }
    }

    [Fact]
    public void Persian_ui_keeps_Persian_digits()
    {
        var probe = new ChatClockProbe(UserTimeZoneDisplay.Resolve("Iran Standard Time"));
        var previousCulture = CultureInfo.CurrentCulture;
        var previousUi = CultureInfo.CurrentUICulture;
        try
        {
            var persian = CultureInfo.GetCultureInfo("fa");
            CultureInfo.CurrentCulture = persian;
            CultureInfo.CurrentUICulture = persian;
            var text = probe.Show(Utc, "HH:mm");
            Assert.Equal("۲۱:۲۵", text);
        }
        finally
        {
            CultureInfo.CurrentCulture = previousCulture;
            CultureInfo.CurrentUICulture = previousUi;
        }
    }

    private sealed class ChatClockProbe : ChatPublicComponentBase
    {
        public ChatClockProbe(TimeZoneInfo zone) => UseDisplayZone(zone);

        public DateTime Display(DateTime value) => GetDisplayDateTime(value);

        public string Show(DateTime value, string format) => FormatDateTime(value, format);
    }
}
