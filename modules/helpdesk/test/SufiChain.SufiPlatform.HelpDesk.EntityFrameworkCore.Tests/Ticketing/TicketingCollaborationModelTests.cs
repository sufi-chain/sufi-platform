using Microsoft.EntityFrameworkCore;
using Shouldly;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Collaboration;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.EntityFrameworkCore;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Workflows;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing;

public class TicketingCollaborationModelTests
{
    [Fact]
    public void Collaboration_tables_and_transition_screen_columns_are_mapped()
    {
        var builder = new ModelBuilder();
        builder.ConfigureTicketing();

        builder.Model.FindEntityType(typeof(TicketSavedFilter)).ShouldNotBeNull();
        builder.Model.FindEntityType(typeof(TicketWatcher)).ShouldNotBeNull();
        var comment = builder.Model.FindEntityType(typeof(TicketWorkflowTransition))!
            .FindProperty(nameof(TicketWorkflowTransition.RequireComment));
        comment.ShouldNotBeNull();
        comment!.IsNullable.ShouldBeFalse();
        builder.Model.FindEntityType(typeof(TicketWorkflowTransition))!
            .FindProperty(nameof(TicketWorkflowTransition.FormDefinitionId)).ShouldNotBeNull();
    }
}
