using System;
using System.IO;
using Xunit;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public.Tests;

/// <summary>
/// sufi-chain#340: "reset to defaults" crashed the editor because no IPlatformHooshvareSeedSource was
/// registered (ABP's default exposure skips interfaces whose name does not match the class name), and the
/// resulting PlatformSeedNotFound escaped the Blazor handler and killed the circuit.
/// </summary>
public class HooshvareResetToDefaultsSourceTests
{
    private const string AppRoot = "modules/ai-hooshvare/src/SufiChain.SufiPlatform.SufiAI.Hooshvare.Application/";

    [Fact]
    public void Application_module_exposes_every_seed_contributor_as_a_seed_source()
    {
        var module = Read(AppRoot + "SufiAIHooshvareApplicationModule.cs");
        var exposure = Read(AppRoot + "Hooshvare/PlatformHooshvareSeedSourceExposure.cs");

        Assert.Contains("PreConfigureServices", module);
        Assert.Contains("context.Services.OnExposing(PlatformHooshvareSeedSourceExposure.Expose)", module);
        Assert.Contains("typeof(IPlatformHooshvareSeedSource).IsAssignableFrom(context.ImplementationType)", exposure);
        Assert.Contains("new ServiceIdentifier(typeof(IPlatformHooshvareSeedSource))", exposure);
    }

    [Fact]
    public void Reset_to_defaults_runs_inside_the_error_handling_wrapper()
    {
        var code = Read("modules/ai-hooshvare/src/SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor/Pages/AI/Hooshvare/HooshvareEditorPage.razor.cs");
        var start = code.IndexOf("ConfirmResetToDefaultAsync(", StringComparison.Ordinal);
        Assert.True(start >= 0);
        var body = code.Substring(start, Math.Min(1500, code.Length - start));

        Assert.Contains("ExecuteWithLoadingAsync(", body);
        Assert.Contains("operationKey: \"reset-defaults\"", body);
        Assert.True(body.IndexOf("ExecuteWithLoadingAsync(", StringComparison.Ordinal) < body.IndexOf("ApplyPlatformSeedAsync()", StringComparison.Ordinal));
    }

    private static string Read(string relative)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var candidate = Path.Combine(dir.FullName, relative.Replace('/', Path.DirectorySeparatorChar));
            if (File.Exists(candidate))
            {
                return File.ReadAllText(candidate);
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException(relative);
    }
}