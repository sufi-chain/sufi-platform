using NSubstitute;
using SufiChain.SufiPlatform.SufiCom;
using SufiChain.SufiPlatform.FileManager.FileItems;
using SufiChain.SufiPlatform.FileManager.FileTypes;
using SufiChain.SufiPlatform.SufiCom.Chat.Attachments;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;
using SufiChain.SufiPlatform.SufiCom.Chat.Participants;
using SufiChain.SufiPlatform.SufiCom.Chat.Realtime;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Users;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Application.Tests.Attachments;

public class ChatAttachmentReadTests
{
    private readonly Guid _sessionId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private readonly Guid _fileId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private readonly Guid _userId = Guid.Parse("33333333-3333-3333-3333-333333333333");
    private readonly Guid _tenantId = Guid.Parse("44444444-4444-4444-4444-444444444444");
    private IChatMessageRepository _messages = Substitute.For<IChatMessageRepository>();

    [Fact]
    public async Task Participant_Can_Resolve_Chat_Attachment()
    {
        var content = Substitute.For<IChatAttachmentContentReader>();
        content.ReadAsync(_fileId).Returns(new FileContentResultDto
        {
            Content = new FileContentDto
            {
                Content = [1, 2, 3],
                MimeType = "image/jpeg",
                FileName = "photo.jpg"
            }
        });
        var service = CreateService(userId: _userId, canJoinSession: true, isParticipant: true, linked: true, chatStructure: true, content);

        var link = await service.FindLinkAsync(_sessionId, _fileId);
        var bytes = await service.ReadAsync(_sessionId, _fileId);

        Assert.NotNull(link);
        Assert.StartsWith($"/api/chat/sessions/{_sessionId:D}/attachments/{_fileId:D}", link!.Url);
        Assert.Contains($"__tenant={_tenantId:N}", link.Url);
        Assert.DoesNotContain("://", link.Url);
        Assert.Equal("image/jpeg", link.MimeType);
        Assert.Equal("photo.jpg", link.FileName);
        Assert.Equal(3, link.Size);
        Assert.True(bytes.IsAllowed);
        Assert.Equal(new byte[] { 1, 2, 3 }, bytes.Content);
        await content.Received(1).ReadAsync(_fileId);
    }

    [Fact]
    public async Task SignedIn_NonParticipant_Cannot_Resolve_Chat_Attachment()
    {
        var content = Substitute.For<IChatAttachmentContentReader>();
        var service = CreateService(userId: _userId, canJoinSession: false, isParticipant: false, linked: true, chatStructure: true, content);

        Assert.Null(await service.FindLinkAsync(_sessionId, _fileId));
        var bytes = await service.ReadAsync(_sessionId, _fileId);
        Assert.False(bytes.IsAllowed);
        await content.DidNotReceive().ReadAsync(Arg.Any<Guid>());
    }

    [Fact]
    public async Task Anonymous_Visitor_Token_Can_Read_Own_Session_Attachment()
    {
        var content = Substitute.For<IChatAttachmentContentReader>();
        content.ReadAsync(_fileId).Returns(new FileContentResultDto
        {
            Content = new FileContentDto
            {
                Content = [9],
                MimeType = "image/png",
                FileName = "shot.png"
            }
        });
        var service = CreateService(userId: null, canJoinSession: false, isParticipant: true, linked: true, chatStructure: true, content);

        var link = await service.FindLinkAsync(_sessionId, _fileId, "visitor-token");
        var bytes = await service.ReadAsync(_sessionId, _fileId, "visitor-token");

        Assert.NotNull(link);
        Assert.Contains("visitorToken=visitor-token", link!.Url, StringComparison.Ordinal);
        Assert.DoesNotContain("://", link.Url);
        Assert.True(bytes.IsAllowed);
        Assert.Equal(new byte[] { 9 }, bytes.Content);
    }

