using Volo.Abp;
using Volo.Abp.Domain.Services;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot.Definitions;

public class BotDefinitionManager : DomainService
{
    protected IBotDefinitionRepository Repository { get; }

    public BotDefinitionManager(IBotDefinitionRepository repository)
    {
        Repository = repository;
    }

    public virtual async Task<BotDefinition> CreateAsync(
        string name,
        string slug,
        string defaultConversationKind = "Support",
        string defaultAccessMode = "PublicAnonymous",
        CancellationToken cancellationToken = default)
    {
        var normalized = BotDefinition.NormalizeSlug(slug);
        await EnsureSlugAvailableAsync(normalized, null, cancellationToken);
        return new BotDefinition(
            GuidGenerator.Create(),
            CurrentTenant.Id,
            name,
            normalized,
            defaultConversationKind,
            defaultAccessMode);
    }

    public virtual async Task ChangeSlugAsync(
        BotDefinition definition,
        string slug,
        CancellationToken cancellationToken = default)
    {
        var normalized = BotDefinition.NormalizeSlug(slug);
        await EnsureSlugAvailableAsync(normalized, definition.Id, cancellationToken);
        definition.SetSlug(normalized);
    }

    protected virtual async Task EnsureSlugAvailableAsync(
        string slug,
        Guid? exceptId,
        CancellationToken cancellationToken)
    {
        var existing = await Repository.FindBySlugAsync(slug, cancellationToken);
        if (existing != null && existing.Id != exceptId)
        {
            throw new BusinessException(ChatBotErrorCodes.DuplicateSlug)
                .WithData("slug", slug);
        }
    }
}
