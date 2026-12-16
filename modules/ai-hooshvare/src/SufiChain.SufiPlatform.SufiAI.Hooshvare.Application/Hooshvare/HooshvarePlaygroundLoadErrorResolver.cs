using Volo.Abp.Domain.Entities;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

/// <summary>
/// Maps a playground load failure to a localized resource key so the Blazor page can
/// show a localized error instead of letting the exception tear down the circuit.
/// </summary>
public static class HooshvarePlaygroundLoadErrorResolver
{
    public const string GenericKey = "Hooshvare:PlaygroundLoadFailed";
    public const string NotFoundKey = "AIHooshvare:HooshvareNotFound";

    public static string ResolveKey(Exception exception) =>
        exception is EntityNotFoundException ? NotFoundKey : GenericKey;
}
