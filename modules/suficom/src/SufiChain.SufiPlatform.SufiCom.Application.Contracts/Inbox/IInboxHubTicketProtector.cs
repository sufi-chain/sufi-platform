using System.Security.Claims;

namespace SufiChain.SufiPlatform.SufiCom.Inbox;

public interface IInboxHubTicketProtector
{
    string? Protect(ClaimsPrincipal principal);

    ClaimsPrincipal? Unprotect(string ticket);
}
