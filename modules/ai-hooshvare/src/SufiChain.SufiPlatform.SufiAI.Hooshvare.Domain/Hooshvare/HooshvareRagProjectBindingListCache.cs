using System.Collections.Concurrent;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

public interface IHooshvareRagProjectBindingListCache
{
    bool TryGetEnabledProjectIds(
        Guid? tenantId,
        Guid hooshvareId,
        string sourceName,
        out IReadOnlyList<Guid> projectIds);

    void SetEnabledProjectIds(
        Guid? tenantId,
        Guid hooshvareId,
        string sourceName,
        IReadOnlyList<Guid> projectIds);

    void Invalidate(Guid? tenantId, Guid hooshvareId);
}

public class HooshvareRagProjectBindingListCache :
    IHooshvareRagProjectBindingListCache,
    ISingletonDependency
{
    private readonly ConcurrentDictionary<string, IReadOnlyList<Guid>> _entries = new(StringComparer.Ordinal);

    public bool TryGetEnabledProjectIds(
        Guid? tenantId,
        Guid hooshvareId,
        string sourceName,
        out IReadOnlyList<Guid> projectIds)
    {
        return _entries.TryGetValue(Key(tenantId, hooshvareId, sourceName), out projectIds!);
    }

    public void SetEnabledProjectIds(
        Guid? tenantId,
        Guid hooshvareId,
        string sourceName,
        IReadOnlyList<Guid> projectIds)
    {
        _entries[Key(tenantId, hooshvareId, sourceName)] = projectIds.ToArray();
    }

    public void Invalidate(Guid? tenantId, Guid hooshvareId)
    {
        var prefix = Prefix(tenantId, hooshvareId);
        foreach (var key in _entries.Keys)
        {
            if (key.StartsWith(prefix, StringComparison.Ordinal))
            {
                _entries.TryRemove(key, out _);
            }
        }
    }

    private static string Key(Guid? tenantId, Guid hooshvareId, string sourceName) =>
        Prefix(tenantId, hooshvareId) + sourceName;

    private static string Prefix(Guid? tenantId, Guid hooshvareId) =>
        (tenantId?.ToString("D") ?? "host") + ":" + hooshvareId.ToString("D") + ":";
}
