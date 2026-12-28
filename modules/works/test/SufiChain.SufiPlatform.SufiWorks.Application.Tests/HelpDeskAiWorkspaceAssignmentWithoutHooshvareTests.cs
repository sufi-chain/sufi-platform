using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.SufiWorks.Projects;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Xunit;

namespace SufiChain.SufiPlatform.SufiWorks;

public class HelpDeskAiWorkspaceAssignmentWithoutHooshvareTests
{
    [Fact]
    public async Task Assignments_can_be_listed_and_setting_one_reports_ai_unavailable()
    {
        var projectId = Guid.NewGuid();
        var repository = Substitute.For<IProjectAiWorkspaceAssignmentRepository>();
        repository.GetListByProjectAsync(projectId).Returns(new List<ProjectAiWorkspaceAssignment>());
        var services = new ServiceCollection();
        services.AddSingleton(repository);
        services.AddSingleton(Substitute.For<IProjectAiWorkspaceAssignmentCacheInvalidator>());
        services.AddTransient<HelpDeskProjectAiWorkspaceAssignmentDtoMapper>();
        services.AddTransient<HelpDeskProjectAiWorkspaceAssignmentAppService>();
        await using var provider = services.BuildServiceProvider();

        var service = provider.GetRequiredService<HelpDeskProjectAiWorkspaceAssignmentAppService>();
        service.LazyServiceProvider = new AbpLazyServiceProvider(provider);

        (await service.GetListAsync(projectId)).ShouldBeEmpty();
        var error = await Should.ThrowAsync<BusinessException>(() =>
            service.SetAsync(projectId, new SetHelpDeskProjectAiWorkspaceAssignmentDto { HooshvareId = Guid.NewGuid() }));
        error.Code.ShouldBe(HelpDeskErrorCodes.AiUnavailable);
    }
}
