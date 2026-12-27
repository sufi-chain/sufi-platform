using Volo.Abp.Domain.Values;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.ValueObjects;

public class ArticleMetadata : ValueObject
{
    public string Key { get; protected set; } = string.Empty;
    public string Value { get; protected set; } = string.Empty;

    protected ArticleMetadata()
    {
    }

    public ArticleMetadata(string key, string value)
    {
        Key = key;
        Value = value;
    }

    protected override IEnumerable<object> GetAtomicValues()
    {
        yield return Key;
        yield return Value;
    }
}
