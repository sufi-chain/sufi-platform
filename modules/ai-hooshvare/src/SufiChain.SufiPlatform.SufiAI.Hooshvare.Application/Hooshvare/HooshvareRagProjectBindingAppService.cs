using Microsoft.AspNetCore.Authorization;

using SufiChain.SufiPlatform.Application.Services;

using SufiChain.SufiPlatform.HelpDesk.Ai;

using SufiChain.SufiPlatform.SufiAI.Hooshvare.Permissions;

using Volo.Abp;

using Volo.Abp.Domain.Entities;



namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;



[Authorize(AIHooshvarePermissions.Default)]

public class HooshvareRagProjectBindingAppService :

    SufiApplicationService,

    IHooshvareRagProjectBindingAppService

{

    private readonly IHooshvareRagProjectBindingRepository _repository;

    private readonly IHooshvareDefinitionRepository _hooshvareRepository;

    private readonly HooshvareBusinessLocalizationService _businessLocalization;

    private IHelpDeskRagProjectCatalogIntegrationService? HelpDeskRagCatalog =>

        LazyServiceProvider.LazyGetService<IHelpDeskRagProjectCatalogIntegrationService>();



    public HooshvareRagProjectBindingAppService(

        IHooshvareRagProjectBindingRepository repository,

        IHooshvareDefinitionRepository hooshvareRepository,

        HooshvareBusinessLocalizationService businessLocalization)

    {

        _repository = repository;

        _hooshvareRepository = hooshvareRepository;

        _businessLocalization = businessLocalization;

    }



    public virtual async Task<List<HooshvareRagProjectBindingDto>> GetListAsync(

        Guid hooshvareId,

        GetHooshvareRagProjectBindingsInput input)

    {

        await EnsureHooshvareExistsAsync(hooshvareId);



        var bindings = await _repository.GetListByHooshvareAsync(

            hooshvareId,

            NormalizeOptionalSource(input.SourceName),

            input.IncludeDisabled);



        if (input.ProjectId.HasValue)

        {

            bindings = bindings

                .Where(x => x.ProjectId == input.ProjectId.Value)

                .ToList();

        }



        return bindings.Select(MapToDto).ToList();

    }



    public virtual async Task<List<HooshvareRagProjectConsumerDto>> GetProjectConsumersAsync(

        Guid projectId,

        string sourceName = HooshvareRagSourceNames.HelpDeskKnowledgeBase)

    {

        await CheckPolicyAsync(AIHooshvarePermissions.Default);

        var bindings = await _repository.GetListByProjectAsync(

            projectId,

            NormalizeSource(sourceName));

        var consumers = new List<HooshvareRagProjectConsumerDto>();

        foreach (var binding in bindings.Where(item => item.IsEnabled))

        {

            var hooshvare = await _hooshvareRepository.FindAsync(binding.HooshvareId);

            if (hooshvare == null || hooshvare.IsDeleted || !hooshvare.IsEnabled)

            {

                continue;

            }



            consumers.Add(new HooshvareRagProjectConsumerDto

            {

                Id = binding.Id,

                HooshvareId = binding.HooshvareId,

                HooshvareName = _businessLocalization.ResolveDisplayName(hooshvare),

                SourceName = binding.SourceName,

                SourceDisplayName = _businessLocalization.ResolveRagSourceDisplayName(binding.SourceName),

                IsEnabled = binding.IsEnabled

            });

        }



        return consumers.OrderBy(item => item.HooshvareName).ToList();

    }



    [Authorize(AIHooshvarePermissions.Edit)]

    public virtual async Task<HooshvareRagProjectBindingDto> AddAsync(

        Guid hooshvareId,

        CreateHooshvareRagProjectBindingDto input)

    {

        await EnsureHooshvareExistsAsync(hooshvareId);



        var sourceName = NormalizeSource(input.SourceName);

        await EnsureProjectEligibleAsync(hooshvareId, input.ProjectId, sourceName);

        var existing = await _repository.FindAsync(hooshvareId, input.ProjectId, sourceName);

        if (existing != null)

        {

            existing.Enable();

            await _repository.UpdateAsync(existing, autoSave: true);

            InvalidateBindingCache(hooshvareId);

            return MapToDto(existing);

        }



        var binding = new HooshvareRagProjectBinding(

            GuidGenerator.Create(),

            CurrentTenant.Id,

            hooshvareId,

            input.ProjectId,

            sourceName);

        await _repository.InsertAsync(binding, autoSave: true);

        InvalidateBindingCache(hooshvareId);

        return MapToDto(binding);

    }



    [Authorize(AIHooshvarePermissions.Edit)]

    public virtual async Task<HooshvareRagProjectBindingDto> SetAsync(

        Guid hooshvareId,

        Guid projectId,

        SetHooshvareRagProjectBindingInput input,

        string sourceName = HooshvareRagSourceNames.HelpDeskKnowledgeBase)

    {

        await EnsureHooshvareExistsAsync(hooshvareId);



        var normalizedSource = NormalizeSource(sourceName);

        if (input.Enabled)

        {

            await EnsureProjectEligibleAsync(hooshvareId, projectId, normalizedSource);

        }



        var binding = await _repository.FindAsync(hooshvareId, projectId, normalizedSource);

        if (binding == null)

        {

            if (!input.Enabled)

            {

                throw new EntityNotFoundException(

                    typeof(HooshvareRagProjectBinding),

                    $"{hooshvareId:D}/{projectId:D}/{normalizedSource}");

            }



            binding = new HooshvareRagProjectBinding(

                GuidGenerator.Create(),

                CurrentTenant.Id,

                hooshvareId,

                projectId,

                normalizedSource);

            await _repository.InsertAsync(binding, autoSave: true);

        }

        else

        {

            if (input.Enabled)

            {

                binding.Enable();

            }

            else

            {

                binding.Disable();

            }



            await _repository.UpdateAsync(binding, autoSave: true);

        }



        InvalidateBindingCache(hooshvareId);

        return MapToDto(binding);

    }



    [Authorize(AIHooshvarePermissions.Edit)]

    public virtual async Task RemoveAsync(

        Guid hooshvareId,

        Guid projectId,

        string sourceName = HooshvareRagSourceNames.HelpDeskKnowledgeBase)

    {

        var binding = await _repository.FindAsync(

            hooshvareId,

            projectId,

            NormalizeSource(sourceName));

        if (binding != null)

        {

            await _repository.DeleteAsync(binding, autoSave: true);

            InvalidateBindingCache(hooshvareId);

        }

    }



    protected virtual void InvalidateBindingCache(Guid hooshvareId)

    {

        LazyServiceProvider.LazyGetService<IHooshvareRagProjectBindingListCache>()

            ?.Invalidate(CurrentTenant.Id, hooshvareId);

    }



    protected virtual async Task EnsureHooshvareExistsAsync(Guid hooshvareId)

    {

        if (hooshvareId == Guid.Empty)

        {

            throw new BusinessException("SufiAIHooshvare:HooshvareRequired");

        }



        await _hooshvareRepository.GetAsync(hooshvareId);

    }



    protected virtual async Task EnsureProjectEligibleAsync(

        Guid hooshvareId,

        Guid projectId,

        string sourceName)

    {

        if (HooshvareRagSourceNames.IsHooshvareKnowledgeBase(sourceName))

        {

            throw new BusinessException(AIHooshvareErrorCodes.RagSourceDoesNotUseProjects)

                .WithData("SourceName", _businessLocalization.ResolveRagSourceDisplayName(sourceName));

        }



        if (!HooshvareRagSourceNames.IsHelpDeskKnowledgeBase(sourceName))

        {

            return;

        }



        var catalog = HelpDeskRagCatalog

            ?? throw new BusinessException("SufiHelpDesk:RagCatalogUnavailable")

                .WithData("SourceName", sourceName);



        var validation = await catalog.ValidateAsync(hooshvareId, [projectId], sourceName);

        if (!validation.IsValid)

        {

            var invalid = validation.InvalidProjects[0];

            throw new BusinessException("SufiHelpDesk:InvalidRagProjectBinding")

                .WithData("ProjectId", invalid.ProjectId)

                .WithData("Code", invalid.Code)

                .WithData("Message", invalid.Message);

        }

    }



    protected virtual string NormalizeSource(string sourceName)

    {

        return Check.NotNullOrWhiteSpace(sourceName, nameof(sourceName)).Trim();

    }



    protected virtual string? NormalizeOptionalSource(string? sourceName)

    {

        return string.IsNullOrWhiteSpace(sourceName)

            ? null

            : NormalizeSource(sourceName);

    }



    protected virtual HooshvareRagProjectBindingDto MapToDto(

        HooshvareRagProjectBinding binding)

    {

        return new HooshvareRagProjectBindingDto

        {

            Id = binding.Id,

            TenantId = binding.TenantId,

            HooshvareId = binding.HooshvareId,

            ProjectId = binding.ProjectId,

            SourceName = binding.SourceName,

            IsEnabled = binding.IsEnabled,

            CreationTime = binding.CreationTime,

            CreatorId = binding.CreatorId,

            LastModificationTime = binding.LastModificationTime,

            LastModifierId = binding.LastModifierId,

            IsDeleted = binding.IsDeleted,

            DeleterId = binding.DeleterId,

            DeletionTime = binding.DeletionTime

        };

    }

}

