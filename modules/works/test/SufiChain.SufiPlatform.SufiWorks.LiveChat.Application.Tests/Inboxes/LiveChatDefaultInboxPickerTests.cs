using SufiChain.SufiPlatform.SufiWorks.LiveChat.Inboxes;
using Xunit;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Inboxes;

public class LiveChatDefaultInboxPickerTests
{
    [Fact]
    public void DefaultInbox_Picker_ListsOnlyActiveAnonymousInboxes()
    {
        var active = Sample(isActive: true, allowAnonymous: true, hasToken: true);
        var inactive = Sample(isActive: false, allowAnonymous: true, hasToken: true);
        var signedIn = Sample(isActive: true, allowAnonymous: false, hasToken: true);
        var noToken = Sample(isActive: true, allowAnonymous: true, hasToken: false);

        var listed = LiveChatDefaultInboxRules.ForPicker(new[] { active, inactive, signedIn, noToken });

        Assert.Equal(new[] { active.Id }, listed.Select(item => item.Id).ToArray());
    }

    [Fact]
    public void DefaultInbox_Save_RejectsInactiveOrNonAnonymous()
    {
        Assert.Equal(LiveChatErrorCodes.DefaultInboxNotSelectable, LiveChatDefaultInboxRules.Reject(found: false, isActive: true, allowAnonymous: true, hasEmbedToken: true));
        Assert.Equal(LiveChatErrorCodes.DefaultInboxNotSelectable, LiveChatDefaultInboxRules.Reject(found: true, isActive: false, allowAnonymous: true, hasEmbedToken: true));
        Assert.Equal(LiveChatErrorCodes.DefaultInboxNotSelectable, LiveChatDefaultInboxRules.Reject(found: true, isActive: true, allowAnonymous: false, hasEmbedToken: true));
        Assert.Equal(LiveChatErrorCodes.DefaultInboxNotSelectable, LiveChatDefaultInboxRules.Reject(found: true, isActive: true, allowAnonymous: true, hasEmbedToken: false));
        Assert.Null(LiveChatDefaultInboxRules.Reject(found: true, isActive: true, allowAnonymous: true, hasEmbedToken: true));
    }

    [Fact]
    public void InboxList_IsDefaultForPublicPage_MatchesTheSettingOnly()
    {
        var picked = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        var other = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
        Assert.True(LiveChatDefaultInboxRules.IsDefault(picked, picked));
        Assert.False(LiveChatDefaultInboxRules.IsDefault(other, picked));
        Assert.False(LiveChatDefaultInboxRules.IsDefault(picked, null));

        var tab = Read("src/SufiChain.SufiPlatform.SufiWorks.LiveChat.Blazor/Components/LiveChatInboxesTab.razor");
        Assert.Contains("IsDefaultForPublicPage", tab, StringComparison.Ordinal);
        Assert.Contains("LiveChat:DefaultForPublicPage", tab, StringComparison.Ordinal);
        Assert.Contains("LiveChat:TokenlessPublicUrl", tab, StringComparison.Ordinal);

        var settings = Read("src/SufiChain.SufiPlatform.SufiWorks.Blazor/Settings/HelpDeskSettingsGroup.razor");
        Assert.Contains("SbSimpleSelect", settings, StringComparison.Ordinal);
        Assert.Contains("Settings:HelpDesk:LiveChatInbox:AnonymousHint", settings, StringComparison.Ordinal);
        Assert.DoesNotContain("SbTextField @bind-Value=\"_settings.LiveChatDefaultInboxId\"", settings, StringComparison.Ordinal);
    }

    private static LiveChatDefaultInboxCandidate Sample(bool isActive, bool allowAnonymous, bool hasToken) =>
        new(Guid.NewGuid(), "Inbox", Guid.NewGuid(), "Project", isActive, allowAnonymous, hasToken, false, LiveChatInitialHandoffMode.StartWithQueue);

    private static string Read(string relative)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null &&
               !(Directory.Exists(Path.Combine(dir.FullName, "modules")) &&
                 File.Exists(Path.Combine(dir.FullName, "SufiChain.SufiPlatform.slnx"))))
        {
            dir = dir.Parent;
        }

        Assert.NotNull(dir);
        return File.ReadAllText(Path.Combine(dir!.FullName, "modules", "works", relative.Replace('/', Path.DirectorySeparatorChar)));
    }
}
