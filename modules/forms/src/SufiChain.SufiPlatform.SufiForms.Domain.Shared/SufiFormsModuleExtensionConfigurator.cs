using Volo.Abp.Threading;

namespace SufiChain.SufiPlatform.SufiForms;

public static class SufiFormsModuleExtensionConfigurator
{
    private static readonly OneTimeRunner OneTimeRunner = new();

    public static void Configure()
    {
        OneTimeRunner.Run(() =>
        {
            /* Object extensions for SufiForms entities go here. */
        });
    }
}
