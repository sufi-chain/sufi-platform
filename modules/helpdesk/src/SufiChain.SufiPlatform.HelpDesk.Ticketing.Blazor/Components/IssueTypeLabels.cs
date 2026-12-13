using Microsoft.Extensions.Localization;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.IssueTypes;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Blazor.Components;

public static class IssueTypeLabels
{
    public static string Name(TicketIssueTypeDto type, IStringLocalizer localizer)
    {
        if (TicketIssueTypeKeys.IsSeed(type.Key) && type.Name == TicketIssueTypeKeys.CanonicalName(type.Key))
        {
            return localizer[$"Ticketing:IssueTypeName:{type.Key}"];
        }

        return type.Name;
    }

    public static string Level(TicketIssueTypeLevel level, IStringLocalizer localizer) =>
        localizer[$"Ticketing:IssueTypeLevel:{level}"];
}
