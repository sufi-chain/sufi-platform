using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.SufiCom.Chat.Permissions;
using Volo.Abp.Application.Services;
using Volo.Abp.Authorization;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Sessions;

[Authorize(ChatPermissions.Sessions.Manage)]
public class EmptyAssistantSessionAppService : ApplicationService, IEmptyAssistantSessionAppService
{
    private readonly EmptyAssistantSessionSweep _sweep;

    public EmptyAssistantSessionAppService(EmptyAssistantSessionSweep sweep)
    {
        _sweep = sweep;
    }

    public virtual async Task<int> PreviewAsync()
    {
        EnsureHost();
        return await _sweep.SweepAsync(dryRun: true);
    }

    public virtual async Task<int> CloseAsync()
    {
        EnsureHost();
        var closed = await _sweep.SweepAsync(dryRun: false);
        Logger.LogInformation("Host closed {ClosedCount} empty assistant session(s).", closed);
        return closed;
    }

    private void EnsureHost()
    {
        if (CurrentTenant.Id != null)
        {
            throw new AbpAuthorizationException();
        }
    }
}
