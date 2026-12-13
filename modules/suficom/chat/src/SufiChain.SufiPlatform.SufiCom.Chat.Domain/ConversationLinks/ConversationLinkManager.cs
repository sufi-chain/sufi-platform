using System;
using System.Threading.Tasks;
using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;
using Volo.Abp.Data;
using Volo.Abp.Domain.Services;

namespace SufiChain.SufiPlatform.SufiCom.Chat.ConversationLinks;

public class ConversationLinkManager : DomainService
{
    private readonly IConversationLinkRepository _conversationLinkRepository;

    public ConversationLinkManager(IConversationLinkRepository conversationLinkRepository)
    {
        _conversationLinkRepository = conversationLinkRepository;
    }

    public virtual async Task<ConversationLink> CreateAsync(
        ChatSession session,
        string linkedEntityType,
        string linkedEntityId,
        string? linkRole = null,
        ExtraPropertyDictionary? extraProperties = null)
    {
        var link = new ConversationLink(
            GuidGenerator.Create(),
            CurrentTenant.Id,
            session.Id,
            linkedEntityType,
            linkedEntityId,
            linkRole);

        if (extraProperties != null)
        {
            foreach (var extraProperty in extraProperties)
            {
                link.SetProperty(extraProperty.Key, extraProperty.Value);
            }
        }

        await _conversationLinkRepository.InsertAsync(link, autoSave: true);

        return link;
    }

    public virtual async Task<ConversationLink> CreateAsync(
        ChatSession session,
        string linkedEntityType,
        Guid linkedEntityId,
        string? linkRole = null,
        ExtraPropertyDictionary? extraProperties = null)
    {
        return await CreateAsync(
            session,
            linkedEntityType,
            linkedEntityId.ToString("D"),
            linkRole,
            extraProperties);
    }
}
