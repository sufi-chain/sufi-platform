using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.FileManager.FileItems;
using SufiChain.SufiPlatform.SufiForms.Enums;
using SufiChain.SufiPlatform.SufiForms.Forms;
using SufiChain.SufiPlatform.SufiForms.Jobs.Dtos;
using SufiChain.SufiPlatform.SufiForms.Permissions;
using SufiChain.SufiPlatform.SufiForms.Records.Dtos;
using Volo.Abp;
using Volo.Abp.BackgroundJobs;

namespace SufiChain.SufiPlatform.SufiForms.Jobs;

[Authorize(SufiFormsPermissions.Records.Default)]
public class FormDataJobAppService : SufiApplicationService, IFormDataJobAppService
{
    protected IFormDataJobRepository JobRepository { get; }
    protected IFormDefinitionRepository DefinitionRepository { get; }
    protected IBackgroundJobManager BackgroundJobManager { get; }
    protected IFileItemAppService FileItemAppService { get; }

    public FormDataJobAppService(
        IFormDataJobRepository jobRepository,
        IFormDefinitionRepository definitionRepository,
        IBackgroundJobManager backgroundJobManager,
        IFileItemAppService fileItemAppService)
    {
        JobRepository = jobRepository;
        DefinitionRepository = definitionRepository;
        BackgroundJobManager = backgroundJobManager;
        FileItemAppService = fileItemAppService;
        LocalizationResource = typeof(Localization.SufiFormsResource);
    }

    public virtual async Task<PagedResultDto<FormDataJobDto>> GetListAsync(GetFormDataJobsInput input)
    {
        List<FormDataJob> items;
        long total;

        if (!string.IsNullOrWhiteSpace(input.FormKey))
        {
            items = await JobRepository.GetListByFormKeyAsync(
                input.FormKey,
                input.Status,
                input.SkipCount,
                input.MaxResultCount);
            total = items.Count; // approximate; fine for v1 admin panel
            if (items.Count == input.MaxResultCount || input.SkipCount > 0)
            {
                // Prefer accurate count when paging
                var all = await JobRepository.GetListByFormKeyAsync(input.FormKey, input.Status, 0, int.MaxValue);
                total = all.Count;
            }
        }
        else
        {
            items = await JobRepository.GetListAsync();
            total = items.Count;
            items = items
                .OrderByDescending(x => x.CreationTime)
                .Skip(input.SkipCount)
                .Take(input.MaxResultCount)
                .ToList();
        }

        return new PagedResultDto<FormDataJobDto>(
            total,
            items.Select(MapToDto).ToList());
    }

    public virtual async Task<FormDataJobDto> GetAsync(Guid id)
    {
        var job = await JobRepository.GetAsync(id);
        return MapToDto(job);
    }

    [Authorize(SufiFormsPermissions.Records.Export)]
    public virtual async Task<FormDataJobDto> EnqueueExportAsync(string formKey, EnqueueExportJobDto input)
    {
        var definition = await DefinitionRepository.GetByKeyAsync(formKey);

        if (await JobRepository.HasRunningJobAsync(definition.Id, Enums.FormDataJobType.Export))
        {
            throw new BusinessException(SufiFormsErrorCodes.FormDataJobAlreadyRunning)
                .WithData("formKey", formKey);
        }

        var job = new FormDataJob(
            GuidGenerator.Create(),
            CurrentTenant.Id,
            Enums.FormDataJobType.Export,
            definition.Id,
            definition.Key,
            CurrentUser.Id!.Value);

        if (input.Filter != null)
        {
            job.SetFilterSnapshot(JsonSerializer.Serialize(input.Filter));
        }

        await JobRepository.InsertAsync(job, autoSave: true);

        await BackgroundJobManager.EnqueueAsync(new FormRecordExportJobArgs
        {
            FormDataJobId = job.Id,
            TenantId = CurrentTenant.Id
        });

        return MapToDto(job);
    }

    [Authorize(SufiFormsPermissions.Records.Import)]
    public virtual async Task<FormDataJobDto> EnqueueImportAsync(string formKey, EnqueueImportJobDto input)
    {
        var definition = await DefinitionRepository.GetByKeyAsync(formKey);
        if (definition.PublishState == FormPublishState.Draft)
        {
            throw new BusinessException(SufiFormsErrorCodes.FormDefinitionNotPublished)
                .WithData("formKey", formKey);
        }

        if (definition.PublishState == FormPublishState.Archived)
        {
            throw new BusinessException(SufiFormsErrorCodes.FormDefinitionArchived)
                .WithData("formKey", formKey);
        }

        if (!definition.IsActive)
        {
            throw new BusinessException(SufiFormsErrorCodes.FormDefinitionInactive)
                .WithData("formKey", formKey);
        }

        if (await JobRepository.HasRunningJobAsync(definition.Id, Enums.FormDataJobType.Import))
        {
            throw new BusinessException(SufiFormsErrorCodes.FormDataJobAlreadyRunning)
                .WithData("formKey", formKey);
        }

        var job = new FormDataJob(
            GuidGenerator.Create(),
            CurrentTenant.Id,
            Enums.FormDataJobType.Import,
            definition.Id,
            definition.Key,
            CurrentUser.Id!.Value);

        job.SetSourceFileItemId(input.SourceFileItemId);

        await JobRepository.InsertAsync(job, autoSave: true);

        await BackgroundJobManager.EnqueueAsync(new FormRecordImportJobArgs
        {
            FormDataJobId = job.Id,
            TenantId = CurrentTenant.Id
        });

        return MapToDto(job);
    }

    public virtual async Task<FormDataJobDto> CancelAsync(Guid id)
    {
        var job = await JobRepository.GetAsync(id);
        await CheckJobPermissionAsync(job);
        job.Cancel();
        await JobRepository.UpdateAsync(job, autoSave: true);
        return MapToDto(job);
    }

    public virtual async Task<FileContentResultDto> GetResultAsync(Guid id)
    {
        var job = await JobRepository.GetAsync(id);
        await CheckJobPermissionAsync(job);
        if (!job.ResultFileItemId.HasValue)
        {
            throw new BusinessException(SufiFormsErrorCodes.FormDataJobResultNotFound)
                .WithData("jobId", id);
        }

        return await FileItemAppService.GetDownloadContentAsync(job.ResultFileItemId.Value, token: null);
    }

    protected virtual Task CheckJobPermissionAsync(FormDataJob job)
    {
        return AuthorizationService.CheckAsync(
            job.JobType == FormDataJobType.Import
                ? SufiFormsPermissions.Records.Import
                : SufiFormsPermissions.Records.Export);
    }

    protected virtual FormDataJobDto MapToDto(FormDataJob job) =>
        ObjectMapper.Map<FormDataJob, FormDataJobDto>(job);
}
