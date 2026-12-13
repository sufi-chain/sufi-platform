using System.Security.Claims;

namespace SufiChain.SufiPlatform.SufiCom.Inbox;

public class NullInboxHubTicketProtector : IInboxHubTicketProtector
{
    public string? Protect(ClaimsPrincipal principal) => null;

    public ClaimsPrincipal? Unprotect(string ticket) => null;
}
