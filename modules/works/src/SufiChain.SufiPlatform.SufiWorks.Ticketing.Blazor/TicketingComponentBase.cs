using System.Text;
using Microsoft.AspNetCore.Components;
using SufiChain.SufiBlazor.Contracts.Data;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Localization;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;
using SufiChain.SufiPlatform.UI.Blazor;
using SufiChain.SufiPlatform.UI.Blazor.Timing;
using SufiChain.SufiPlatform.UI.Layout;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing;

public abstract class TicketingComponentBase : SufiComponentBase
{
    private TimeZoneInfo _displayZone = UserTimeZoneDisplay.DefaultZone;
    private bool _displayZoneLoaded;

    protected TicketingComponentBase()
    {
        LocalizationResource = typeof(TicketingResource);
    }

    protected TimeZoneInfo DisplayZone => _displayZone;

    protected void UseDisplayZone(TimeZoneInfo zone)
    {
        _displayZone = zone;
        _displayZoneLoaded = true;
    }

    protected string FormatDisplayTime(DateTime value, string format = "yyyy-MM-dd HH:mm") =>
        UserTimeZoneDisplay.Format(value, format, _displayZone);

    protected string FormatDisplayTimeWithZone(DateTime value) =>
        SufiChain.SufiPlatform.SufiWorks.Ticketing.Blazor.Timing.TicketDisplayTime.FormatWithZone(value, _displayZone);

    [CascadingParameter(Name = "HelpDeskProjectId")]
    protected Guid? HelpDeskProjectId { get; set; }

    [CascadingParameter(Name = "HelpDeskEmbedded")]
    protected bool HelpDeskEmbedded { get; set; }

    [CascadingParameter(Name = "HelpDeskEmbeddedBack")]
    protected EventCallback HelpDeskEmbeddedBack { get; set; }

    [CascadingParameter(Name = "HelpDeskPlanEditors")]
    protected bool HelpDeskPlanEditors { get; set; }

    /// <summary>
    /// Embedded screens share the parent page chrome. Publishing a title or breadcrumb
    /// from each child races the layout and replaces the parent heading.
    /// </summary>
    protected void UseStandaloneChrome(IPageLayout layout, string title, params BreadcrumbItem[] tail)
    {
        if (HelpDeskEmbedded)
        {
            return;
        }

        layout.Title = title;
        (layout as IPageTrail).SetTail(tail);
    }

    protected IReadOnlyList<SbFilterOption> PriorityFilterItems =>
        Enum.GetValues<TicketPriority>()
            .Select(priority => new SbFilterOption(priority.ToString(), L[$"TicketPriority:{priority}"].Value))
            .ToList();

    protected static string PersonInitials(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return string.Empty;
        }

        var parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 1)
        {
            return parts[0].Length == 0 ? string.Empty : parts[0][..1].ToUpperInvariant();
        }

        return string.Concat(parts[0][..1], parts[^1][..1]).ToUpperInvariant();
    }

    protected string LocalizeStoredName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return string.Empty;
        }

        var localized = L[name];
        if (!localized.ResourceNotFound)
        {
            return localized.Value;
        }

        var tail = name.Contains(':') ? name[(name.LastIndexOf(':') + 1)..] : name;
        return string.IsNullOrWhiteSpace(tail) ? name : SplitWords(tail);
    }

    private static string SplitWords(string value)
    {
        var builder = new StringBuilder(value.Length + 4);
        for (var index = 0; index < value.Length; index++)
        {
            var character = value[index];
            if (index > 0 && char.IsUpper(character) && !char.IsUpper(value[index - 1]))
            {
                builder.Append(' ');
            }

            builder.Append(character);
        }

        return builder.ToString();
    }

    public override async Task SetParametersAsync(ParameterView parameters)
    {
        await base.SetParametersAsync(parameters);
        await EnsureDisplayZoneAsync();
    }

    private async Task EnsureDisplayZoneAsync()
    {
        if (_displayZoneLoaded)
        {
            return;
        }

        _displayZoneLoaded = true;
        try
        {
            _displayZone = await UserTimeZoneDisplay.LoadAsync(ScopedServices);
        }
        catch (Exception exception) when (IsIgnorableLifetimeException(exception) || exception is InvalidOperationException)
        {
        }
    }
}
