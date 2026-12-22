using MongoDB.Bson;
using MongoDB.Driver;
using Volo.Abp;
using SufiChain.SufiPlatform.AuditLogging;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.AuditLogging.MongoDB;

public static class SufiAuditLoggingMongoDbContextExtensions
{
    public static void ConfigureSufiAuditLogging(this IMongoModelBuilder builder)
    {
        Check.NotNull(builder, nameof(builder));
        builder.ConfigureAuditLogging();
    }
}
