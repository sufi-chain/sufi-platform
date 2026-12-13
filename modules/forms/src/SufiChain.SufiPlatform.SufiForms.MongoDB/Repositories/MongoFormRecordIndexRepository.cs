using MongoDB.Driver;
using MongoDB.Driver.Linq;
using SufiChain.SufiPlatform.SufiForms.Records;
using Volo.Abp.Domain.Repositories.MongoDB;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.SufiForms.MongoDB;

public class MongoFormRecordIndexRepository
    : MongoDbRepository<IFormsMongoDbContext, FormRecordIndex, Guid>, IFormRecordIndexRepository
{
    public MongoFormRecordIndexRepository(IMongoDbContextProvider<IFormsMongoDbContext> dbContextProvider)
        : base(dbContextProvider) { }

    public virtual async Task DeleteByFormRecordIdAsync(Guid formRecordId, CancellationToken cancellationToken = default)
    {
        var collection = await GetCollectionAsync(cancellationToken);
        await collection.DeleteManyAsync(
            Builders<FormRecordIndex>.Filter.Eq(x => x.FormRecordId, formRecordId),
            cancellationToken);
    }

    public virtual async Task UpsertAsync(IEnumerable<FormRecordIndex> rows, CancellationToken cancellationToken = default)
    {
        var collection = await GetCollectionAsync(cancellationToken);
        await collection.InsertManyAsync(rows, cancellationToken: cancellationToken);
    }

    public virtual async Task<List<Guid>> FindRecordIdsByFilterAsync(
        string formKey,
        string fieldName,
        string op,
        string? value,
        CancellationToken cancellationToken = default)
    {
        var query = (await GetQueryableAsync(cancellationToken))
            .Where(x => x.FormKey == formKey && x.FieldName == fieldName);

        op = op.ToLowerInvariant();
        switch (op)
        {
            case "eq":
                if (double.TryParse(value, out var n))
                {
                    query = query.Where(x =>
                        x.TextValue == value ||
                        (x.GuidValue != null && x.GuidValue.ToString() == value) ||
                        x.NumericValue == n);
                }
                else
                {
                    query = query.Where(x =>
                        x.TextValue == value ||
                        (x.GuidValue != null && x.GuidValue.ToString() == value));
                }
                break;
            case "neq":
                query = query.Where(x => x.TextValue != value);
                break;
            case "contains":
                query = query.Where(x => x.TextValue != null && value != null && x.TextValue.Contains(value));
                break;
            case "gt":
                if (double.TryParse(value, out var gt))
                {
                    query = query.Where(x => x.NumericValue > gt);
                }
                break;
            case "gte":
                if (double.TryParse(value, out var gte))
                {
                    query = query.Where(x => x.NumericValue >= gte);
                }
                break;
            case "lt":
                if (double.TryParse(value, out var lt))
                {
                    query = query.Where(x => x.NumericValue < lt);
                }
                break;
            case "lte":
                if (double.TryParse(value, out var lte))
                {
                    query = query.Where(x => x.NumericValue <= lte);
                }
                break;
            case "in":
                query = ApplyInFilter(query, value);
                break;
        }

        return await query.Select(x => x.FormRecordId).Distinct().ToListAsync(cancellationToken);
    }

    private static IQueryable<FormRecordIndex> ApplyInFilter(IQueryable<FormRecordIndex> query, string? value)
    {
        var values = ParseInValues(value);
        return query.Where(x =>
            (x.TextValue != null && values.Contains(x.TextValue)) ||
            (x.GuidValue != null && values.Contains(x.GuidValue.Value.ToString())));
    }

    private static HashSet<string> ParseInValues(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return [];
        }

        try
        {
            var parsed = System.Text.Json.JsonSerializer.Deserialize<List<string>>(value);
            if (parsed != null)
            {
                return parsed.Where(v => !string.IsNullOrWhiteSpace(v)).ToHashSet(StringComparer.OrdinalIgnoreCase);
            }
        }
        catch
        {
            // Fall through
        }

        return value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
    }
}
