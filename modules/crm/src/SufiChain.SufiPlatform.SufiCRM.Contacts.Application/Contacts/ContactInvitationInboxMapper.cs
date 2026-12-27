using SufiChain.SufiPlatform.SufiWorks.LiveChat.Inboxes;

namespace SufiChain.SufiPlatform.SufiCRM.Contacts.Contacts;

internal static class ContactInvitationInboxMapper
{
    public static ContactInvitationOnboardingInboxDto ToCrmDto(LiveChatInboxConfigDto inbox)
        => new()
        {
            Id = inbox.Id,
            ProjectId = inbox.ProjectId,
            Name = inbox.Name,
            Slug = inbox.Slug,
            IsActive = inbox.IsActive,
            EmbedToken = inbox.EmbedToken
        };
}
