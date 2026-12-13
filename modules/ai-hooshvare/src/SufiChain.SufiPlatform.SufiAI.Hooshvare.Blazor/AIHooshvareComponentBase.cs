using SufiChain.SufiPlatform.SufiAI.Hooshvare;
using SufiChain.SufiPlatform.SufiAI.Workspaces;
using SufiChain.SufiPlatform.UI.Blazor;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor;

public abstract class AIHooshvareComponentBase : SufiComponentBase
{
    protected AIHooshvareComponentBase()
    {
        LocalizationResource = typeof(AIHooshvareResource);
    }

    protected IWorkspaceAppService WorkspaceAppService =>
        LazyGetRequiredService(ref _workspaceAppService);
    private IWorkspaceAppService? _workspaceAppService;
}
