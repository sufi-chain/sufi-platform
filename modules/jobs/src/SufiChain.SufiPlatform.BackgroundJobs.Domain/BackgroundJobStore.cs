using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.BackgroundJobs;
using Volo.Abp.DependencyInjection;
using BackgroundJobNameFilter = Volo.Abp.BackgroundJobs.BackgroundJobNameFilter;

namespace SufiChain.SufiPlatform.BackgroundJobs;

[Dependency(ReplaceServices = true)]
[ExposeServices(typeof(IBackgroundJobStore), typeof(Volo.Abp.BackgroundJobs.IBackgroundJobStore))]
public class BackgroundJobStore : IBackgroundJobStore, ITransientDependency
{
    protected IBackgroundJobRepository BackgroundJobRepository { get; }

    public BackgroundJobStore(IBackgroundJobRepository backgroundJobRepository)
    {
        BackgroundJobRepository = backgroundJobRepository;
    }

    public virtual async Task<BackgroundJobInfo> FindAsync(Guid jobId)
    {
        var record = await BackgroundJobRepository.FindAsync(jobId);
        return record == null ? null! : MapToInfo(record);
    }

    public virtual async Task InsertAsync(BackgroundJobInfo jobInfo)
    {
        await BackgroundJobRepository.InsertAsync(MapToRecord(jobInfo));
    }

    public virtual async Task<List<BackgroundJobInfo>> GetWaitingJobsAsync(string? applicationName, int maxResultCount)
    {
        return MapToInfoList(
            await BackgroundJobRepository.GetWaitingListAsync(applicationName, maxResultCount)
        );
    }

    public virtual async Task<List<BackgroundJobInfo>> GetWaitingJobsAsync(
        string? applicationName,
        int maxResultCount,
        BackgroundJobNameFilter? jobNameFilter)
    {
        return MapToInfoList(
            await BackgroundJobRepository.GetWaitingListAsync(applicationName, maxResultCount, jobNameFilter)
        );
    }

    public virtual async Task DeleteAsync(Guid jobId)
    {
        await BackgroundJobRepository.DeleteAsync(jobId);
    }

    public virtual async Task<int> DeleteAsync(
        string? applicationName,
        DateTime completedBefore,
        int maxResultCount,
        CancellationToken cancellationToken = default)
    {
        return await BackgroundJobRepository.DeleteAsync(applicationName, completedBefore, maxResultCount, cancellationToken);
    }

    public virtual async Task UpdateAsync(BackgroundJobInfo jobInfo)
    {
        var backgroundJobRecord = await BackgroundJobRepository.FindAsync(jobInfo.Id);
        if (backgroundJobRecord == null)
        {
            return;
        }

        MapToRecord(jobInfo, backgroundJobRecord);
        await BackgroundJobRepository.UpdateAsync(backgroundJobRecord);
    }

    private static List<BackgroundJobInfo> MapToInfoList(List<BackgroundJobRecord> records)
    {
        var jobs = new List<BackgroundJobInfo>(records.Count);
        foreach (var record in records)
        {
            jobs.Add(MapToInfo(record));
        }

        return jobs;
    }

    private static BackgroundJobInfo MapToInfo(BackgroundJobRecord record)
    {
        return new BackgroundJobInfo
        {
            Id = record.Id,
            ApplicationName = record.ApplicationName,
            JobName = record.JobName,
            JobArgs = record.JobArgs,
            TryCount = record.TryCount,
            CreationTime = record.CreationTime,
            NextTryTime = record.NextTryTime,
            LastTryTime = record.LastTryTime,
            IsAbandoned = record.IsAbandoned,
            CompletionTime = record.CompletionTime,
            Priority = (Volo.Abp.BackgroundJobs.BackgroundJobPriority)(byte)record.Priority
        };
    }

    private static BackgroundJobRecord MapToRecord(BackgroundJobInfo jobInfo)
    {
        var record = new BackgroundJobRecord(jobInfo.Id);
        MapToRecord(jobInfo, record);
        return record;
    }

    private static void MapToRecord(BackgroundJobInfo jobInfo, BackgroundJobRecord record)
    {
        record.ApplicationName = jobInfo.ApplicationName!;
        record.JobName = jobInfo.JobName;
        record.JobArgs = jobInfo.JobArgs;
        record.TryCount = jobInfo.TryCount;
        record.CreationTime = jobInfo.CreationTime;
        record.NextTryTime = jobInfo.NextTryTime;
        record.LastTryTime = jobInfo.LastTryTime;
        record.IsAbandoned = jobInfo.IsAbandoned;
        record.CompletionTime = jobInfo.CompletionTime;
        record.Priority = (BackgroundJobPriority)(byte)jobInfo.Priority;
    }
}
