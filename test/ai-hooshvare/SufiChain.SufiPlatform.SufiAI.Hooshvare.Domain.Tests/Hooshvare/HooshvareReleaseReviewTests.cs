using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.Localization;
using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

public class HooshvareReleaseReviewTests
{
    [Fact]
    public void Shortcut_localizer_falls_back_to_english_when_culture_is_missing()
    {
        var document = new HooshvareShortcutPromptsDocument
        {
            Version = HooshvareShortcutPromptsDocument.CurrentVersion,
            ResourceName = "AIHooshvare",
            DefaultCulture = "",
            Keys = ["Hooshvare:MissingShortcut"]
        };
        var factory = new CultureCapturingLocalizerFactory();

        document.ResolveWithLocalizer(factory, culture: null);

        factory.LastCulture.ShouldBe("en");
        HooshvareShortcutPromptsDocument.Resolve(
                """{"version":1,"defaultCulture":"","cultures":{"en":["Ask in English"],"fa":["بپرس"]}}""",
                culture: "de")
            .ShouldBe(["Ask in English"]);
    }

    [Fact]
    public void Chat_home_agent_maps_to_the_chat_localization_resource()
    {
        PlatformHooshvareKeys.GetLocalizationResourceNameOrNull(PlatformHooshvareKeys.ChatHomeAgent)
            .ShouldBe(PlatformHooshvareKeys.LocalizationResources.Chat);
        PlatformHooshvareKeys.GetLocalizationResourceNameOrNull(PlatformHooshvareKeys.HooshvareCoach)
            .ShouldBeNull();
    }

    [Theory]
    [InlineData("en")]
    [InlineData("fa")]
    [InlineData("ar")]
    [InlineData("es")]
    public void Localization_includes_release_review_keys(string culture)
    {
        var path = Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory,
            "..", "..", "..", "..", "..", "..",
            "modules", "ai-hooshvare", "src",
            "SufiChain.SufiPlatform.SufiAI.Hooshvare.Domain.Shared",
            "Localization", "SufiAIHooshvare", culture + ".json"));
        using var document = JsonDocument.Parse(File.ReadAllText(path));
        var texts = document.RootElement.GetProperty("texts");
        foreach (var key in new[]
                 {
                     "Hooshvare:RagReason:EmbeddingModelRetired",
                     "AIHooshvare:InvalidAgentSchedule",
                     "AIHooshvare:AgentSessionRequired",
                     "AIHooshvare:AgentAlreadyActive",
                     "AIHooshvare:AgentSkillNameRequired",
                     "AIHooshvare:AgentScheduleIncomplete",
                     "AIHooshvare:InvalidAgentRunSteps",
                     "AIHooshvare:InvalidAgentApprovalRule",
                     "AIHooshvare:InvalidAgentGovernanceBudget",
                     "AIHooshvare:AgentProjectOutOfScope",
                     "AIHooshvare:AgentCalendarOutOfScope",
                     "AIHooshvare:DefaultCalendarCannotDetach",
                     "AIHooshvare:AgentQuestionMissing",
                     "AIHooshvare:AgentUserRequired",
                     "Hooshvare:SelectorLabel",
                     "Hooshvare:SelectorPlaceholder",
                     "Hooshvare:AskAi",
                     "Hooshvare:AiNotConfigured",
                     "Hooshvare:AgentApprovalMissingPayload",
                     "Hooshvare:AgentApprovalToolNotFound",
                     "Hooshvare:AgentApprovalFailed",
                     "Hooshvare:RagProjectsUnavailable",
                     "Hooshvare:ContextSegment:ReplyLanguage",
                     "Hooshvare:RagReason:RagProjectBindingRequired",
                     "Hooshvare:RagReason:UnboundRagProject",
                     "Hooshvare:RagReason:RagProjectSelectionRequired",
                     "Hooshvare:CalendarKind:Default",
                     "Hooshvare:CalendarKind:Personal",
                     "Hooshvare:CalendarKind:Public",
                     "Hooshvare:HandoffMode:Waiting",
                     "Hooshvare:HandoffMode:Operator",
                     "Hooshvare:HandoffMode:Ai"
                 })
        {
            texts.TryGetProperty(key, out var value).ShouldBeTrue(key);
            value.GetString().ShouldNotBeNullOrWhiteSpace();
        }
    }

    private sealed class CultureCapturingLocalizerFactory : IStringLocalizerFactory, IAbpStringLocalizerFactory
    {
        public string? LastCulture { get; private set; }

        public IStringLocalizer Create(Type resourceSource) => new CultureCapturingLocalizer(this);

        public IStringLocalizer Create(string baseName, string location) => new CultureCapturingLocalizer(this);

        public IStringLocalizer? CreateByResourceNameOrNull(string resourceName) => new CultureCapturingLocalizer(this);

        public Task<IStringLocalizer?> CreateByResourceNameOrNullAsync(string resourceName) =>
            Task.FromResult<IStringLocalizer?>(new CultureCapturingLocalizer(this));

        public IStringLocalizer? CreateDefaultOrNull() => new CultureCapturingLocalizer(this);

        private sealed class CultureCapturingLocalizer : IStringLocalizer
        {
            private readonly CultureCapturingLocalizerFactory _factory;

            public CultureCapturingLocalizer(CultureCapturingLocalizerFactory factory) => _factory = factory;

            public LocalizedString this[string name]
            {
                get
                {
                    _factory.LastCulture = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
                    return new LocalizedString(name, name, resourceNotFound: true);
                }
            }

            public LocalizedString this[string name, params object[] arguments] => this[name];

            public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => [];
        }
    }
}
