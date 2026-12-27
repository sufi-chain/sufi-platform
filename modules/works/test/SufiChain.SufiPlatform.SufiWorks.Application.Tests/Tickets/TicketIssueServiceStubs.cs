using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.CustomFields;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.IssueTypes;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Repositories;
using SufiChain.SufiPlatform.SufiForms.Integration;
using Volo.Abp.Guids;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;

internal static class TicketIssueServiceStubs
{
    public static void Add(IServiceCollection services, ITicketRepository? tickets = null)
    {
        services.AddSingleton(Substitute.For<ITicketIssueTypeRepository>());
        services.AddSingleton(Substitute.For<ITicketCustomFieldIndexRepository>());
        services.AddSingleton(Substitute.For<IFormDefinitionIntegrationService>());
        services.AddSingleton(Substitute.For<IFormRecordIntegrationService>());
        services.AddSingleton(tickets ?? Substitute.For<ITicketRepository>());
        services.AddSingleton<IGuidGenerator>(SimpleGuidGenerator.Instance);
        services.AddTransient<TicketIssueLinkApplier>();
        services.AddTransient<TicketCustomFieldWriter>();
    }
}
