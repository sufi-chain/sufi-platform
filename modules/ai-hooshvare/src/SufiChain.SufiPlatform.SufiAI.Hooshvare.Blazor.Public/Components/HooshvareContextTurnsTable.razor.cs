using Microsoft.AspNetCore.Components;

using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;



namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public.Components;



public partial class HooshvareContextTurnsTable : AIHooshvarePublicComponentBase

{

    [Parameter]

    public IReadOnlyList<HooshvareContextTurnDto> Turns { get; set; } = Array.Empty<HooshvareContextTurnDto>();



    [Parameter]

    public bool ShowAttributionHint { get; set; }

}

