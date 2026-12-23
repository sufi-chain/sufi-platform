using Volo.Abp.BackgroundJobs;

namespace SufiChain.SufiPlatform.BackgroundJobs;

/// <summary>
/// Persistent store used by ABP's default background job manager.
/// </summary>
public interface IBackgroundJobStore : Volo.Abp.BackgroundJobs.IBackgroundJobStore
{
}
