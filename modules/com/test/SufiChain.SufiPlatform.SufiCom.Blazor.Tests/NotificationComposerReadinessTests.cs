using SufiChain.SufiPlatform.SufiCom.Blazor.Pages.Admin;
using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCom.Blazor.Tests;

public class NotificationComposerReadinessTests
{
    [Fact]
    public void Composer_TemplateOn_NoTemplate_ShowsSelectTemplateHint()
    {
        var state = Ready() with { UseTemplate = true, HasTemplate = false };
        NotificationComposerReadiness.CanSend(state).ShouldBeFalse();
        NotificationComposerReadiness.MissingRequirements(state)
            .ShouldContain(NotificationComposerReadiness.NeedTemplate);
    }

    [Fact]
    public void Composer_LiteralMode_TitleBodyRecipient_EnablesSend()
    {
        var state = Ready() with { UseTemplate = false, HasTemplate = false, HasTitle = true, HasBody = true };
        NotificationComposerReadiness.CanSend(state).ShouldBeTrue();
        NotificationComposerReadiness.MissingRequirements(state)
            .ShouldContain(NotificationComposerReadiness.PreviewIsTemplateOnly);
    }

    [Fact]
    public void Composer_AllFilled_NoHint()
    {
        var state = Ready();
        NotificationComposerReadiness.CanSend(state).ShouldBeTrue();
        NotificationComposerReadiness.MissingRequirements(state).ShouldBeEmpty();
    }

    private static NotificationComposerState Ready() => new(
        UseTemplate: true,
        HasTemplate: true,
        HasTitle: true,
        HasBody: true,
        HasChannel: true,
        ToAllUsers: false,
        UseInApp: true,
        HasRecipient: true,
        HasEmailError: false);
}
