namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;

/// <summary>
/// Retention decided 2026-11-08: ticket history, episodic chat, and semantic facts
/// stay until an explicit erase. There is no 90-day or 365-day cap.
/// A tenant policy row may still exist for exact-fact retrieval. It does not expire rows.
/// </summary>
public static class AgentMemoryRetention
{
    public const string ChatSourceKind = "chat";

    public const string TicketSourceKind = "ticket";

    /// <summary>
    /// Stored in the non-null episodic column. Retrieval does not treat it as a deadline.
    /// </summary>
    public static readonly DateTime NoExpiry = new(9999, 12, 31, 0, 0, 0, DateTimeKind.Utc);

    public const int RetrievalLimit = 8;

    public static string EpisodeSourceKind(string? ticketId)
    {
        return string.IsNullOrWhiteSpace(ticketId) ? ChatSourceKind : TicketSourceKind;
    }

    public static bool IsTicket(string? sourceKind)
    {
        return string.Equals(sourceKind, TicketSourceKind, StringComparison.OrdinalIgnoreCase);
    }
}

public sealed record AgentMemorySubject(string Kind, string Id)
{
    public const string UserKind = "user";

    public const string ContactKind = "contact";

    public const string TenantKind = "tenant";

    public const string ChatAgentKind = "chat-agent";

    public static AgentMemorySubject User(Guid userId) => new(UserKind, userId.ToString("D"));

    public static AgentMemorySubject Contact(string id) => new(ContactKind, id.Trim());

    public static AgentMemorySubject ForTenant(Guid? tenantId) => new(TenantKind, tenantId?.ToString("D") ?? "host");
}

public sealed class AgentMemoryFact
{
    public Guid Id { get; init; } = Guid.NewGuid();

    public Guid? TenantId { get; init; }

    public required AgentMemorySubject Subject { get; init; }

    public required string Key { get; init; }

    public required string Value { get; init; }

    public string Provenance { get; init; } = string.Empty;

    public double Confidence { get; init; }

    public DateTime? ExpiresAt { get; init; }
}

public sealed class AgentEpisodicEntry
{
    public Guid Id { get; init; } = Guid.NewGuid();

    public Guid? TenantId { get; init; }

    public required AgentMemorySubject Subject { get; init; }

    public required string SourceKind { get; init; }

    public required string SourceId { get; init; }

    public required string Excerpt { get; init; }

    public DateTime ExpiresAt { get; init; }
}

public sealed class AgentSharedMemoryEntry
{
    public Guid? TenantId { get; init; }

    public Guid RunId { get; init; }

    public required AgentMemorySubject Subject { get; init; }

    public required string Key { get; init; }

    public required string Value { get; init; }
}

public sealed class AgentWorkingMemoryEntry
{
    public Guid? TenantId { get; init; }

    public required AgentMemorySubject Subject { get; init; }

    public Guid HooshvareId { get; init; }

    public Guid SessionId { get; init; }

    public required string Summary { get; init; }
}

public sealed class AgentMemoryHit
{
    public Guid Id { get; init; }

    public string Tier { get; init; } = string.Empty;

    public string? Key { get; init; }

    public string Text { get; init; } = string.Empty;

    public double Confidence { get; init; }
}

public sealed class AgentMemoryPolicy
{
    public bool ExactFactsOnly { get; init; }

    public TimeSpan? MaxEpisodicTtl { get; init; }

    public TimeSpan? MaxSemanticTtl { get; init; }
}

/// <summary>
/// In-memory rules for tenant isolation, retrieval order, shared run memory, and erase.
/// Persistence delegates to this matching so a stored row cannot cross a tenant.
/// </summary>
public sealed class AgentMemoryCatalog
{
    private readonly List<AgentMemoryFact> _facts = new();
    private readonly List<AgentEpisodicEntry> _episodes = new();
    private readonly List<AgentSharedMemoryEntry> _shared = new();
    private readonly List<AgentWorkingMemoryEntry> _working = new();
    private readonly Dictionary<string, AgentMemoryPolicy> _policies = new(StringComparer.Ordinal);

