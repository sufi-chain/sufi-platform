using System.Collections.Generic;
using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.SufiCMS.PendingActions;

namespace SufiChain.SufiPlatform.SufiCMS.Blazor.Components.Hooshvare;

public partial class CmsPendingActionPageList : CMSComponentBase
{
    [Parameter] public List<CmsPendingActionPayloads.SiteDraftPage> Pages { get; set; } = new();
}
