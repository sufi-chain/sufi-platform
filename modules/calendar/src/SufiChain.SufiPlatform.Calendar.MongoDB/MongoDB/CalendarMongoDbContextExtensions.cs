using MongoDB.Bson;
using MongoDB.Driver;
using SufiChain.SufiPlatform.Calendar.Calendars;
using SufiChain.SufiPlatform.Calendar.Events;
using Volo.Abp;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.Calendar.MongoDB;

public static class CalendarMongoDbContextExtensions
{
    public static void ConfigureSufiCalendar(this IMongoModelBuilder builder)
    {
        Check.NotNull(builder, nameof(builder));

        builder.Entity<Calendars.Calendar>(b =>
        {
            b.CollectionName = SufiCalendarDbProperties.DbTablePrefix + "Calendars";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("TenantId").Ascending("Kind").Ascending("IsDefault"),
                    new CreateIndexOptions { Name = "IX_Calendar_TenantId_Kind_IsDefault", Background = true }));
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("OwnerUserId"),
                    new CreateIndexOptions { Name = "IX_Calendar_OwnerUserId", Background = true }));
            });
        });

        builder.Entity<CalendarEvent>(b =>
        {
            b.CollectionName = SufiCalendarDbProperties.DbTablePrefix + "Events";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("TenantId"),
                    new CreateIndexOptions { Name = "IX_CalendarEvent_TenantId", Background = true }));
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("CalendarId").Ascending("StartUtc").Ascending("EndUtc"),
                    new CreateIndexOptions { Name = "IX_CalendarEvent_CalendarId_StartUtc_EndUtc", Background = true }));
            });
        });

        builder.Entity<CalendarShare>(b =>
        {
            b.CollectionName = SufiCalendarDbProperties.DbTablePrefix + "CalendarShares";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("CalendarId").Ascending("UserId"),
                    new CreateIndexOptions { Name = "IX_CalendarShare_CalendarId_UserId", Unique = true, Background = true }));
            });
        });
    }
}
