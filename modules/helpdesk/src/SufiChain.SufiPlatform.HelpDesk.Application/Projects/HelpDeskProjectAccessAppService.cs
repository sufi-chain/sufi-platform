using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.HelpDesk.Permissions;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.Identity;
using Volo.Abp;
using Volo.Abp.Domain.Entities;

namespace SufiChain.SufiPlatform.HelpDesk.Projects;

public class HelpDeskProjectAccessAppService : SufiApplicationService, IHelpDeskProjectAccessAppService
{
    private readonly IHelpDeskProjectAccessGrantRepository _grantRepository;
    private readonly IHelpDeskProjectRepository _projectRepository;
    private readonly IIdentityUserRepository _userRepository;
    private readonly IIdentityRoleRepository _roleRepository;
    private readonly IOrganizationUnitRepository _organizationUnitRepository;

    public HelpDeskProjectAccessAppService(
        IHelpDeskProjectAccessGrantRepository grantRepository,
        IHelpDeskProjectRepository projectRepository,
        IIdentityUserRepository userRepository,
        IIdentityRoleRepository roleRepository,
        IOrganizationUnitRepository organizationUnitRepository)
    {
        _grantRepository = grantRepository;
        _projectRepository = projectRepository;
        _userRepository = userRepository;
        _roleRepository = roleRepository;
        _organizationUnitRepository = organizationUnitRepository;
    }

    [Authorize(HelpDeskPermissions.Projects.Default)]
    public virtual async Task<List<HelpDeskProjectAccessGrantDto>> GetListAsync(Guid projectId)
    {
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, projectId);
        var grants = await _grantRepository.GetListByProjectAsync(projectId);
        var items = new List<HelpDeskProjectAccessGrantDto>(grants.Count);
        foreach (var grant in grants.OrderBy(grant => grant.PrincipalKind).ThenBy(grant => grant.CreationTime))
        {
            items.Add(await MapAsync(grant));
        }

        return items;
    }

    [Authorize(HelpDeskPermissions.Projects.Edit)]
    public virtual async Task<HelpDeskProjectAccessGrantDto> GrantAsync(Guid projectId, GrantHelpDeskProjectAccessInput input)
    {
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, projectId);
        var project = await _projectRepository.FindAsync(projectId);
        if (project == null)
        {
            throw new EntityNotFoundException(typeof(HelpDeskProject), projectId);
        }

        if (input.PrincipalId == Guid.Empty || !Enum.IsDefined(input.PrincipalKind))
        {
            throw new BusinessException(HelpDeskErrorCodes.ProjectAccessPrincipalNotFound)
                .WithData(nameof(input.PrincipalKind), input.PrincipalKind)
                .WithData(nameof(input.PrincipalId), input.PrincipalId);
        }

        await EnsurePrincipalExistsAsync(input.PrincipalKind, input.PrincipalId);
        var existing = await _grantRepository.FindIncludingDeletedAsync(
            projectId,
            input.PrincipalKind,
            input.PrincipalId);
        if (existing != null)
        {
            if (!existing.IsDeleted)
            {
                throw DuplicateGrant(projectId, input.PrincipalId);
            }

            existing.Restore();
            await _grantRepository.UpdateAsync(existing, autoSave: true);
            return await MapAsync(existing);
        }

        var grant = new HelpDeskProjectAccessGrant(
            GuidGenerator.Create(),
            projectId,
            input.PrincipalKind,
            input.PrincipalId,
            CurrentTenant.Id);
        try
        {
            await _grantRepository.InsertAsync(grant, autoSave: true);
        }
        catch (Exception exception) when (HelpDeskProjectAccessGrantConflicts.IsUniqueViolation(exception))
        {
            throw DuplicateGrant(projectId, input.PrincipalId, exception);
        }

        return await MapAsync(grant);
    }

    protected virtual BusinessException DuplicateGrant(Guid projectId, Guid principalId, Exception? innerException = null)
    {
        return (BusinessException)new BusinessException(
                HelpDeskErrorCodes.DuplicateProjectAccessGrant,
                innerException: innerException)
            .WithData(nameof(projectId), projectId)
            .WithData(nameof(principalId), principalId);
    }

    [Authorize(HelpDeskPermissions.Projects.Edit)]
    public virtual async Task RevokeAsync(Guid projectId, Guid grantId)
    {
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, projectId);
        var grant = await _grantRepository.FindAsync(grantId);
        if (grant == null || grant.ProjectId != projectId)
        {
            throw new EntityNotFoundException(typeof(HelpDeskProjectAccessGrant), grantId);
        }

        await _grantRepository.DeleteAsync(grant, autoSave: true);
    }

    protected virtual async Task EnsurePrincipalExistsAsync(HelpDeskProjectAccessPrincipalKind kind, Guid principalId)
    {
        var found = kind switch
        {
            HelpDeskProjectAccessPrincipalKind.User => await _userRepository.FindAsync(principalId) != null,
            HelpDeskProjectAccessPrincipalKind.Role => await _roleRepository.FindAsync(principalId) != null,
            HelpDeskProjectAccessPrincipalKind.OrganizationUnit => await _organizationUnitRepository.FindAsync(principalId) != null,
            _ => false
        };

        if (!found)
        {
            throw new BusinessException(HelpDeskErrorCodes.ProjectAccessPrincipalNotFound)
                .WithData(nameof(kind), kind)
                .WithData(nameof(principalId), principalId);
        }
    }

    protected virtual async Task<HelpDeskProjectAccessGrantDto> MapAsync(HelpDeskProjectAccessGrant grant)
    {
        var displayName = await ResolveDisplayNameAsync(grant.PrincipalKind, grant.PrincipalId);
        return new HelpDeskProjectAccessGrantDto
        {
            Id = grant.Id,
            ProjectId = grant.ProjectId,
            PrincipalKind = grant.PrincipalKind,
            PrincipalId = grant.PrincipalId,
            PrincipalDisplayName = displayName,
            PrincipalMissing = string.IsNullOrWhiteSpace(displayName)
        };
    }

    protected virtual async Task<string?> ResolveDisplayNameAsync(HelpDeskProjectAccessPrincipalKind kind, Guid principalId)
    {
        switch (kind)
        {
            case HelpDeskProjectAccessPrincipalKind.User:
                return (await _userRepository.FindAsync(principalId))?.UserName;
            case HelpDeskProjectAccessPrincipalKind.Role:
                return (await _roleRepository.FindAsync(principalId))?.Name;
            case HelpDeskProjectAccessPrincipalKind.OrganizationUnit:
                return (await _organizationUnitRepository.FindAsync(principalId))?.DisplayName;
            default:
                return null;
        }
    }
}
