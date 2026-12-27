using Shouldly;

using SufiChain.SufiPlatform.SufiWorks.Ticketing.Ai;

using SufiChain.SufiPlatform.SufiWorks.Ticketing.Hooshvare;

using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;

using SufiChain.SufiPlatform.SufiWorks.Ticketing.Workflows;

using Xunit;



namespace SufiChain.SufiPlatform.SufiWorks;



public class TicketHooshvareContextBuilderTests

{

    [Fact]

    public void AgentReply_Context_Should_Include_Instruction_And_Omit_Tone()

    {

        var ticket = CreateTicket();

        var context = TicketHooshvareContextBuilder.BuildAgentReplyContext(ticket, ticket.Id, "Suggest reply");



        context[HelpDeskAgentReplyHooshvareKeys.Context.TicketId].ShouldBe(ticket.Id.ToString("D"));

        context[HelpDeskAgentReplyHooshvareKeys.Context.Instruction].ShouldBe("Suggest reply");

        context.ContainsKey("tone").ShouldBeFalse();

        context[HelpDeskAgentReplyHooshvareKeys.Context.Thread].ShouldContain("[Visitor] Need help");

    }



    [Fact]

    public void Triage_Context_Should_Include_Priority_And_Omit_Queue_And_Sla()

    {

        var ticket = CreateTicket();

        var context = TicketHooshvareContextBuilder.BuildTriageContext(ticket, ticket.Id);



        context[HelpDeskTicketTriageHooshvareKeys.Context.Priority].ShouldBe(TicketPriority.High.ToString());

        context.ContainsKey("queue").ShouldBeFalse();

        context.ContainsKey("sla").ShouldBeFalse();

    }



    [Fact]

    public void Thread_Should_Format_Sender_And_Body()

    {

        var ticket = CreateTicket();

        var thread = TicketHooshvareContextBuilder.BuildThreadText(ticket);



        thread.ShouldBe("[Visitor] Need help");

    }



    private static Ticket CreateTicket()

    {

        var ticket = new Ticket(

            Guid.NewGuid(),

            "T-1",

            "Cannot sign in",

            "Password reset failed",

            TicketPriority.High,

            requesterUserId: null,

            requesterContact: "user@example.com",

            tenantId: null,

            workflow: DefaultServiceWorkflowFactory.Create(null, Guid.NewGuid),

            projectId: Guid.NewGuid());



        ticket.AddComment(

            Guid.NewGuid(),

            HelpDeskMessageSenderKind.Visitor,

            "Need help",

            isInternalNote: false,

            occurredAt: DateTime.UtcNow);



        return ticket;

    }

}

