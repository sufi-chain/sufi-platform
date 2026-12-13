using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

/// <summary>
/// Exposes every <see cref="IPlatformHooshvareSeedSource"/> implementation under that interface, so the
/// editor's "reset to defaults" (<c>GetPlatformSeedAsync</c>) can find the module seeds. Without it,
/// ABP's naming convention registers the seed contributors only as <c>IDataSeedContributor</c> and themselves.
/// </summary>
public static class PlatformHooshvareSeedSourceExposure
{
    public static void Expose(IOnServiceExposingContext context)
    {
        if (context.ImplementationType == null
            || !typeof(IPlatformHooshvareSeedSource).IsAssignableFrom(context.ImplementationType))
        {
            return;
        }

        var serviceIdentifier = new ServiceIdentifier(typeof(IPlatformHooshvareSeedSource));
        if (!context.ExposedTypes.Contains(serviceIdentifier))
        {
            context.ExposedTypes.Add(serviceIdentifier);
        }
    }
}