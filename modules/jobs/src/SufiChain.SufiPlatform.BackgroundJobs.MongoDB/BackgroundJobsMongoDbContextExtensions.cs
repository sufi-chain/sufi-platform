using MongoDB.Bson;
using MongoDB.Driver;
using Volo.Abp;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.BackgroundJobs.MongoDB;

public static class BackgroundJobsMongoDbContextExtensions
{
    public static void ConfigureBackgroundJobs(
        this IMongoModelBuilder builder)
    {
        Check.NotNull(builder, nameof(builder));

        builder.Entity<BackgroundJobRecord>(b =>
        {
            b.CollectionName = SufiBackgroundJobsDbProperties.DbTablePrefix + "BackgroundJobs";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys
                        .Ascending("ApplicationName")
                        .Ascending("CompletionTime")
                        .Ascending("IsAbandoned")
                        .Ascending("NextTryTime"),
                    new CreateIndexOptions { Name = "IX_BackgroundJob_Application_Completion_Abandoned_NextTry", Background = true }));
            });
        });
    }
}
