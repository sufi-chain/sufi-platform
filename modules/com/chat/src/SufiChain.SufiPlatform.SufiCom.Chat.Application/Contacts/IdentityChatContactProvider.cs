using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.Identity;
using SufiChain.SufiPlatform.Identity.Integration;
using Volo.Abp.Users;
using IdentityUserData = SufiChain.SufiPlatform.Identity.UserData;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Contacts;

/// <summary>
/// Resolves chat contacts via Identity's user IntegrationService (no Domain repository coupling).
/// </summary>
public class IdentityChatContactProvider : IChatContactProvider
{
    protected IIdentityUserIntegrationService UserIntegrationService { get; }
    protected ICurrentUser CurrentUser { get; }

    public IdentityChatContactProvider(
        IIdentityUserIntegrationService userIntegrationService,
        ICurrentUser currentUser)
    {
        UserIntegrationService = userIntegrationService;
        CurrentUser = currentUser;
    }

    public virtual async Task<PagedResultDto<ChatContactDto>> SearchAsync(SearchChatContactsInput input)
    {
        var filter = input.Filter?.Trim();
        if (filter.IsNullOrWhiteSpace() || filter.Length < ChatContactSearchConsts.MinFilterLength)
        {
            return new PagedResultDto<ChatContactDto>(0, []);
        }

        var result = await UserIntegrationService.SearchAsync(new UserLookupSearchInputDto
        {
            Filter = filter,
            Sorting = input.Sorting,
            MaxResultCount = input.MaxResultCount,
            SkipCount = input.SkipCount
        });

        var contacts = result.Items
            .Where(user => user.IsActive && user.Id != CurrentUser.Id)
            .Select(MapToContact)
            .ToList();

        return new PagedResultDto<ChatContactDto>(contacts.Count, contacts);
    }

    protected virtual ChatContactDto MapToContact(IdentityUserData user)
    {
        var displayName = $"{user.Name} {user.Surname}".Trim();
        if (displayName.IsNullOrWhiteSpace())
        {
            displayName = user.UserName;
        }

        return new ChatContactDto
        {
            Id = user.Id,
            TenantId = user.TenantId,
            UserName = user.UserName,
            Name = user.Name,
            Surname = user.Surname,
            Email = user.Email,
            DisplayName = displayName,
            IsOnline = false
        };
    }
}
