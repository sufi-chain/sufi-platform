using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot.Definitions;

public class BotDefinition : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public virtual Guid? TenantId { get; protected set; }

    public virtual string Name { get; protected set; } = string.Empty;

    public virtual string Slug { get; protected set; } = string.Empty;

    public virtual bool IsEnabled { get; protected set; }

    public virtual string? WelcomeMessage { get; protected set; }

    public virtual string? CompletionMessage { get; protected set; }

    public virtual string DefaultConversationKind { get; protected set; } = "Support";

    public virtual string DefaultAccessMode { get; protected set; } = "PublicAnonymous";

    public virtual string? PromptTemplateName { get; protected set; }

    public virtual string? PromptVariablesJson { get; protected set; }

    public virtual string? AiWorkspaceName { get; protected set; }

    public virtual bool AiEnabled { get; protected set; }

    public virtual BotHandoffMode HandoffMode { get; protected set; }

    public virtual Guid? IntakeFlowId { get; protected set; }

    protected BotDefinition()
    {
    }

    public BotDefinition(
        Guid id,
        Guid? tenantId,
        string name,
        string slug,
        string defaultConversationKind = "Support",
        string defaultAccessMode = "PublicAnonymous")
        : base(id)
    {
        TenantId = tenantId;
        SetName(name);
        SetSlug(slug);
        SetDefaultConversationKind(defaultConversationKind);
        SetDefaultAccessMode(defaultAccessMode);
    }

    public virtual void SetName(string name)
    {
        Name = Check.NotNullOrWhiteSpace(name, nameof(name), ChatBotConsts.MaxNameLength).Trim();
    }

    public virtual void SetSlug(string slug)
    {
        Slug = NormalizeSlug(slug);
    }

    public virtual void SetWelcomeMessage(string? welcomeMessage)
    {
        WelcomeMessage = NormalizeOptional(welcomeMessage, nameof(welcomeMessage), ChatBotConsts.MaxMessageLength);
    }

    public virtual void SetCompletionMessage(string? completionMessage)
    {
        CompletionMessage = NormalizeOptional(completionMessage, nameof(completionMessage), ChatBotConsts.MaxMessageLength);
    }

    public virtual void SetDefaultConversationKind(string kind)
    {
        DefaultConversationKind = Check.NotNullOrWhiteSpace(kind, nameof(kind), ChatBotConsts.MaxKindLength).Trim();
    }

    public virtual void SetDefaultAccessMode(string accessMode)
    {
        DefaultAccessMode = Check.NotNullOrWhiteSpace(accessMode, nameof(accessMode), ChatBotConsts.MaxKindLength).Trim();
    }

    public virtual void SetPromptTemplateName(string? promptTemplateName)
    {
        PromptTemplateName = NormalizeOptional(promptTemplateName, nameof(promptTemplateName), ChatBotConsts.MaxPromptTemplateNameLength);
    }

    public virtual void SetPromptVariablesJson(string? promptVariablesJson)
    {
        PromptVariablesJson = NormalizeOptional(promptVariablesJson, nameof(promptVariablesJson), ChatBotConsts.MaxPromptVariablesJsonLength);
    }

    public virtual void SetAiWorkspaceName(string? aiWorkspaceName)
    {
        AiWorkspaceName = NormalizeOptional(aiWorkspaceName, nameof(aiWorkspaceName), ChatBotConsts.MaxWorkspaceNameLength);
    }

    public virtual void SetAiEnabled(bool aiEnabled)
    {
        AiEnabled = aiEnabled;
    }

    public virtual void SetHandoffMode(BotHandoffMode handoffMode)
    {
        HandoffMode = handoffMode;
    }

    public virtual void Enable()
    {
        IsEnabled = true;
    }

    public virtual void Disable()
    {
        IsEnabled = false;
    }

    public virtual void AssignIntakeFlow(Guid flowId)
    {
        IntakeFlowId = flowId;
    }

    public virtual void ClearIntakeFlow()
    {
        IntakeFlowId = null;
    }

    public static string NormalizeSlug(string slug)
    {
        var value = Check.NotNullOrWhiteSpace(slug, nameof(slug), ChatBotConsts.MaxSlugLength).Trim().ToLowerInvariant();
        if (value.Any(ch => !(char.IsAsciiLetterOrDigit(ch) || ch is '-' or '_')))
        {
            throw new BusinessException(ChatBotErrorCodes.InvalidSlug);
        }

        return value;
    }

    protected virtual string? NormalizeOptional(string? value, string parameterName, int maxLength)
    {
        return value.IsNullOrWhiteSpace()
            ? null
            : Check.Length(value.Trim(), parameterName, maxLength);
    }
}
