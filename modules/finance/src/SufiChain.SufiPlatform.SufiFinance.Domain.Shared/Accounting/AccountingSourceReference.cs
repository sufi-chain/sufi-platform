using System.Diagnostics.CodeAnalysis;
using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiFinance.Accounting;

/// <summary>
/// Opaque reference to the business document and event that caused an
/// accounting entry. Keeping this reference string-based avoids dependencies
/// from Accounting to every operational bounded context.
/// </summary>
public sealed class AccountingSourceReference : IEquatable<AccountingSourceReference>
{
    public string SourceType { get; private set; } = string.Empty;
    public string SourceId { get; private set; } = string.Empty;
    public Guid? SourceEventId { get; private set; }

    private AccountingSourceReference()
    {
    }

    public AccountingSourceReference(string sourceType, string sourceId, Guid? sourceEventId = null)
    {
        SourceType = Check.NotNullOrWhiteSpace(
            sourceType,
            nameof(sourceType),
            SufiFinanceAccountingConsts.SourceTypeLength);
        SourceId = Check.NotNullOrWhiteSpace(
            sourceId,
            nameof(sourceId),
            SufiFinanceAccountingConsts.SourceIdLength);
        SourceEventId = sourceEventId;
    }

    public bool Equals(AccountingSourceReference? other) =>
        other is not null &&
        string.Equals(SourceType, other.SourceType, StringComparison.Ordinal) &&
        string.Equals(SourceId, other.SourceId, StringComparison.Ordinal) &&
        SourceEventId == other.SourceEventId;

    public override bool Equals([NotNullWhen(true)] object? obj) =>
        obj is AccountingSourceReference other && Equals(other);

    public override int GetHashCode() => HashCode.Combine(SourceType, SourceId, SourceEventId);
}
