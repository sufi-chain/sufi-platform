using Volo.Abp;
using Volo.Abp.Domain.Entities;

namespace SufiChain.SufiPlatform.SufiFinance.Payments;

public class PaymentAttempt : Entity<Guid>
{
    public PaymentAttemptType Type { get; private set; }
    public bool Succeeded { get; private set; }
    public string RequestSnapshot { get; private set; } = string.Empty;
    public string ResponseSnapshot { get; private set; } = string.Empty;
    public string? ProviderCode { get; private set; }
    public string? ProviderReference { get; private set; }
    public DateTime OccurredAt { get; private set; }

    protected PaymentAttempt()
    {
    }

    internal PaymentAttempt(
        Guid id,
        PaymentAttemptType type,
        bool succeeded,
        string requestSnapshot,
        string responseSnapshot,
        DateTime occurredAt,
        string? providerCode = null,
        string? providerReference = null) : base(id)
    {
        Type = type;
        Succeeded = succeeded;
        RequestSnapshot = ValidateSnapshot(requestSnapshot, nameof(requestSnapshot));
        ResponseSnapshot = ValidateSnapshot(responseSnapshot, nameof(responseSnapshot));
        ProviderCode = Check.Length(providerCode, nameof(providerCode), SufiFinancePaymentsConsts.ProviderCodeLength);
        ProviderReference = Check.Length(providerReference, nameof(providerReference), SufiFinancePaymentsConsts.ProviderReferenceLength);
        OccurredAt = occurredAt;
    }

    private static string ValidateSnapshot(string snapshot, string parameterName)
    {
        Check.NotNull(snapshot, parameterName);
        if (snapshot.Length > SufiFinancePaymentsConsts.SnapshotLength)
        {
            throw new ArgumentException(
                $"The snapshot cannot exceed {SufiFinancePaymentsConsts.SnapshotLength} characters.",
                parameterName);
        }

        return snapshot;
    }
}
