using Shouldly;
using Volo.Abp;
using Xunit;

namespace SufiChain.SufiPlatform.SufiAI;

public class SufiAIContract_Tests
{
    [Fact]
    public void Token_usage_falls_back_to_input_plus_output()
    {
        var usage = new SufiAITokenUsage { InputTokens = 3, OutputTokens = 4 };

        usage.HasUsage.ShouldBeTrue();
        usage.GetTotalOrSum().ShouldBe(7);
        new SufiAITokenUsage { TotalTokens = 11, InputTokens = 3, OutputTokens = 4 }
            .GetTotalOrSum()
            .ShouldBe(11);
    }

    [Fact]
    public void Tool_effect_resolves_read_only_and_rejects_conflicts()
    {
        var readOnly = new SufiAiMcpToolAttribute("kb.search", "Search") { ReadOnly = true };
        readOnly.TryGetEffect(out var readEffect, out var readRefusal).ShouldBeTrue();
        readEffect.ShouldBe(AgentActionEffect.Read);
        readRefusal.ShouldBeNull();

        var write = new SufiAiMcpToolAttribute("kb.write", "Write");
        write.TryGetEffect(out var writeEffect, out _).ShouldBeTrue();
        writeEffect.ShouldBe(AgentActionEffect.Write);

        var conflict = new SufiAiMcpToolAttribute("kb.conflict", "Conflict")
        {
            ReadOnly = true,
            Effect = AgentActionEffect.Write
        };
        conflict.TryGetEffect(out _, out var conflictRefusal).ShouldBeFalse();
        conflictRefusal.ShouldNotBeNull();
    }

    [Fact]
    public async Task Null_chat_audio_and_image_services_fail_closed()
    {
        var chat = new NullSufiAIChatService();
        (await chat.IsAvailableAsync()).ShouldBeFalse();
        var chatError = await Should.ThrowAsync<BusinessException>(() =>
            chat.CompleteAsync(new SufiAIChatRequest()));
        chatError.Code.ShouldBe(SufiAIErrorCodes.ProviderNotAvailable);

        var audio = new NullSufiAIAudioService();
        (await audio.IsAvailableAsync()).ShouldBeFalse();
        var audioError = await Should.ThrowAsync<BusinessException>(() =>
            audio.TranscribeAsync(new SufiAITranscriptionRequest()));
        audioError.Code.ShouldBe(SufiAIErrorCodes.ProviderNotAvailable);

        var image = new NullSufiAIImageService();
        (await image.IsAvailableAsync("default")).ShouldBeFalse();
        var imageError = await Should.ThrowAsync<BusinessException>(() =>
            image.GenerateAsync(new SufiAIImageGenerationRequest()));
        imageError.Code.ShouldBe(SufiAIErrorCodes.ProviderNotAvailable);
    }

    [Fact]
    public async Task Null_rag_search_is_empty_and_index_fails_closed()
    {
        var rag = new NullSufiAIRagService();
        (await rag.IsAvailableAsync()).ShouldBeFalse();
        (await rag.SearchAsync(new SufiAIRagSearchRequest())).Chunks.ShouldBeEmpty();
        (await rag.CountAsync(new SufiAIRagCountRequest())).ShouldBe(0);

        var indexError = await Should.ThrowAsync<BusinessException>(() =>
            rag.IndexAsync(new SufiAIRagIndexRequest()));
        indexError.Code.ShouldBe(SufiAIErrorCodes.ProviderNotAvailable);
    }

    [Fact]
    public void System_one_thresholds_require_noul_or_choice_confidence()
    {
        SystemOneDecisionResult.IsClearYes(new SystemOneAnswer { Type = "noul", Noul = 0.9 }).ShouldBeTrue();
        SystemOneDecisionResult.IsClearNo(new SystemOneAnswer { Type = "noul", Noul = 0.1 }).ShouldBeTrue();
        SystemOneDecisionResult.IsClearYes(new SystemOneAnswer { Type = "noul", Noul = 0.89 }).ShouldBeFalse();
        SystemOneDecisionResult.IsClearChoice(new SystemOneAnswer
        {
            Type = "choice",
            Choice = "yes",
            Confidence = 0.95
        }).ShouldBeTrue();
        SystemOneDecisionResult.IsClearChoice(new SystemOneAnswer
        {
            Type = "choice",
            Choice = "yes",
            Confidence = 0.5
        }).ShouldBeFalse();
    }

    [Fact]
    public void Thin_module_depends_only_on_abstractions()
    {
        typeof(SufiAIModule)
            .GetCustomAttributes(typeof(Volo.Abp.Modularity.DependsOnAttribute), inherit: false)
            .Cast<Volo.Abp.Modularity.DependsOnAttribute>()
            .SelectMany(attribute => attribute.DependedTypes)
            .ShouldBe(new[] { typeof(SufiAIAbstractionsModule) });
    }
}
