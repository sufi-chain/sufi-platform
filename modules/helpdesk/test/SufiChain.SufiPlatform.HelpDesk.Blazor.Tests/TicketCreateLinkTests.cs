using SufiChain.SufiPlatform.HelpDesk.Ticketing.Blazor.Pages.Tickets;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Intake;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.Blazor.Tests;

public class TicketCreateLinkTests
{
    [Fact]
    public void AgentLink_CarriesTheCurrentProject()
    {
        var projectId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");

        Assert.Equal(
            "/panel/helpdesk/work?create=1&projectId=cccccccc-cccc-cccc-cccc-cccccccccccc",
            TicketCreateLink.Agent(projectId));
    }

    [Fact]
    public void AgentLink_OmitsAnEmptyProject()
    {
        Assert.Equal(TicketCreateLink.AgentPath, TicketCreateLink.Agent(null));
        Assert.Equal(TicketCreateLink.AgentPath, TicketCreateLink.Agent(Guid.Empty));
    }

    [Fact]
    public void Picker_PrefersTheBoardOrListProject()
    {
        var deskA = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaa1");
        var deskB = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbb2");
        var picker = new TicketIntakeProjectPicker();

        picker.Apply(
            new TicketIntakeProjectsDto
            {
                AllowNoProject = false,
                Projects =
                [
                    new TicketIntakeProjectOptionDto { Id = deskA, Name = "Desk A", InitialStatusName = "New" },
                    new TicketIntakeProjectOptionDto { Id = deskB, Name = "Desk B", InitialStatusName = "Open" }
                ]
            },
            deskB);

        Assert.Equal(deskB, picker.SelectedProjectId);
        Assert.Equal("Open", picker.InitialStatusName);
        Assert.True(picker.AcceptsSelection());
    }
}
