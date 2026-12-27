using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Logging;
using Shouldly;
using SufiChain.SufiPlatform.AspNetCore;
using Xunit;

namespace SufiChain.SufiPlatform.AspNetCore.Tests;

public class SharedHostPipelineTests
{
    [Fact]
    public async Task Error_response_is_non_empty_and_keeps_the_correlation_id()
    {
        await using var app = await StartAppAsync(permitLimit: 60);
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.First()) };
        using var request = new HttpRequestMessage(HttpMethod.Get, "/boom");
        request.Headers.TryAddWithoutValidation(SufiSharedHostPipeline.CorrelationHeaderName, "corr-wave-1f");

        using var response = await client.SendAsync(request);
        var body = await response.Content.ReadAsStringAsync();

        response.StatusCode.ShouldBe(HttpStatusCode.InternalServerError);
        body.Length.ShouldBeGreaterThan(0);
        body.ShouldContain("corr-wave-1f");
        response.Headers.GetValues(SufiSharedHostPipeline.CorrelationHeaderName).ShouldContain("corr-wave-1f");
    }

    [Fact]
    public async Task Public_policy_rejects_the_second_request()
    {
        await using var app = await StartAppAsync(permitLimit: 1);
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.First()) };

        (await client.GetAsync("/limited")).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await client.GetAsync("/limited")).StatusCode.ShouldBe(HttpStatusCode.TooManyRequests);
    }

    [Fact]
    public void Shared_pipeline_calls_rate_limiter_once_and_policies_are_registered()
    {
        var root = FindRepoRoot();
        var limiter = File.ReadAllText(Path.Combine(root, "framework/SufiChain.SufiPlatform.AspNetCore/SufiPublicRateLimiter.cs"));
        var pipeline = File.ReadAllText(Path.Combine(root, "framework/SufiChain.SufiPlatform.AspNetCore/SufiSharedHostPipeline.cs"));
        CountOf(limiter, "UseRateLimiter(").ShouldBe(1);
        CountOf(pipeline, "UseRateLimiter(").ShouldBe(0);
        foreach (var name in SufiPublicRateLimiter.PolicyNames)
        {
            limiter.ShouldContain(name);
        }

        var productionFiles = Directory.GetFiles(Path.Combine(root, "framework"), "*.cs", SearchOption.AllDirectories)
            .Concat(Directory.GetFiles(Path.Combine(root, "modules"), "*.cs", SearchOption.AllDirectories))
            .Concat(Directory.GetFiles(Path.Combine(root, "templates"), "*.cs", SearchOption.AllDirectories))
            .Where(path => !path.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}")
                && !path.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}"));
        var useCalls = productionFiles
            .Select(path => (path, count: CountOf(File.ReadAllText(path), "UseRateLimiter(")))
            .Where(item => item.count > 0)
            .ToArray();
        useCalls.Length.ShouldBe(1);
        useCalls[0].count.ShouldBe(1);
        Path.GetFileName(useCalls[0].path).ShouldBe("SufiPublicRateLimiter.cs");

        var registered = new HashSet<string>(SufiPublicRateLimiter.PolicyNames, StringComparer.Ordinal);
        var openIddict = File.ReadAllText(Path.Combine(
            root,
            "modules/openiddict/src/SufiChain.SufiPlatform.OpenIddict.AspNetCore/OpenIddictTokenRateLimiter.cs"));
        var policyName = Regex.Match(openIddict, "PolicyName = \"([^\"]+)\"").Groups[1].Value;
        policyName.ShouldBe("OpenIddictToken");
        openIddict.ShouldContain("AddPolicy(PolicyName");
        registered.Add(policyName);

        var attribute = new Regex("""(?:EnableRateLimiting|RequireRateLimiting)\(\s*"([^"]+)"\s*\)""");
        foreach (var file in productionFiles)
        {
            foreach (Match match in attribute.Matches(File.ReadAllText(file)))
            {
                registered.ShouldContain(match.Groups[1].Value);
            }
        }
    }

    private static async Task<WebApplication> StartAppAsync(int permitLimit)
    {
        var builder = WebApplication.CreateBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Services.AddSufiPublicRateLimiter(permitLimit);
        var app = builder.Build();
        app.UseSharedHostPipeline();
        app.UseRouting();
        app.UseSufiPublicRateLimiter();
        app.UseEndpoints(endpoints =>
        {
            endpoints.MapSufiErrorEndpoint();
            endpoints.Map("/boom", _ => throw new InvalidOperationException("boom"));
            endpoints.MapGet("/limited", () => Results.Text("ok"))
                .RequireRateLimiting(SufiPublicRateLimiter.SufiWorksPublicSearch);
        });
        await app.StartAsync();
        return app;
    }

    private static int CountOf(string text, string value)
    {
        var count = 0;
        var index = 0;
        while ((index = text.IndexOf(value, index, StringComparison.Ordinal)) >= 0)
        {
            count++;
            index += value.Length;
        }

        return count;
    }

    private static string FindRepoRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory != null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "SufiChain.SufiPlatform.slnx")))
            {
                return directory.FullName;
            }
        }

        throw new DirectoryNotFoundException("Repository root was not found.");
    }
}
