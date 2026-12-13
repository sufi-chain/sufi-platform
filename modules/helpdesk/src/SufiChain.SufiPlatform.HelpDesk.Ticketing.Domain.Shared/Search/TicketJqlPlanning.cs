namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Search;

/// <summary>
/// Label search text. Tag links stay the source of truth. Each name is wrapped with a
/// unit separator so <c>bug</c> does not match <c>bugfix</c>.
/// </summary>
public static class TicketJqlLabels
{
    public const char Separator = '\u001f';

    public static string Normalize(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return string.Empty;
        }

        return name.Trim().ToUpperInvariant().Replace(Separator.ToString(), string.Empty);
    }

    public static string? Pack(IEnumerable<string>? names)
    {
        if (names == null)
        {
            return null;
        }

        var packed = string.Concat(names
            .Select(Normalize)
            .Where(name => name.Length > 0)
            .Distinct(StringComparer.Ordinal)
            .Select(name => $"{Separator}{name}{Separator}"));
        return packed.Length == 0 ? null : packed;
    }

    public static string Needle(string? name, bool substring)
    {
        var normalized = Normalize(name);
        return substring ? normalized : $"{Separator}{normalized}{Separator}";
    }
}

/// <summary>
/// Minute lengths for the time-tracking fields. A working day is 8 hours and a working week is 5 days.
/// A bare number is already minutes.
/// </summary>
public static class TicketJqlDurations
{
    public static bool TryMinutes(string? text, out int minutes)
    {
        minutes = 0;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var source = text.Trim().ToLowerInvariant().Replace(" ", string.Empty);
        if (decimal.TryParse(source, System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out var plain))
        {
            return Fits(plain, out minutes);
        }

        var index = 0;
        decimal total = 0;
        var any = false;
        while (index < source.Length)
        {
            var start = index;
            while (index < source.Length && (char.IsDigit(source[index]) || source[index] == '.'))
            {
                index++;
            }

            if (index == start || index >= source.Length)
            {
                return false;
            }

            if (!decimal.TryParse(source[start..index], System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out var quantity) || quantity < 0)
            {
                return false;
            }

            var factor = source[index] switch
            {
                'm' => 1m,
                'h' => 60m,
                'd' => 8m * 60m,
                'w' => 5m * 8m * 60m,
                _ => -1m
            };
            index++;
            if (factor < 0)
            {
                return false;
            }

            total += quantity * factor;
            any = true;
        }

        return any && Fits(total, out minutes);
    }

    private static bool Fits(decimal total, out int minutes)
    {
        minutes = 0;
        if (total < 0 || total > int.MaxValue)
        {
            return false;
        }

        minutes = (int)decimal.Round(total, 0, MidpointRounding.AwayFromZero);
        return true;
    }
}

/// <summary>
/// Tickets that sit under an epic. The walk starts at the parent, so the epic ticket itself is not a member.
/// </summary>
public static class TicketJqlEpics
{
    public static List<Guid> Members(IReadOnlyCollection<Guid> epicIds, IReadOnlyDictionary<Guid, Guid?> parents)
    {
        var seeds = epicIds as HashSet<Guid> ?? epicIds.ToHashSet();
        var members = new List<Guid>();
        foreach (var ticketId in parents.Keys)
        {
            if (Reaches(ticketId, seeds, parents))
            {
                members.Add(ticketId);
            }
        }

        return members;
    }

    private static bool Reaches(Guid ticketId, HashSet<Guid> seeds, IReadOnlyDictionary<Guid, Guid?> parents)
    {
        if (!parents.TryGetValue(ticketId, out var current))
        {
            return false;
        }

        var seen = new HashSet<Guid>();
        var guard = 0;
        while (current.HasValue && seen.Add(current.Value) && guard++ < 32)
        {
            if (seeds.Contains(current.Value))
            {
                return true;
            }

            if (!parents.TryGetValue(current.Value, out current))
            {
                return false;
            }
        }

        return false;
    }
}

/// <summary>
/// One named issue-link type. The key, the outward name, and the inward name are all legal JQL values.
/// </summary>
public readonly record struct TicketJqlIssueLinkTypeName(Guid Id, string Key, string OutwardName, string InwardName, bool Symmetric);

/// <summary>One stored source → target row.</summary>
public readonly record struct TicketJqlIssueLinkEdge(Guid TypeId, Guid SourceTicketId, Guid TargetTicketId);

/// <summary>
/// Resolves <c>issueLinkType</c> to the tickets on the matching end of a link.
/// A directional name selects that end. A key that is not itself a direction name selects both ends.
/// A symmetric type always selects both ends.
/// </summary>
public static class TicketJqlIssueLinks
{
    public static bool Known(IReadOnlyList<TicketJqlIssueLinkTypeName>? types, string? name)
    {
        if (types == null || string.IsNullOrWhiteSpace(name))
        {
            return false;
        }

        foreach (var type in types)
        {
            if (Names(type, name))
            {
                return true;
            }
        }

        return false;
    }

    public static HashSet<Guid> Tickets(
        IReadOnlyList<TicketJqlIssueLinkTypeName> types,
        IReadOnlyList<TicketJqlIssueLinkEdge> edges,
        IEnumerable<string> names)
    {
        var byId = new Dictionary<Guid, TicketJqlIssueLinkTypeName>();
        foreach (var type in types)
        {
            byId[type.Id] = type;
        }

        var wanted = names.Where(name => !string.IsNullOrWhiteSpace(name)).ToList();
        var ids = new HashSet<Guid>();
        foreach (var edge in edges)
        {
            if (!byId.TryGetValue(edge.TypeId, out var type))
            {
                continue;
            }

            foreach (var name in wanted)
            {
                if (!Names(type, name))
                {
                    continue;
                }

                var key = Same(type.Key, name);
                var outward = Same(type.OutwardName, name);
                var inward = Same(type.InwardName, name);
                var both = type.Symmetric || (key && !outward && !inward);
                if (both || outward)
                {
                    ids.Add(edge.SourceTicketId);
                }

                if (both || inward)
                {
                    ids.Add(edge.TargetTicketId);
                }
            }
        }

        return ids;
    }

    /// <summary>
    /// The other end of every link that touches one of <paramref name="ticketIds"/>.
    /// A ticket is not reported as linked to itself.
    /// </summary>
    public static HashSet<Guid> Partners(IReadOnlyList<TicketJqlIssueLinkEdge> edges, IEnumerable<Guid> ticketIds)
    {
        var seeds = ticketIds as HashSet<Guid> ?? ticketIds.ToHashSet();
        var ids = new HashSet<Guid>();
        foreach (var edge in edges)
        {
            if (seeds.Contains(edge.SourceTicketId))
            {
                ids.Add(edge.TargetTicketId);
            }

            if (seeds.Contains(edge.TargetTicketId))
            {
                ids.Add(edge.SourceTicketId);
            }
        }

        return ids;
    }

    public static HashSet<Guid> Endpoints(IReadOnlyList<TicketJqlIssueLinkEdge> edges)
    {
        var ids = new HashSet<Guid>();
        foreach (var edge in edges)
        {
            ids.Add(edge.SourceTicketId);
            ids.Add(edge.TargetTicketId);
        }

        return ids;
    }

    private static bool Names(TicketJqlIssueLinkTypeName type, string name) =>
        Same(type.Key, name) || Same(type.OutwardName, name) || Same(type.InwardName, name);

    private static bool Same(string? left, string right) =>
        string.Equals(left?.Trim(), right.Trim(), StringComparison.OrdinalIgnoreCase);
}
