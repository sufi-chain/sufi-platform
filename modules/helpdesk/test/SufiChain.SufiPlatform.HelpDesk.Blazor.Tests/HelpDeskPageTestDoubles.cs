using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Collaboration;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.IssueTypes;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Versions;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.WorkLogs;

namespace SufiChain.SufiPlatform.HelpDesk.Blazor.Tests;

/// <summary>
/// Empty stand-ins for services later lanes added to ticket list and ticket detail.
/// Pages call them during load; the older bUnit harnesses do not register them.
/// </summary>
internal static class HelpDeskPageTestDoubles
{
    public static void AddTicketListCollaboration(this IServiceCollection services)
    {
        var filters = Substitute.For<ITicketSavedFilterAppService>();
        filters.GetListAsync().Returns([]);
        services.AddSingleton(filters);
        services.AddSingleton(Substitute.For<ITicketBulkEditAppService>());
    }

    public static void AddTicketDetailCollaboration(this IServiceCollection services)
    {
        var watchers = Substitute.For<ITicketWatcherAppService>();
        watchers.GetListAsync(Arg.Any<Guid>()).Returns([]);
        services.AddSingleton(watchers);

        var workLogs = Substitute.For<ITicketWorkLogAppService>();
        workLogs.GetTicketTimeAsync(Arg.Any<Guid>()).Returns(new TicketTimeSummaryDto());
        services.AddSingleton(workLogs);

        var releases = Substitute.For<ITicketReleaseAppService>();
        releases.GetVersionsAsync(Arg.Any<Guid>()).Returns([]);
        releases.GetComponentsAsync(Arg.Any<Guid>()).Returns([]);
        releases.GetTicketLinksAsync(Arg.Any<Guid>()).Returns(new TicketPlanningLinksDto());
        services.AddSingleton(releases);

        var labels = Substitute.For<ITicketLabelAppService>();
        labels.GetAsync(Arg.Any<Guid>()).Returns([]);
        services.AddSingleton(labels);
    }

    public static void AddTicketIssueTypes(this IServiceCollection services)
    {
        var types = Substitute.For<ITicketIssueTypeAppService>();
        types.GetListByProjectAsync(Arg.Any<Guid>()).Returns([]);
        types.GetCustomFieldSchemaAsync(Arg.Any<Guid>()).Returns([]);
        types.GetPublishedFormsAsync().Returns([]);
        services.AddSingleton(types);
    }
}