    public static bool CallerMayErase(bool isTenantAdmin, Guid? callerUserId, AgentMemorySubject subject)
    {
        if (isTenantAdmin)
        {
            return true;
        }

        if (!callerUserId.HasValue)
        {
            return false;
        }

        if (subject.Kind == AgentMemorySubject.UserKind
            && string.Equals(subject.Id, callerUserId.Value.ToString("D"), StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return subject.Kind == AgentMemorySubject.ChatAgentKind
            && subject.Id.StartsWith(callerUserId.Value.ToString("D") + ":", StringComparison.OrdinalIgnoreCase);
    }

    public void SetPolicy(Guid? tenantId, AgentMemoryPolicy policy)
    {
        _policies[TenantKey(tenantId)] = policy;
    }

    public AgentMemoryPolicy PolicyFor(Guid? tenantId)
    {
        return _policies.TryGetValue(TenantKey(tenantId), out var policy) ? policy : new AgentMemoryPolicy();
    }

    public AgentMemoryFact AddFact(
        Guid? tenantId,
        AgentMemorySubject subject,
        string key,
        string value,
        string provenance,
        double confidence,
        DateTime? expiresAt,
        DateTime now,
        Guid? id = null)
    {
        _ = expiresAt;
        _ = now;
        var fact = new AgentMemoryFact
        {
            Id = id ?? Guid.NewGuid(),
            TenantId = tenantId,
            Subject = subject,
            Key = key.Trim(),
            Value = value.Trim(),
            Provenance = provenance,
            Confidence = Math.Clamp(confidence, 0d, 1d),
            ExpiresAt = null
        };
        _facts.Add(fact);
        return fact;
    }

    public AgentEpisodicEntry AddEpisode(
        Guid? tenantId,
        AgentMemorySubject subject,
        string sourceKind,
        string sourceId,
        string excerpt,
        DateTime now,
        DateTime? expiresAt = null)
    {
        _ = now;
        _ = expiresAt;
        var entry = new AgentEpisodicEntry
        {
            TenantId = tenantId,
            Subject = subject,
            SourceKind = sourceKind,
            SourceId = sourceId,
            Excerpt = excerpt.Trim(),
            ExpiresAt = AgentMemoryRetention.NoExpiry
        };
        _episodes.Add(entry);
        return entry;
    }

    public void SetShared(Guid? tenantId, Guid runId, AgentMemorySubject subject, string key, string value)
    {
        _shared.RemoveAll(item => SameTenant(item.TenantId, tenantId) && item.RunId == runId && string.Equals(item.Key, key, StringComparison.Ordinal));
        _shared.Add(new AgentSharedMemoryEntry
        {
            TenantId = tenantId,
            RunId = runId,
            Subject = subject,
            Key = key,
            Value = value
        });
    }

    public string? GetShared(Guid? tenantId, Guid runId, string key)
    {
        return _shared.FirstOrDefault(item =>
            SameTenant(item.TenantId, tenantId)
            && item.RunId == runId
            && string.Equals(item.Key, key, StringComparison.Ordinal))?.Value;
    }

    public void SetWorking(Guid? tenantId, AgentMemorySubject subject, Guid hooshvareId, Guid sessionId, string summary)
    {
        _working.RemoveAll(item =>
            SameTenant(item.TenantId, tenantId)
            && SameSubject(item.Subject, subject)
            && item.HooshvareId == hooshvareId
            && item.SessionId == sessionId);
        _working.Add(new AgentWorkingMemoryEntry
        {
            TenantId = tenantId,
            Subject = subject,
            HooshvareId = hooshvareId,
            SessionId = sessionId,
            Summary = summary
        });
    }

    public IReadOnlyList<AgentMemoryFact> Facts(Guid? tenantId, AgentMemorySubject subject)
    {
        return _facts.Where(item => SameTenant(item.TenantId, tenantId) && SameSubject(item.Subject, subject)).ToList();
    }

    public IReadOnlyList<AgentEpisodicEntry> Episodes(Guid? tenantId, AgentMemorySubject subject)
    {
        return _episodes.Where(item => SameTenant(item.TenantId, tenantId) && SameSubject(item.Subject, subject)).ToList();
    }

    public IReadOnlyList<AgentMemoryHit> Retrieve(Guid? tenantId, AgentMemorySubject subject, string? exactKey, DateTime now)
    {
        _ = now;
        var facts = Facts(tenantId, subject).ToList();
        var hits = new List<AgentMemoryHit>();
        if (!string.IsNullOrWhiteSpace(exactKey))
        {
            hits.AddRange(facts
                .Where(item => string.Equals(item.Key, exactKey, StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(item => item.Confidence)
                .Select(ToFactHit));
        }

        if (PolicyFor(tenantId).ExactFactsOnly)
        {
            return hits;
        }

        hits.AddRange(facts
            .Where(item => !string.Equals(item.Key, exactKey, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(item => item.Confidence)
            .Select(ToFactHit));
        hits.AddRange(Episodes(tenantId, subject)
            .Select(item => new AgentMemoryHit
            {
                Tier = "episodic",
                Key = item.SourceId,
                Text = item.Excerpt,
                Confidence = 0
            }));
        return hits.Take(AgentMemoryRetention.RetrievalLimit).ToList();
    }

    public AgentMemoryEraseResult Erase(Guid? tenantId, AgentMemorySubject subject)
    {
        var working = _working.Where(item => SameTenant(item.TenantId, tenantId) && SameSubject(item.Subject, subject)).ToList();
        var removed = _facts.RemoveAll(item => SameTenant(item.TenantId, tenantId) && SameSubject(item.Subject, subject))
            + _episodes.RemoveAll(item => SameTenant(item.TenantId, tenantId) && SameSubject(item.Subject, subject))
            + _shared.RemoveAll(item => SameTenant(item.TenantId, tenantId) && SameSubject(item.Subject, subject))
            + _working.RemoveAll(item => SameTenant(item.TenantId, tenantId) && SameSubject(item.Subject, subject));
        return new AgentMemoryEraseResult
        {
            Removed = removed,
            WorkingSessions = working.Select(item => (item.HooshvareId, item.SessionId)).ToList()
        };
    }

    public static bool SameTenant(Guid? left, Guid? right) => left == right;

    public static bool SameSubject(AgentMemorySubject left, AgentMemorySubject right)
    {
        return string.Equals(left.Kind, right.Kind, StringComparison.OrdinalIgnoreCase)
            && string.Equals(left.Id, right.Id, StringComparison.OrdinalIgnoreCase);
    }

    private static AgentMemoryHit ToFactHit(AgentMemoryFact fact)
    {
        return new AgentMemoryHit
        {
            Id = fact.Id,
            Tier = "semantic",
            Key = fact.Key,
            Text = fact.Value,
            Confidence = fact.Confidence
        };
    }

    private static string TenantKey(Guid? tenantId) => tenantId?.ToString("D") ?? "host";
}

public sealed class AgentMemoryEraseResult
{
    public int Removed { get; init; }

    public IReadOnlyList<(Guid HooshvareId, Guid SessionId)> WorkingSessions { get; init; } =
        Array.Empty<(Guid, Guid)>();
}

/// <summary>
/// Legacy <c>fact: key = value</c> lines. Not the extraction path.
/// Semantic facts come from <see cref="SemanticFactExtraction"/>.
/// </summary>
public static class AgentFactLineParser
{
    public static IReadOnlyList<(string Key, string Value)> Parse(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return Array.Empty<(string, string)>();
        }

        var facts = new List<(string, string)>();
        foreach (var raw in text.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var line = raw.StartsWith("fact:", StringComparison.OrdinalIgnoreCase) ? raw[5..] : null;
            if (line == null)
            {
                continue;
            }

            var split = line.IndexOf('=');
            if (split <= 0)
            {
                continue;
            }

            var key = line[..split].Trim();
            var value = line[(split + 1)..].Trim();
            if (key.Length == 0 || value.Length == 0)
            {
                continue;
            }

            facts.Add((key, value));
        }

        return facts;
    }
}

public static class AgentPublishAudit
{
    public static string Json(Guid pendingActionId, bool published)
    {
        return FormattableString.Invariant($"{{\"pendingActionId\":\"{pendingActionId:D}\",\"published\":{(published ? "true" : "false")}}}");
    }
}
