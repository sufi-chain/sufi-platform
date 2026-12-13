using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.DataProtection;
using SufiChain.SufiPlatform.SufiCom.Inbox;

namespace SufiChain.SufiPlatform.SufiCom.Blazor.Server.Services;

public class DataProtectionInboxHubTicketProtector : IInboxHubTicketProtector
{
    public const string ProtectorPurpose = "SufiChain.SufiPlatform.SufiCom.Inbox.HubTicket.v1";

    protected static readonly TimeSpan TicketLifetime = TimeSpan.FromMinutes(5);

    protected ITimeLimitedDataProtector Protector { get; }

    public DataProtectionInboxHubTicketProtector(IDataProtectionProvider dataProtectionProvider)
    {
        Protector = dataProtectionProvider.CreateProtector(ProtectorPurpose).ToTimeLimitedDataProtector();
    }

    public virtual string? Protect(ClaimsPrincipal principal)
    {
        if (principal.Identity?.IsAuthenticated != true)
        {
            return null;
        }

        using var stream = new MemoryStream();
        using (var writer = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true))
        {
            principal.WriteTo(writer);
        }

        return Protector.Protect(Convert.ToBase64String(stream.ToArray()), TicketLifetime);
    }

    public virtual ClaimsPrincipal? Unprotect(string ticket)
    {
        try
        {
            var payload = Protector.Unprotect(ticket);
            using var stream = new MemoryStream(Convert.FromBase64String(payload));
            using var reader = new BinaryReader(stream, Encoding.UTF8, leaveOpen: true);
            return new ClaimsPrincipal(reader);
        }
        catch
        {
            return null;
        }
    }
}
