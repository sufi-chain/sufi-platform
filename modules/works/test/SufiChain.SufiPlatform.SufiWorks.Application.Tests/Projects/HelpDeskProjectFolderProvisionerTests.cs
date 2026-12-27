using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.FileManager;
using SufiChain.SufiPlatform.SufiWorks.Projects;
using Xunit;

namespace SufiChain.SufiPlatform.SufiWorks;

public class HelpDeskProjectFolderProvisionerTests
{
    [Fact]
    public async Task EnsureAsync_CreatesTicketAndArticleFolders()
    {
        var files = Substitute.For<IFileStorageTrustedService>();
        files.EnsureFolderAsync(Arg.Any<FileFolderEnsureRequest>())
            .Returns(new FileFolderReferenceDto());
        var provisioner = new HelpDeskProjectFolderProvisioner(files);

        await provisioner.EnsureAsync("crm");

        await files.Received(1).EnsureFolderAsync(Arg.Is<FileFolderEnsureRequest>(request =>
            request.StructureKey == HelpDeskConsts.TicketAttachmentStructureKey
            && request.Path == "/HelpDeskTicketAttachments/Projects/CRM"
            && request.Name == "CRM"));
        await files.Received(1).EnsureFolderAsync(Arg.Is<FileFolderEnsureRequest>(request =>
            request.StructureKey == HelpDeskConsts.AttachmentStructureKey
            && request.Path == "/HelpDeskAttachments/Projects/CRM"
            && request.Name == "CRM"));
    }

    [Fact]
    public void TicketFolder_WithoutKey_StaysOnTheSharedPath()
    {
        HelpDeskConsts.TicketFolderForProject(null).ShouldBe(HelpDeskConsts.TicketAttachmentFolderPath);
        HelpDeskConsts.ArticleFolderForProject(" ").ShouldBe(HelpDeskConsts.ArticleAttachmentFolderPath);
    }
}
