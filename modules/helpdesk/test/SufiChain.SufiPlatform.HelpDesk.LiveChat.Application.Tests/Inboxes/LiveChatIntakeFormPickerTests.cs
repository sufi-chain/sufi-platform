using SufiChain.SufiPlatform.HelpDesk.LiveChat.Inboxes;
using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.LiveChat.Inboxes;

public class LiveChatIntakeFormPickerTests
{
    [Fact]
    public void InboxEditor_IntakeForm_IsPickerOfPublishedTenantDefinitions()
    {
        var razor = ReadEditor();
        razor.ShouldContain("SbSimpleSelect");
        razor.ShouldNotContain("SbTextField @bind-Value=\"IntakeFormIdText\"");
        ReadEditorCode().ShouldContain("GetPublishedIntakeFormsAsync");
        var service = ReadService();
        service.ShouldContain("GetPublishedListAsync");
        service.ShouldContain("FormPublishState.Published");
    }

    [Fact]
    public void InboxEditor_IntakeForm_ShowsTitle()
    {
        ReadEditor().ShouldContain("form.Title");
        ReadService().ShouldContain("form.DisplayName");
    }

    [Fact]
    public void InboxEditor_IntakeForm_Save_RejectsUnknownOrUnpublishedId()
    {
        var published = new HashSet<Guid> { Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa") };
        LiveChatIntakeFormPicker.IsAllowed(Guid.NewGuid(), current: null, published).ShouldBeFalse();
        LiveChatIntakeFormPicker.IsAllowed(published.First(), current: null, published).ShouldBeTrue();
    }

    [Fact]
    public void InboxEditor_IntakeForm_Empty_StillAllowed()
    {
        LiveChatIntakeFormPicker.IsAllowed(null, Guid.NewGuid(), new HashSet<Guid>()).ShouldBeTrue();
    }

    [Fact]
    public void InboxEditor_IntakeForm_KeepsExistingGuidWhenMissingFromList()
    {
        var current = Guid.NewGuid();
        LiveChatIntakeFormPicker.IsAllowed(current, current, new HashSet<Guid>()).ShouldBeTrue();
        ReadEditorCode().ShouldContain("LiveChat:IntakeFormMissing");
    }

    private static string ReadEditorCode() => File.ReadAllText(Path.Combine(
        FindModuleRoot(),
        "src/SufiChain.SufiPlatform.HelpDesk.LiveChat.Blazor/Pages/Admin/LiveChatInboxEditorPage.razor.cs"));

    private static string ReadEditor() => File.ReadAllText(Path.Combine(
        FindModuleRoot(),
        "src/SufiChain.SufiPlatform.HelpDesk.LiveChat.Blazor/Pages/Admin/LiveChatInboxEditorPage.razor"));

    private static string ReadService() => File.ReadAllText(Path.Combine(
        FindModuleRoot(),
        "src/SufiChain.SufiPlatform.HelpDesk.LiveChat.Application/Inboxes/LiveChatInboxAppService.cs"));

    private static string FindModuleRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            if (Directory.Exists(Path.Combine(dir.FullName, "src/SufiChain.SufiPlatform.HelpDesk.LiveChat.Application")))
            {
                return dir.FullName;
            }

            dir = dir.Parent;
        }

        throw new InvalidOperationException("LiveChat module root was not found.");
    }
}
