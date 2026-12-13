using System.IO;
using Shouldly;
using SufiChain.SufiPlatform.Testing;
using Xunit;

namespace SufiChain.SufiPlatform.OpenIddict.Tests;

[CollectionDefinition("SourceTreeEnv", DisableParallelization = true)]
public class SourceTreeEnvCollection;

[Collection("SourceTreeEnv")]
public class SourceTreeTests
{
    [Fact]
    public void Platform_root_contains_the_solution_and_modules()
    {
        var root = SourceTree.PlatformRoot;

        File.Exists(Path.Combine(root, "SufiChain.SufiPlatform.slnx")).ShouldBeTrue();
        Directory.Exists(Path.Combine(root, "modules")).ShouldBeTrue();
    }

    [Fact]
    public void Bad_platform_root_override_names_the_variable()
    {
        var previous = Environment.GetEnvironmentVariable("SUFI_PLATFORM_ROOT");
        var bad = Path.Combine(Path.GetTempPath(), "sufi-not-a-platform-root-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(bad);
        try
        {
            Environment.SetEnvironmentVariable("SUFI_PLATFORM_ROOT", bad);
            var error = Should.Throw<DirectoryNotFoundException>(() => _ = SourceTree.PlatformRoot);
            error.Message.ShouldContain("SUFI_PLATFORM_ROOT");
            error.Message.ShouldContain(bad);
        }
        finally
        {
            Environment.SetEnvironmentVariable("SUFI_PLATFORM_ROOT", previous);
            Directory.Delete(bad, recursive: true);
        }
    }

    [Fact]
    public void Chain_root_is_null_or_a_checkout_with_hosts()
    {
        var chain = SourceTree.ChainRoot;
        if (chain is null)
        {
            return;
        }

        File.Exists(Path.Combine(chain, ".gitmodules")).ShouldBeTrue();
        Directory.Exists(Path.Combine(chain, "hosts")).ShouldBeTrue();
    }
}
