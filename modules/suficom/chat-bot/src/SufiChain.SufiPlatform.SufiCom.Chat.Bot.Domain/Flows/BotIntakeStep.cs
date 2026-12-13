using Volo.Abp;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot.Flows;

public class BotIntakeStep : Entity<Guid>, IMultiTenant
{
    public virtual Guid? TenantId { get; protected set; }

    public virtual Guid FlowId { get; protected set; }

    public virtual string Key { get; protected set; } = string.Empty;

    public virtual BotIntakeStepType StepType { get; protected set; }

    public virtual BotPresentation Presentation { get; protected set; }

    public virtual string Prompt { get; protected set; } = string.Empty;

    public virtual int SortOrder { get; protected set; }

    public virtual bool AllowCustomAnswer { get; protected set; }

    public virtual string? DefaultNextStepKey { get; protected set; }

    public virtual ICollection<BotIntakeStepOption> Options { get; protected set; } = new List<BotIntakeStepOption>();

    public virtual ICollection<BotIntakeBranchRule> BranchRules { get; protected set; } = new List<BotIntakeBranchRule>();

    protected BotIntakeStep()
    {
    }

    public BotIntakeStep(
        Guid id,
        string key,
        BotIntakeStepType stepType,
        BotPresentation presentation,
        string prompt,
        int sortOrder,
        bool allowCustomAnswer = false,
        string? defaultNextStepKey = null)
        : base(id)
    {
        SetKey(key);
        StepType = stepType;
        Presentation = presentation;
        SetPrompt(prompt);
        SortOrder = sortOrder;
        AllowCustomAnswer = allowCustomAnswer;
        SetDefaultNextStepKey(defaultNextStepKey);
    }

    public virtual void SetKey(string key)
    {
        Key = Check.NotNullOrWhiteSpace(key, nameof(key), ChatBotConsts.MaxStepKeyLength).Trim();
    }

    public virtual void SetPrompt(string prompt)
    {
        Prompt = Check.NotNullOrWhiteSpace(prompt, nameof(prompt), ChatBotConsts.MaxPromptLength).Trim();
    }

    public virtual void SetDefaultNextStepKey(string? defaultNextStepKey)
    {
        DefaultNextStepKey = defaultNextStepKey.IsNullOrWhiteSpace()
            ? null
            : Check.Length(defaultNextStepKey.Trim(), nameof(defaultNextStepKey), ChatBotConsts.MaxStepKeyLength);
    }

    public virtual BotIntakeStepOption AddOption(BotIntakeStepOption option)
    {
        option.Attach(Id, TenantId);
        Options.Add(option);
        return option;
    }

    public virtual BotIntakeBranchRule AddBranchRule(BotIntakeBranchRule rule)
    {
        rule.Attach(Id, TenantId);
        BranchRules.Add(rule);
        return rule;
    }

    internal virtual void Attach(Guid flowId, Guid? tenantId)
    {
        FlowId = flowId;
        TenantId = tenantId;
        foreach (var option in Options)
        {
            option.Attach(Id, tenantId);
        }

        foreach (var rule in BranchRules)
        {
            rule.Attach(Id, tenantId);
        }
    }
}
