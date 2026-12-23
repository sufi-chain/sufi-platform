using MongoDB.Bson;
using MongoDB.Driver;
using Volo.Abp;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.SufiFinance.Invoicing.MongoDB;

public static class SufiFinanceInvoicingMongoDbContextExtensions
{
    public static void ConfigureSufiFinanceInvoicing(this IMongoModelBuilder builder)
    {
        Check.NotNull(builder, nameof(builder));

        builder.Entity<Invoice>(entity =>
        {
            entity.CollectionName = SufiFinanceInvoicingDbProperties.DbTablePrefix + "Invoices";
            entity.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(CreateUniqueSoftDeleteIndex(
                    "IX_Invoice_TenantId_InvoiceNumber",
                    Builders<BsonDocument>.IndexKeys
                        .Ascending("TenantId")
                        .Ascending("InvoiceNumber")));
                indexes.CreateOne(CreateIndex(
                    "IX_Invoice_TenantId_Customer_Status",
                    Builders<BsonDocument>.IndexKeys
                        .Ascending("TenantId")
                        .Ascending("CustomerUserId")
                        .Ascending("Status")));
                indexes.CreateOne(CreateIndex(
                    "IX_Invoice_TenantId_Status_DueDate",
                    Builders<BsonDocument>.IndexKeys
                        .Ascending("TenantId")
                        .Ascending("Status")
                        .Ascending("DueDate")));
                indexes.CreateOne(CreateIndex(
                    "IX_Invoice_PaymentRequestId",
                    Builders<BsonDocument>.IndexKeys.Ascending("PaymentRequestId")));
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys
                        .Ascending("TenantId")
                        .Ascending("ExternalReference"),
                    new CreateIndexOptions<BsonDocument>
                    {
                        Name = "IX_Invoice_TenantId_ExternalReference",
                        Background = true,
                        Unique = true,
                        PartialFilterExpression = Builders<BsonDocument>.Filter.And(
                            Builders<BsonDocument>.Filter.Eq("IsDeleted", false),
                            new BsonDocument("ExternalReference", new BsonDocument("$type", "string")))
                    }));
                indexes.CreateOne(CreateUniqueIndex(
                    "IX_Invoice_PaymentAttempts_IdempotencyKey",
                    Builders<BsonDocument>.IndexKeys
                        .Ascending("_id")
                        .Ascending("_paymentAttempts.IdempotencyKey")));
                indexes.CreateOne(CreateIndex(
                    "IX_Invoice_PaymentAttempts_PaymentRequestId",
                    Builders<BsonDocument>.IndexKeys.Ascending("_paymentAttempts.PaymentRequestId")));
            });
        });
    }

    private static CreateIndexModel<BsonDocument> CreateIndex(
        string name,
        IndexKeysDefinition<BsonDocument> keys)
    {
        return new CreateIndexModel<BsonDocument>(
            keys,
            new CreateIndexOptions { Name = name, Background = true });
    }

    private static CreateIndexModel<BsonDocument> CreateUniqueIndex(
        string name,
        IndexKeysDefinition<BsonDocument> keys)
    {
        return new CreateIndexModel<BsonDocument>(
            keys,
            new CreateIndexOptions { Name = name, Background = true, Unique = true });
    }

    private static CreateIndexModel<BsonDocument> CreateUniqueSoftDeleteIndex(
        string name,
        IndexKeysDefinition<BsonDocument> keys)
    {
        return new CreateIndexModel<BsonDocument>(
            keys,
            new CreateIndexOptions<BsonDocument>
            {
                Name = name,
                Background = true,
                Unique = true,
                PartialFilterExpression = Builders<BsonDocument>.Filter.Eq("IsDeleted", false)
            });
    }
}
