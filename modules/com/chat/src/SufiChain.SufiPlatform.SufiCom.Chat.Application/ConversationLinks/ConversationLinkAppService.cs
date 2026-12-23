using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.SufiCom.Chat.Mapping;
using SufiChain.SufiPlatform.SufiCom.Chat.Permissions;
using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;

namespace SufiChain.SufiPlatform.SufiCom.Chat.ConversationLinks;

[Authorize(ChatPermissions.Links.Default)]
public class ConversationLinkAppService : ChatAppService, IConversationLinkAppService
{
    protected IConversationLinkRepository ConversationLinkRepository { get; }
    protected IChatSessionRepository SessionRepository { get; }
    protected ConversationLinkManager ConversationLinkManager { get; }
    protected ChatApplicationMapper Mapper { get; }

    public ConversationLinkAppService(
        IConversationLinkRepository conversationLinkRepository,
        IChatSessionRepository sessionRepository,
        ConversationLinkManager conversationLinkManager,
        ChatApplicationMapper mapper)
    {
        ConversationLinkRepository = conversationLinkRepository;
        SessionRepository = sessionRepository;
        ConversationLinkManager = conversationLinkManager;
        Mapper = mapper;
    }

    [Authorize(ChatPermissions.Links.Manage)]
    public virtual async Task<ConversationLinkDto> CreateAsync(CreateConversationLinkInput input)
    {
        var session = await SessionRepository.GetAsync(input.SessionId);
        await EnsureCanAccessSessionAsync(session);
        var link = await ConversationLinkManager.CreateAsync(
            session,
            input.LinkedEntityType,
            input.LinkedEntityId,
            input.LinkRole,
            input.ExtraProperties);

        return Mapper.ToDto(link);
    }

    public virtual async Task<List<ConversationLinkDto>> GetBySessionAsync(Guid sessionId)
    {
        var session = await SessionRepository.GetAsync(sessionId);
        await EnsureCanAccessSessionAsync(session);
        var links = await ConversationLinkRepository.GetListBySessionAsync(sessionId);
        return links.Select(Mapper.ToDto).ToList();
    }

    public virtual async Task<List<ConversationLinkDto>> GetByEntityAsync(string linkedEntityType, Guid linkedEntityId)
    {
        var links = await ConversationLinkRepository.GetListByEntityAsync(linkedEntityType, linkedEntityId.ToString("D"));
        var visible = new List<ConversationLinkDto>();
        foreach (var link in links)
        {
            var session = await SessionRepository.FindAsync(link.SessionId);
            if (session != null && await CanAccessSessionAsync(session))
            {
                visible.Add(Mapper.ToDto(link));
            }
        }

        return visible;
    }

    [Authorize(ChatPermissions.Links.Manage)]
    public virtual async Task DeleteAsync(Guid linkId)
    {
        var link = await ConversationLinkRepository.GetAsync(linkId);
        var session = await SessionRepository.GetAsync(link.SessionId);
        await EnsureCanAccessSessionAsync(session);
        await ConversationLinkRepository.DeleteAsync(linkId);
    }
}
