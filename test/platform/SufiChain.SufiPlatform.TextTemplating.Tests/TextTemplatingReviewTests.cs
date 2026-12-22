using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.TextTemplating;
using SufiChain.SufiPlatform.TextTemplating.Scriban;
using Volo.Abp;
using Volo.Abp.StaticDefinitions;
using Xunit;

namespace SufiChain.SufiPlatform.TextTemplating.Tests;

public class TextTemplatingReviewTests
{
    [Fact]
    public async Task Content_provider_honors_tryDefaults_false()
    {
        var definition = new TemplateDefinition("Welcome", defaultCultureName: "en")
        {
            IsInlineLocalized = false
        };
        var manager = Substitute.For<ITemplateDefinitionManager>();
        manager.GetAsync("Welcome").Returns(definition);

        var contributor = new CultureContributor(new Dictionary<string, string>
        {
            ["en"] = "hello-en"
        });
        var services = new ServiceCollection();
        services.AddSingleton(contributor);
        var provider = new TemplateContentProvider(
            manager,
            services.BuildServiceProvider().GetRequiredService<IServiceScopeFactory>(),
            Options.Create(CreateOptions(typeof(CultureContributor))));

        var missing = await provider.GetContentOrNullAsync(
            "Welcome",
            cultureName: "fa",
            tryDefaults: false,
            useCurrentCultureIfCultureNameIsNull: false);

        missing.ShouldBeNull();

        var fallback = await provider.GetContentOrNullAsync(
            "Welcome",
            cultureName: "fa",
            tryDefaults: true,
            useCurrentCultureIfCultureNameIsNull: false);

        fallback.ShouldBe("hello-en");
    }

    [Fact]
    public async Task DeletedTemplates_are_removed_from_the_static_store()
    {
        var services = new ServiceCollection();
        services.AddTransient<KeepAndDropProvider>();
        var options = CreateOptions();
        options.DefinitionProviders.Add<KeepAndDropProvider>();
        options.DeletedTemplates.Add("DropMe");

        var cache = Substitute.For<IStaticDefinitionCache<TemplateDefinition, Dictionary<string, TemplateDefinition>>>();
        cache.GetOrCreateAsync(Arg.Any<Func<Task<Dictionary<string, TemplateDefinition>>>>())
            .Returns(call => call.Arg<Func<Task<Dictionary<string, TemplateDefinition>>>>()());

        var store = new StaticTemplateDefinitionStore(
            services.BuildServiceProvider(),
            Options.Create(options),
            cache);

        var names = (await store.GetAllAsync()).Select(definition => definition.Name).ToArray();
        names.ShouldBe(["KeepMe"]);
        (await store.GetOrNullAsync("DropMe")).ShouldBeNull();
    }

    [Fact]
    public async Task Null_dynamic_store_GetAsync_throws_for_undefined_templates()
    {
        var store = new NullIDynamicTemplateDefinitionStore();
        var error = await Should.ThrowAsync<AbpException>(() => store.GetAsync("Missing"));
        error.Message.ShouldContain("Missing");
        (await store.GetOrNullAsync("Missing")).ShouldBeNull();
    }

    [Fact]
    public async Task Scriban_renders_model_properties_and_rejects_missing_or_invalid_content()
    {
        var definition = new TemplateDefinition("Hello").WithScribanEngine();
        var manager = Substitute.For<ITemplateDefinitionManager>();
        manager.GetAsync("Hello").Returns(definition);

        var content = Substitute.For<ITemplateContentProvider>();
        content.GetContentOrNullAsync(definition, Arg.Any<string?>(), Arg.Any<bool>(), Arg.Any<bool>())
            .Returns("Hello {{ model.name }}");

        var localizerFactory = Substitute.For<IStringLocalizerFactory>();
        var engine = new ScribanTemplateRenderingEngine(manager, content, localizerFactory);
        var rendered = await engine.RenderAsync("Hello", new { Name = "Ada" });
        rendered.ShouldBe("Hello Ada");

        content.GetContentOrNullAsync(definition, Arg.Any<string?>(), Arg.Any<bool>(), Arg.Any<bool>())
            .Returns((string?)null);
        var missing = await Should.ThrowAsync<AbpException>(() => engine.RenderAsync("Hello"));
        missing.Message.ShouldContain("Hello");

        content.GetContentOrNullAsync(definition, Arg.Any<string?>(), Arg.Any<bool>(), Arg.Any<bool>())
            .Returns("{{ if }}");
        var invalid = await Should.ThrowAsync<AbpException>(() => engine.RenderAsync("Hello"));
        invalid.Message.ShouldContain("parse errors");
    }

    [Fact]
    public async Task Scriban_does_not_mutate_the_caller_global_context_and_blocks_methods()
    {
        var definition = new TemplateDefinition("Hello").WithScribanEngine();
        var manager = Substitute.For<ITemplateDefinitionManager>();
        manager.GetAsync("Hello").Returns(definition);

        var content = Substitute.For<ITemplateContentProvider>();
        content.GetContentOrNullAsync(definition, Arg.Any<string?>(), Arg.Any<bool>(), Arg.Any<bool>())
            .Returns("{{ helper }} {{ model.get_secret }}");

        var localizerFactory = Substitute.For<IStringLocalizerFactory>();
        var engine = new ScribanTemplateRenderingEngine(manager, content, localizerFactory);

        var globalContext = new Dictionary<string, object>
        {
            ["helper"] = "ok"
        };

        var rendered = await engine.RenderAsync("Hello", new SecretModel(), globalContext: globalContext);
        rendered.ShouldContain("ok");
        rendered.ShouldNotContain("leaked");
        globalContext.ContainsKey("content").ShouldBeFalse();
    }

    private static SufiTextTemplatingOptions CreateOptions(Type? contributorType = null)
    {
        var options = new SufiTextTemplatingOptions();
        if (contributorType != null)
        {
            options.ContentContributors.Add(contributorType);
        }

        return options;
    }

    private sealed class CultureContributor : ITemplateContentContributor
    {
        private readonly IReadOnlyDictionary<string, string> _content;

        public CultureContributor(IReadOnlyDictionary<string, string> content)
        {
            _content = content;
        }

        public Task<string?> GetOrNullAsync(TemplateContentContributorContext context)
        {
            if (context.Culture != null && _content.TryGetValue(context.Culture, out var value))
            {
                return Task.FromResult<string?>(value);
            }

            return Task.FromResult<string?>(null);
        }
    }

    private sealed class KeepAndDropProvider : TemplateDefinitionProvider
    {
        public override void Define(ITemplateDefinitionContext context)
        {
            context.Add(new TemplateDefinition("KeepMe"));
            context.Add(new TemplateDefinition("DropMe"));
        }
    }

    private sealed class SecretModel
    {
        public string Name { get; } = "Ada";

        public string GetSecret() => "leaked";
    }
}
