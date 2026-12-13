using Volo.Abp;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot.Flows;

public class BotIntakeStepOption : Entity<Guid>, IMultiTenant
{
    public virtual Guid? TenantId { get; protected set; }

    public virtual Guid StepId { get; protected set; }

    public virtual int SortOrder { get; protected set; }

    public virtual string Value { get; protected set; } = string.Empty;

    public virtual string Label { get; protected set; } = string.Empty;

    public virtual string? NextStepKey { get; protected set; }

    protected BotIntakeStepOption()
    {
    }

    public BotIntakeStepOption(Guid id, int sortOrder, string value, string label, string? nextStepKey = null)
        : base(id)
    {
        SortOrder = sortOrder;
        SetValue(value);
        SetLabel(label);
        SetNextStepKey(nextStepKey);
    }

    public virtual void SetValue(string value)
    {
        Value = Check.NotNullOrWhiteSpace(value, nameof(value), ChatBotConsts.MaxOptionValueLength).Trim();
    }

    public virtual void SetLabel(string label)
    {
        Label = Check.NotNullOrWhiteSpace(label, nameof(label), ChatBotConsts.MaxOptionLabelLength).Trim();
    }

    public virtual void SetNextStepKey(string? nextStepKey)
    {
        NextStepKey = nextStepKey.IsNullOrWhiteSpace()
            ? null
            : Check.Length(nextStepKey.Trim(), nameof(nextStepKey), ChatBotConsts.MaxStepKeyLength);
    }

    internal virtual void Attach(Guid stepId, Guid? tenantId)
    {
        StepId = stepId;
        TenantId = tenantId;
    }
}
