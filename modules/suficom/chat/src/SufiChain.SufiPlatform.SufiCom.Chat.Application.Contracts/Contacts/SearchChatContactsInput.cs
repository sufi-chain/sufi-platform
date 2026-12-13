using SufiChain.SufiPlatform.Application.Dtos;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Contacts;

public class SearchChatContactsInput : PagedAndSortedResultRequestDto
{
    public string? Filter { get; set; }

    public bool OnlineOnly { get; set; }
}
