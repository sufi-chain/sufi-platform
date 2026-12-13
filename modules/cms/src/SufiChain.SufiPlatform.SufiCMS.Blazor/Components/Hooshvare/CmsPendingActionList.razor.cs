using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Components;

namespace SufiChain.SufiPlatform.SufiCMS.Blazor.Components.Hooshvare;

/// <summary>Timeline content for an assistant message that proposed one or more actions.</summary>
public partial class CmsPendingActionList : CMSComponentBase
{
    [Parameter] public IReadOnlyList<Guid> ActionIds { get; set; } = Array.Empty<Guid>();
    [Parameter] public CmsHooshvareConversation? Conversation { get; set; }
}
