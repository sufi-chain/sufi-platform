using Microsoft.Extensions.Localization;
using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;
using Volo.Abp.Localization;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Pages.Admin;

internal static class AssistantSessionTitle
{
    private static readonly string[] Resources = ["SufiCMS", "SufiCom", "SufiAIHooshvare", "SufiForms", "HelpDesk"];

    public static string Format(ChatSessionListDto session, IStringLocalizer localizer, IStringLocalizerFactory factory) =>
        AssistantSessionProperties.Format(session.ExtraProperties, session.Title, key => Localize(key, localizer, factory));

    private static string? Localize(string key, IStringLocalizer localizer, IStringLocalizerFactory factory)
    {
        var own = localizer[key];
        if (!own.ResourceNotFound && !string.Equals(own.Value, key, StringComparison.Ordinal))
        {
            return own.Value;
        }

        foreach (var resource in Resources)
        {
            try
            {
                var created = factory.CreateByResourceNameOrNull(resource);
                if (created == null)
                {
                    continue;
                }

                var value = created[key];
                if (!value.ResourceNotFound && !string.Equals(value.Value, key, StringComparison.Ordinal))
                {
                    return value.Value;
                }
            }
            catch (Exception)
            {
                // A host that does not load that module still shows the stored name.
            }
        }

        return null;
    }
}
