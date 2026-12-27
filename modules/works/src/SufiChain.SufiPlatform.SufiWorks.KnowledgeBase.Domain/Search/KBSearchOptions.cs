namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Search;

public class KBSearchOptions
{
    public KBSearchProvider Provider { get; set; } = KBSearchProvider.InMemoryRedisCache;

    public string ElasticsearchIndexName { get; set; } = "sufi-helpdesk-kb-articles";

    public string? ElasticsearchUrl { get; set; }

    public int RedisKeywordTargetLatencyMilliseconds { get; set; } = 50;
}

public enum KBSearchProvider
{
    InMemoryRedisCache = 0,
    Elasticsearch = 1
}
