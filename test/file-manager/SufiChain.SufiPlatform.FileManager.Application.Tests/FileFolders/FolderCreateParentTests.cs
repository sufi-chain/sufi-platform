using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.FileManager.AccessControl;
using SufiChain.SufiPlatform.FileManager.Caching;
using SufiChain.SufiPlatform.FileManager.FileFolders;
using SufiChain.SufiPlatform.FileManager.FileItems;
using SufiChain.SufiPlatform.FileManager.FileStructures;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using Volo.Abp.ObjectMapping;
using Xunit;

namespace SufiChain.SufiPlatform.FileManager.Application.Tests.FileFolders;

/// <summary>FM-14. A missing parent is a business error. A root create still works.</summary>
public class FolderCreateParentTests
{
    [Fact]
    public async Task CreateFolder_ParentNotFound_ThrowsParentFolderNotFound()
    {
        var folders = Repository();
        folders.FindAsync(Arg.Any<Guid>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns((FileFolder?)null);
        var service = Service(folders, tenantId: null);

        var error = await Should.ThrowAsync<BusinessException>(() => service.CreateAsync(new CreateFolderInput
        {
            Name = "qa-fm14-public",
            ParentId = Guid.Parse("18633d91-51d3-91df-fac1-3a252bd89604")
        }));

        error.Code.ShouldBe(FileManagerErrorCodes.ParentFolderNotFound);
    }

    [Fact]
    public async Task CreateFolder_Root_AsHost_Succeeds()
    {
        var folders = Repository();
        folders.PathExistsAsync(Arg.Any<string>(), Arg.Any<Guid?>(), Arg.Any<CancellationToken>())
            .Returns(false);
        folders.InsertAsync(Arg.Any<FileFolder>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(call => call.Arg<FileFolder>());
        var service = Service(folders, tenantId: null);

        var created = await service.CreateAsync(new CreateFolderInput { Name = "qa-fm14-public" });

        created.Path.ShouldBe("/qa-fm14-public");
        created.ParentId.ShouldBeNull();
    }

    [Fact]
    public async Task CreateFolder_ExistingPath_ThrowsFolderAlreadyExists()
    {
        var folders = Repository();
        folders.PathExistsAsync("/qa-fm14-public", null, Arg.Any<CancellationToken>()).Returns(true);
        var service = Service(folders, tenantId: null);

        var error = await Should.ThrowAsync<BusinessException>(() => service.CreateAsync(new CreateFolderInput
        {
            Name = "qa-fm14-public"
        }));

        error.Code.ShouldBe(FileManagerErrorCodes.FolderNameAlreadyExists);
    }

    private static IFileFolderRepository Repository() => Substitute.For<IFileFolderRepository>();

    private static FolderAppService Service(IFileFolderRepository folders, Guid? tenantId)
    {
        var tenant = Substitute.For<ICurrentTenant>();
        tenant.Id.Returns(tenantId);
        var mapper = Substitute.For<IObjectMapper>();
        mapper.Map<FileFolder, FileFolderDto>(Arg.Any<FileFolder>()).Returns(call =>
        {
            var folder = call.Arg<FileFolder>();
            return new FileFolderDto { Id = folder.Id, Name = folder.Name, Path = folder.Path, ParentId = folder.ParentId };
        });
        var services = new ServiceCollection();
        services.AddSingleton<IGuidGenerator>(SimpleGuidGenerator.Instance);
        services.AddSingleton(tenant);
        services.AddSingleton(mapper);
        var cleanup = Substitute.For<StructureRootFolderCleanup>(
            folders,
            Substitute.For<IFileItemRepository>(),
            Substitute.For<IFileStructureRepository>());
        return new FolderAppService(
            folders,
            Substitute.For<IFileItemRepository>(),
            new FolderAccessResolver(folders),
            Substitute.For<IUserFolderAccessContextProvider>(),
            cleanup,
            Substitute.For<IFolderGrantPrincipalStore>(),
            Substitute.For<Volo.Abp.Authorization.Permissions.IPermissionChecker>(),
            Substitute.For<IStructureCache>())
        {
            LazyServiceProvider = new AbpLazyServiceProvider(services.BuildServiceProvider())
        };
    }
}
