using Shouldly;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using Xunit;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare;

public class HooshvareRuntimeOptions_Tests
{
    [Fact]
    public void Composer_toolbar_defaults_keep_emoji_on_and_other_tools_off()
    {
        var toolbar = new HooshvareRuntimeOptions().GetComposerToolbar(allowUserModelSelection: false);

        toolbar.AllowEmoji.ShouldBeTrue();
        toolbar.AllowAudio.ShouldBeFalse();
        toolbar.AllowAttachment.ShouldBeFalse();
        toolbar.AllowContext.ShouldBeFalse();
        toolbar.AllowModelSelector.ShouldBeFalse();
    }

    [Fact]
    public void Composer_toolbar_copies_runtime_flags_and_model_selection()
    {
        var toolbar = new HooshvareRuntimeOptions
        {
            AllowComposerEmoji = false,
            AllowComposerAudio = true,
            AllowComposerAttachment = true,
            AllowComposerContext = true
        }.GetComposerToolbar(allowUserModelSelection: true);

        toolbar.AllowEmoji.ShouldBeFalse();
        toolbar.AllowAudio.ShouldBeTrue();
        toolbar.AllowAttachment.ShouldBeTrue();
        toolbar.AllowContext.ShouldBeTrue();
        toolbar.AllowModelSelector.ShouldBeTrue();
    }

    [Fact]
    public void Composer_toolbar_resolve_inherits_null_overrides()
    {
        var inherited = new HooshvareComposerToolbarOptions
        {
            AllowEmoji = false,
            AllowAudio = true,
            AllowAttachment = false,
            AllowModelSelector = true,
            AllowContext = false
        };

        var resolved = HooshvareComposerToolbarOptions.Resolve(
            inherited,
            allowEmoji: null,
            allowAudio: false,
            allowAttachment: true,
            allowModelSelector: null,
            allowContext: true);

        resolved.AllowEmoji.ShouldBeFalse();
        resolved.AllowAudio.ShouldBeFalse();
        resolved.AllowAttachment.ShouldBeTrue();
        resolved.AllowModelSelector.ShouldBeTrue();
        resolved.AllowContext.ShouldBeTrue();
    }

    [Fact]
    public void Seed_definition_keeps_typed_runtime_options()
    {
        var seed = new PlatformHooshvareSeedDefinition();

        seed.RuntimeOptions.ShouldNotBeNull();
        seed.RuntimeOptions.RagMetadataFilters.ShouldBeEmpty();
        seed.RuntimeOptions.AllowedMcpToolNames.ShouldBeEmpty();
        seed.EntityVersion.ShouldBe(0);
        seed.DefaultEnabled.ShouldBeTrue();
        Enum.IsDefined(typeof(HooshvareKind), HooshvareKind.Agent).ShouldBeTrue();
    }
}
