using MongoDB.Bson;
using Shouldly;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Boards;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Boards;

public class TicketBoardKindMongoMappingTests
{
    [Fact]
    public void Board_document_stores_the_scrum_or_kanban_kind()
    {
        var scrum = new TicketBoard(Guid.NewGuid(), null, Guid.NewGuid(), "Scrum", true, kind: TicketBoardKind.Scrum);
        var kanban = new TicketBoard(Guid.NewGuid(), null, Guid.NewGuid(), "Kanban", false);

        scrum.ToBsonDocument()["Kind"].AsInt32.ShouldBe((int)TicketBoardKind.Scrum);
        kanban.ToBsonDocument()["Kind"].AsInt32.ShouldBe((int)TicketBoardKind.Kanban);
    }
}
