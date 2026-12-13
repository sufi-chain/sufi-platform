using Mongo2Go;
using MongoDB.Bson;
using MongoDB.Driver;
using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Workflows;

public class TicketStatusHistoryMongoQueryTests
{
    [Fact]
    public async Task Mongo_pages_status_history_newest_first_for_one_ticket()
    {
        using var runner = MongoDbRunner.Start();
        var collection = new MongoClient(runner.ConnectionString)
            .GetDatabase("TicketingHub")
            .GetCollection<BsonDocument>("TicketStatusHistory");

        var ticketId = Guid.NewGuid();
        var other = Guid.NewGuid();
        var start = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);
        await collection.InsertManyAsync(
        [
            Row(ticketId, start),
            Row(ticketId, start.AddHours(2)),
            Row(ticketId, start.AddHours(1)),
            Row(other, start.AddHours(4))
        ]);

        var page = await collection
            .Find(Builders<BsonDocument>.Filter.Eq("TicketId", Binary(ticketId)))
            .Sort(Builders<BsonDocument>.Sort.Descending("At").Descending("_id"))
            .Skip(1)
            .Limit(1)
            .ToListAsync();

        page.Count.ShouldBe(1);
        page[0]["At"].ToUniversalTime().ShouldBe(start.AddHours(1));
        page[0]["TicketId"].AsGuid.ShouldBe(ticketId);
    }

    private static BsonDocument Row(Guid ticketId, DateTime at) => new()
    {
        { "_id", Binary(Guid.NewGuid()) },
        { "TicketId", Binary(ticketId) },
        { "At", at }
    };

    private static BsonBinaryData Binary(Guid value) => new(value, GuidRepresentation.Standard);
}
