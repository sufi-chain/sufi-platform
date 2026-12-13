using System.Reflection;
using Shouldly;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.MongoDB;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing;

public class TicketingCollaborationMongoModelTests
{
    [Fact]
    public void Mongo_context_exposes_saved_filters_and_watchers()
    {
        var type = typeof(TicketingMongoDbContext);
        type.GetProperty("TicketSavedFilters", BindingFlags.Instance | BindingFlags.Public).ShouldNotBeNull();
        type.GetProperty("TicketWatchers", BindingFlags.Instance | BindingFlags.Public).ShouldNotBeNull();
    }
}
