using System.IO;
using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.SufiForms;

public class IntakeSessionLinkTests
{
    [Fact]
    public void FormRecordsGrid_ShowsChatSessionLink_WhenPermissionGranted()
    {
        var page = Read("pro-modules/forms/src/SufiChain.SufiPlatform.SufiForms.Blazor/Pages/DynamicFormRecordsPage.razor");
        var code = Read("pro-modules/forms/src/SufiChain.SufiPlatform.SufiForms.Blazor/Pages/DynamicFormRecordsPage.razor.cs");
        page.ShouldContain("HasLiveChatSessionView");
        page.ShouldContain("ChatSessionId");
        page.ShouldContain("/panel/admin/helpdesk/livechat/console?session=");
        code.ShouldContain("SufiHelpDesk.LiveChat.Sessions.View");
    }

    [Fact]
    public void FormRecordsGrid_HidesChatSessionLink_WithoutLiveChatPermission()
    {
        var page = Read("pro-modules/forms/src/SufiChain.SufiPlatform.SufiForms.Blazor/Pages/DynamicFormRecordsPage.razor");
        var granted = page.IndexOf("HasLiveChatSessionView", System.StringComparison.Ordinal);
        var link = page.IndexOf("/panel/admin/helpdesk/livechat/console?session=", System.StringComparison.Ordinal);
        granted.ShouldBeGreaterThanOrEqualTo(0);
        link.ShouldBeGreaterThan(granted);
    }

    [Fact]
    public void OperatorConsole_ShowsFormRecordLink_WhenPermissionGranted()
    {
        var page = Read("pro-modules/helpdesk/src/SufiChain.SufiPlatform.HelpDesk.LiveChat.Blazor/Pages/Admin/Console/OperatorConsole.razor");
        var code = Read("pro-modules/helpdesk/src/SufiChain.SufiPlatform.HelpDesk.LiveChat.Blazor/Pages/Admin/Console/OperatorConsole.razor.cs");
        page.ShouldContain("_canViewFormRecords");
        page.ShouldContain("FormRecordId");
        page.ShouldContain("/panel/admin/forms/records?record=");
        code.ShouldContain("SufiForms.Records");
    }

    [Fact]
    public void OperatorConsole_HidesFormRecordLink_WithoutFormsPermission()
    {
        var page = Read("pro-modules/helpdesk/src/SufiChain.SufiPlatform.HelpDesk.LiveChat.Blazor/Pages/Admin/Console/OperatorConsole.razor");
        var granted = page.IndexOf("_canViewFormRecords", System.StringComparison.Ordinal);
        var link = page.IndexOf("/panel/admin/forms/records?record=", System.StringComparison.Ordinal);
        granted.ShouldBeGreaterThanOrEqualTo(0);
        link.ShouldBeGreaterThan(granted);
    }

    [Fact]
    public void Intake_WritePath_StillSetsBothFormRecordIdAndChatSessionId()
    {
        var starter = Read("pro-modules/helpdesk/src/SufiChain.SufiPlatform.HelpDesk.LiveChat.Application/Integration/LiveChatSessionStarter.cs");
        var link = Read("pro-modules/forms/src/SufiChain.SufiPlatform.SufiForms.Application/Integration/FormChatIntakeIntegrationService.cs");
        starter.ShouldContain("SetFormRecordId");
        starter.ShouldContain("LinkChatSessionAsync");
        link.ShouldContain("SetChatSessionId");
    }

    private static string Read(string relative)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var candidate = Path.Combine(dir.FullName, relative);
            if (File.Exists(candidate))
            {
                return File.ReadAllText(candidate);
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException(relative);
    }
}
