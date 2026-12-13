using Volo.Abp.Threading;

namespace SufiChain.SufiPlatform.SufiForms;

public static class SufiFormsGlobalFeatureConfigurator
{
    private static readonly OneTimeRunner OneTimeRunner = new();

    public static void Configure()
    {
        OneTimeRunner.Run(() =>
        {
            /* Configure global features here — currently none required for SufiForms v1. */
        });
    }
}
