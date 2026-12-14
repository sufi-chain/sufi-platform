using Volo.Abp;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot.Sessions;

public class BotSessionPathStep : Entity<Guid>, IMultiTenant
{
    public virtual Guid? TenantId { get; protected set; }

    public virtual Guid SessionStateId { get; protected set; }

    public virtual int Sequence { get; protected set; }

    public virtual string StepKey { get; protected set; } = string.Empty;

    public virtual DateTime EnteredAt { get; protected set; }

    public virtual DateTime? LeftAt { get; protected set; }

    public virtual BotPathStepOutcome Outcome { get; protected set; }

    protected BotSessionPathStep()
    {
    }

    public BotSessionPathStep(Guid id, Guid? tenantId, Guid sessionStateId, int sequence, string stepKey, DateTime enteredAt)
        : base(id)
    {
        TenantId = tenantId;
        SessionStateId = sessionStateId;
        Sequence = sequence;
        StepKey = Check.NotNullOrWhiteSpace(stepKey, nameof(stepKey), ChatBotConsts.MaxStepKeyLength).Trim();
        EnteredAt = enteredAt;
        Outcome = BotPathStepOutcome.Waiting;
    }

    public virtual void Complete(DateTime leftAt, BotPathStepOutcome outcome)
    {
        LeftAt = leftAt;
        Outcome = outcome;
    }
}
