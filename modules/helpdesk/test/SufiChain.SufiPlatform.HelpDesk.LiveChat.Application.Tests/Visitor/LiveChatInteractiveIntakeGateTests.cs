using Shouldly;
using SufiChain.SufiPlatform.HelpDesk.LiveChat.Inboxes;
using SufiChain.SufiPlatform.HelpDesk.LiveChat.Integration;
using SufiChain.SufiPlatform.HelpDesk.LiveChat.Visitor;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.LiveChat.Visitor;

public class LiveChatInteractiveIntakeGateTests
{
    [Fact]
    public void An_inbox_with_no_settings_is_not_an_intake_and_an_empty_language_list_is_not_a_step()
    {
        var plain = Policy();
        LiveChatInteractiveIntakeGate.HasConfiguration(plain).ShouldBeFalse();
        LiveChatInteractiveIntakeGate.LanguageStepActive(true, plain).ShouldBeFalse();
        LiveChatInteractiveIntakeGate.IntakeActive(true, plain).ShouldBeFalse();

        var emptyLanguages = Policy() with { LanguageStepEnabled = true, OfferedLanguages = Array.Empty<string>() };
        LiveChatInteractiveIntakeGate.HasConfiguration(emptyLanguages).ShouldBeTrue();
        LiveChatInteractiveIntakeGate.LanguageStepActive(true, emptyLanguages).ShouldBeFalse();
        LiveChatInteractiveIntakeGate.LanguageStepActive(false, emptyLanguages with
        {
            OfferedLanguages = new[] { "fa" }
        }).ShouldBeFalse();
    }

    [Fact]
    public void Offered_languages_are_persian_then_english_then_arabic_and_must_match()
    {
        var ordered = LiveChatInteractiveIntakeGate.OrderLanguages(new[] { "es", "EN-us", "ar", "fa-IR" });
        ordered.ShouldBe(new[] { "fa", "en", "ar", "es" });

        var inbox = Policy() with
        {
            LanguageStepEnabled = true,
            OfferedLanguages = ordered,
            IntakeFormDefinitionId = Guid.Parse("11111111-1111-1111-1111-111111111111")
        };

        LiveChatInteractiveIntakeGate.LanguageStepActive(true, inbox).ShouldBeTrue();
        LiveChatInteractiveIntakeGate.IntakeActive(true, inbox).ShouldBeTrue();
        LiveChatInteractiveIntakeGate.IntakeActive(true, inbox with { IntakeFormDefinitionId = Guid.Empty }).ShouldBeFalse();
        LiveChatInteractiveIntakeGate.MatchOfferedLanguage(ordered, "fa-IR").ShouldBe("fa");
        LiveChatInteractiveIntakeGate.MatchOfferedLanguage(ordered, "de").ShouldBeNull();
        LiveChatInteractiveIntakeGate.MatchOfferedLanguage(ordered, "  ").ShouldBeNull();
        LiveChatInteractiveIntakeGate.VisitorPickerLanguages.ShouldBe(new[] { "fa", "en", "ar", "es" });
    }

    [Fact]
    public void Hooshvare_context_includes_the_visitor_language_and_the_intake_answers()
    {
        LiveChatHooshvareInvitationContextHelper.ContextKeys.ShouldContain(
            LiveChatHooshvareInvitationContextHelper.VisitorLanguageKey);
        LiveChatHooshvareInvitationContextHelper.ContextKeys.ShouldContain(
            LiveChatHooshvareInvitationContextHelper.IntakeFormRecordIdKey);
        LiveChatHooshvareInvitationContextHelper.ContextKeys.ShouldContain(
            LiveChatHooshvareInvitationContextHelper.IntakeAnswersKey);
    }

    private static LiveChatInboxPolicy Policy() => new()
    {
        InboxId = Guid.NewGuid(),
        ProjectId = Guid.NewGuid(),
        AllowAnonymous = true,
        RequireContactBeforeChat = false,
        AiEnabled = false,
        InitialHandoffMode = LiveChatInitialHandoffMode.StartWithQueue,
        AllowOperatorToAiHandoff = false,
        AllowAiToOperatorHandoff = false,
        AllowCreateTicket = false,
        AutoCreateTicketOnClose = false
    };
}
