using System.Runtime.CompilerServices;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.HelpDesk.MongoDB.Tests;

internal static class HelpDeskMongoGuidInitializer
{
    [ModuleInitializer]
    internal static void Initialize()
    {
        // Register the Standard Guid serializer before any test automaps Entity<Guid>.
        // A later test that registers its own serializer races this and leaves the base
        // Id member on GuidRepresentation.Unspecified for the rest of the process.
        RuntimeHelpers.RunClassConstructor(typeof(AbpMongoDbModule).TypeHandle);
    }
}
