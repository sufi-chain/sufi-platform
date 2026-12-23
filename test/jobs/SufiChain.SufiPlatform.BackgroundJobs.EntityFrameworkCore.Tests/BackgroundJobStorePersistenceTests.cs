using Shouldly;
using Volo.Abp;
using Volo.Abp.BackgroundJobs;
using Volo.Abp.Modularity;
using Volo.Abp.Testing;
using Volo.Abp.Uow;
using Xunit;

namespace SufiChain.SufiPlatform.BackgroundJobs;

public class BackgroundJobStorePersistenceTests : AbpIntegratedTest<BackgroundJobsSqliteTestModule>
{
    protected override void SetAbpApplicationCreationOptions(AbpApplicationCreationOptions options) =>
        options.UseAutofac();

    [Fact]
    public void Abp_job_store_resolves_to_the_persistent_store()
    {
        GetRequiredService<Volo.Abp.BackgroundJobs.IBackgroundJobStore>()
            .ShouldBeOfType<BackgroundJobStore>();
    }

    [Fact]
    public async Task Inserted_jobs_are_persisted_and_returned_as_waiting()
    {
        var jobId = Guid.NewGuid();
        var store = GetRequiredService<Volo.Abp.BackgroundJobs.IBackgroundJobStore>();

        using (var uow = GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true, isTransactional: false))
        {
            await store.InsertAsync(new BackgroundJobInfo
            {
                Id = jobId,
                ApplicationName = "Sufi",
                JobName = "Index",
                JobArgs = "{\"Token\":\"secret\"}",
                NextTryTime = DateTime.UtcNow.AddMinutes(-1),
                CreationTime = DateTime.UtcNow,
                Priority = Volo.Abp.BackgroundJobs.BackgroundJobPriority.High
            });
            await uow.CompleteAsync();
        }

        using var read = GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true, isTransactional: false);
        var found = await store.FindAsync(jobId);
        var waiting = await store.GetWaitingJobsAsync("Sufi", 10);
        await read.CompleteAsync();

        found.ShouldNotBeNull();
        found.Id.ShouldBe(jobId);
        found.JobArgs.ShouldBe("{\"Token\":\"secret\"}");
        waiting.Select(job => job.Id).ShouldContain(jobId);
    }
}