    [Fact]
    public async Task Read_Checks_File_Membership_Without_Loading_The_Session()
    {
        var content = Substitute.For<IChatAttachmentContentReader>();
        var service = CreateService(userId: _userId, canJoinSession: true, isParticipant: true, linked: true, chatStructure: true, content);

        await service.FindLinkAsync(_sessionId, _fileId);

        await _messages.Received(1).SessionReferencesFileAsync(_sessionId, _fileId, Arg.Any<CancellationToken>());
        await _messages.DidNotReceive().GetListBySessionAsync(
            Arg.Any<Guid>(),
            Arg.Any<bool>(),
            Arg.Any<int>(),
            Arg.Any<int>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Anonymous_Cannot_Resolve_Chat_Attachment()
    {
        var content = Substitute.For<IChatAttachmentContentReader>();
        var service = CreateService(userId: null, canJoinSession: false, isParticipant: true, linked: true, chatStructure: true, content);

        Assert.Null(await service.FindLinkAsync(_sessionId, _fileId));
        Assert.False((await service.ReadAsync(_sessionId, _fileId)).IsAllowed);
        await content.DidNotReceive().ReadAsync(Arg.Any<Guid>());
    }

    [Fact]
    public async Task Operator_Who_Can_Join_The_Session_Can_Read_Attachments()
    {
        var content = Substitute.For<IChatAttachmentContentReader>();
        content.ReadAsync(_fileId).Returns(new FileContentResultDto
        {
            Content = new FileContentDto
            {
                Content = [4, 5],
                MimeType = "image/jpeg",
                FileName = "inbox.jpg"
            }
        });
        var service = CreateService(userId: _userId, canJoinSession: true, isParticipant: false, linked: true, chatStructure: true, content);

        var bytes = await service.ReadAsync(_sessionId, _fileId);
        Assert.True(bytes.IsAllowed);
        Assert.Equal(new byte[] { 4, 5 }, bytes.Content);
    }

    [Fact]
    public void ChatAttachments_Remains_Private()
    {
        var options = ReadRepoFile("modules/com/chat/src/SufiChain.SufiPlatform.SufiCom.Chat.Application.Contracts/Configuration/ChatOptions.cs");
        Assert.Contains(".IsPublic(false)", options, StringComparison.Ordinal);

        var service = ReadRepoFile("modules/com/chat/src/SufiChain.SufiPlatform.SufiCom.Chat.Application/Attachments/ChatAttachmentReadService.cs");
        var controller = ReadRepoFile("modules/com/chat/src/SufiChain.SufiPlatform.SufiCom.Chat.HttpApi/Controllers/ChatAttachmentController.cs");
        var bubble = ReadRepoFile("modules/com/chat/src/SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public/Components/ChatMessageAttachment.razor");
        Assert.DoesNotContain("IsPublic", service, StringComparison.Ordinal);
        Assert.DoesNotContain("FileItems.Default", service, StringComparison.Ordinal);
        Assert.DoesNotContain("FileItems.Default", controller, StringComparison.Ordinal);
        Assert.Contains("return Forbid();", controller, StringComparison.Ordinal);
        Assert.Contains("DirectUrl=\"@_contentUrl\"", bubble, StringComparison.Ordinal);
        Assert.Contains("SessionId=\"@message.SessionId\"", ReadRepoFile(
            "modules/com/chat/src/SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public/Components/ChatMessageTimeline.razor"), StringComparison.Ordinal);
    }

    private ChatAttachmentReadService CreateService(
        Guid? userId,
        bool canJoinSession,
        bool isParticipant,
        bool linked,
        bool chatStructure,
        IChatAttachmentContentReader content)
    {
        var currentUser = Substitute.For<ICurrentUser>();
        currentUser.Id.Returns(userId);
        var tenant = Substitute.For<ICurrentTenant>();
        tenant.IsAvailable.Returns(true);
        tenant.Id.Returns(_tenantId);

        var participants = Substitute.For<IChatParticipantRepository>();
        participants
            .IsParticipantAsync(Arg.Any<Guid>(), Arg.Any<Guid?>(), Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Returns(isParticipant);

        _messages = Substitute.For<IChatMessageRepository>();
        _messages.SessionReferencesFileAsync(Arg.Any<Guid>(), Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns(linked);

        var file = new FileItem(
            _fileId,
            _tenantId,
            "photo.jpg",
            "photo.jpg",
            "blob",
            "image/jpeg",
            3,
            FileType.Image,
            chatStructure ? ChatFileStructureKeys.Attachments : "Other");
        var fileItems = Substitute.For<IFileItemRepository>();
        fileItems.FindAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(file);
        fileItems.FindAsync(Arg.Any<Guid>(), Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns(file);

        var accessChecker = Substitute.For<IChatRealtimeAccessChecker>();
        accessChecker.CanJoinSessionAsync(Arg.Any<Guid>(), Arg.Any<string?>()).Returns(canJoinSession);

        return new ChatAttachmentReadService(currentUser, tenant, participants, _messages, fileItems, content, accessChecker);
    }

    private static string ReadRepoFile(string relative)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null &&
               !(Directory.Exists(Path.Combine(dir.FullName, "modules")) &&
                 File.Exists(Path.Combine(dir.FullName, "SufiChain.SufiPlatform.slnx"))))
        {
            dir = dir.Parent;
        }

        Assert.NotNull(dir);
        var path = Path.Combine(dir!.FullName, relative.Replace('/', Path.DirectorySeparatorChar));
        Assert.True(File.Exists(path), path);
        return File.ReadAllText(path);
    }
}
