using SufiChain.SufiPlatform.HelpDesk.Ticketing;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Links;

public class TicketIssueLinkType : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; protected set; }

    public string Key { get; protected set; } = string.Empty;

    public string OutwardName { get; protected set; } = string.Empty;

    public string InwardName { get; protected set; } = string.Empty;

    public bool IsSystem { get; protected set; }

    public bool IsSymmetric { get; protected set; }

    protected TicketIssueLinkType()
    {
    }

    public TicketIssueLinkType(
        Guid id,
        Guid? tenantId,
        string key,
        string outwardName,
        string inwardName,
        bool isSystem,
        bool isSymmetric)
        : base(id)
    {
        TenantId = tenantId;
        Key = NormalizeKey(key);
        SetNames(outwardName, inwardName);
        IsSystem = isSystem;
        IsSymmetric = isSymmetric;
    }

    public virtual void SetNames(string outwardName, string inwardName)
    {
        OutwardName = RequireName(outwardName, nameof(outwardName));
        InwardName = RequireName(inwardName, nameof(inwardName));
    }

    public virtual string Name(TicketIssueLinkDirection direction) =>
        direction == TicketIssueLinkDirection.Inward ? InwardName : OutwardName;

    public static string NormalizeKey(string key)
    {
        var normalized = Check.NotNullOrWhiteSpace(key, nameof(key), TicketingConsts.MaxIssueLinkTypeKeyLength)
            .Trim()
            .ToLowerInvariant();
        if (normalized.Any(ch => !char.IsAsciiLetterOrDigit(ch) && ch is not '-' and not '_'))
        {
            throw new BusinessException(TicketingErrorCodes.IssueLinkTypeKeyInvalid)
                .WithData("Key", key);
        }

        return normalized;
    }

    private static string RequireName(string name, string parameterName)
    {
        return Check.NotNullOrWhiteSpace(name, parameterName, TicketingConsts.MaxIssueLinkTypeNameLength).Trim();
    }
}
