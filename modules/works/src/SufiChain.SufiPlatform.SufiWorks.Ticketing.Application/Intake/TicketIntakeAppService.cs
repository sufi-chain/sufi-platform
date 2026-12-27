using System.Globalization;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Ticketing;
using SufiChain.SufiPlatform.SufiWorks.Projects;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Intake;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Localization;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Permissions;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Repositories;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Workflows;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.SufiForms.Integration;
using Volo.Abp;
using Volo.Abp.Authorization;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Intake;

[ExposeServices(typeof(ITicketIntakeAppService), typeof(ILiveChatTicketIntakeBinder))]
public class TicketIntakeAppService : SufiApplicationService, ITicketIntakeAppService, ILiveChatTicketIntakeBinder
{
    private readonly TicketIntakeCatalog _catalog;
    private readonly IRepository<TicketIntakeProfile, Guid> _profiles;
    private readonly IRepository<TicketIntakeCategory, Guid> _categories;
    private readonly IRepository<TicketIntakeFormBinding, Guid> _bindings;
    private readonly IRepository<TicketIntakeDraft, Guid> _drafts;
    private readonly IFormDefinitionIntegrationService _formDefinitions;
    private readonly IFormChatIntakeIntegrationService _formIntake;
    private readonly ITicketWorkflowRepository _workflows;

    public TicketIntakeAppService(
        TicketIntakeCatalog catalog,
        IRepository<TicketIntakeProfile, Guid> profiles,
        IRepository<TicketIntakeCategory, Guid> categories,
        IRepository<TicketIntakeFormBinding, Guid> bindings,
        IRepository<TicketIntakeDraft, Guid> drafts,
        IFormDefinitionIntegrationService formDefinitions,
        IFormChatIntakeIntegrationService formIntake,
        ITicketWorkflowRepository workflows)
    {
        _catalog = catalog;
        _profiles = profiles;
        _categories = categories;
        _bindings = bindings;
        _drafts = drafts;
        _formDefinitions = formDefinitions;
        _formIntake = formIntake;
        _workflows = workflows;
        LocalizationResource = typeof(TicketingResource);
    }

    [Authorize]
    public virtual async Task<TicketIntakeProjectsDto> GetProjectsAsync()
    {
        var canCreate = await AuthorizationService.IsGrantedAsync(TicketingPermissions.Tickets.Create);
        var canOpenOwn = await AuthorizationService.IsGrantedAsync(TicketingPermissions.Tickets.My);
        if (!canCreate && !canOpenOwn)
        {
            throw new AbpAuthorizationException();
        }

        var active = await _catalog.ListActiveAsync();
        var projects = await VisibleProjectsAsync(active);
        var templateStatus = active.Count == 0
            ? null
            : DescribeInitialStatus(await _workflows.FindDefaultTemplateAsync());
        var options = new List<TicketIntakeProjectOptionDto>();
        foreach (var project in projects.OrderBy(project => project.Name, StringComparer.CurrentCulture))
        {
            var projectStatus = DescribeInitialStatus(await _workflows.FindDefaultForProjectAsync(project.Id));
            options.Add(new TicketIntakeProjectOptionDto
            {
                Id = project.Id,
                Name = project.Name,
                InitialStatusName = projectStatus ?? templateStatus
            });
        }

        return new TicketIntakeProjectsDto
        {
            // A project is required only when this actor can choose one.
            // Hidden projects must not block a portal create with an empty list.
            AllowNoProject = options.Count == 0,
            Projects = options
        };
    }

    private string? DescribeInitialStatus(TicketWorkflow? workflow)
    {
        var initial = workflow?.Statuses.OrderBy(status => status.SortOrder).FirstOrDefault(status => status.IsInitial);
        if (initial == null)
        {
            return null;
        }

        return initial.Name.Resolve(
            CultureInfo.CurrentUICulture.Name,
            "en",
            key =>
            {
                var localized = L[key];
                return localized.ResourceNotFound ? null : localized.Value;
            });
    }

    [Authorize(TicketingPermissions.ManageRouting)]
    public virtual async Task<TicketIntakeSettingsDto> GetSettingsAsync(Guid projectId)
    {
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, projectId);
        var context = await _catalog.LoadAsync(projectId);
        if (context.Project == null)
        {
            throw new BusinessException(TicketingErrorCodes.IntakeProjectNotFound);
        }

        return await MapSettingsAsync(context);
    }

    [Authorize(TicketingPermissions.ManageRouting)]
    public virtual async Task<TicketIntakeSettingsDto> SaveSettingsAsync(Guid projectId, TicketIntakeSettingsDto input)
    {
        if (!await _catalog.FeatureEnabledAsync())
        {
            throw new BusinessException(TicketingErrorCodes.IntakeFeatureDisabled);
        }

        if (input.OuStepEnabled && input.OuMode == TicketIntakeOuMode.Subtree &&
            (input.OuRootId == null || input.OuRootId == Guid.Empty))
        {
            throw new BusinessException(TicketingErrorCodes.IntakeMisconfigured);
        }

        if (input.OuStepEnabled && input.OuMode == TicketIntakeOuMode.Selection &&
            (input.SelectedOrganizationUnitIds == null || input.SelectedOrganizationUnitIds.All(id => id == Guid.Empty)))
        {
            throw new BusinessException(TicketingErrorCodes.IntakeMisconfigured);
        }

        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, projectId);
        var context = await _catalog.LoadAsync(projectId);
        if (context.Project == null || !context.Project.IsActive)
        {
            throw new BusinessException(TicketingErrorCodes.IntakeProjectNotFound);
        }

        await SaveProfileAsync(projectId, input, context);
        await SaveCategoriesAsync(projectId, input.Categories ?? new List<TicketIntakeCategoryInput>());
        await SaveBindingsAsync(projectId, input);
        return await GetSettingsAsync(projectId);
    }

    [AllowAnonymous]
    public virtual async Task<TicketIntakeProgressDto> StartAsync(StartTicketIntakeInput input)
    {
        var context = await RequireRunnableProjectAsync(input.ProjectId);
        if (!context.IsRequired)
        {
            return new TicketIntakeProgressDto { IsActive = false, IsComplete = true };
        }

        var ownerId = CurrentUser.Id;
        var visitorId = ownerId.HasValue
            ? null
            : TicketIntakeDraft.NormalizeVisitorId(input.AnonymousVisitorId);
        if (!ownerId.HasValue && visitorId == null)
        {
            throw new BusinessException(TicketingErrorCodes.IntakeCallerRequired);
        }

        var existing = await FindReusableDraftAsync(input.ProjectId, ownerId, visitorId);
        if (existing != null)
        {
            return await ToProgressAsync(existing, context);
        }

        EnsureOuChoices(context, organizationUnitId: null, categoryId: null, formCompleted: false);
        var draft = new TicketIntakeDraft(GuidGenerator.Create(), input.ProjectId, ownerId, visitorId, CurrentTenant.Id);
        draft.SetProgress(null, null, null, null, TicketIntakeDisplay.Serialize(new TicketIntakeStateDto()), isComplete: false);
        await _drafts.InsertAsync(draft, autoSave: true);
        return await ToProgressAsync(draft, context);
    }

    [AllowAnonymous]
    public virtual async Task<TicketIntakeProgressDto> AnswerAsync(AnswerTicketIntakeInput input)
    {
        var draft = await _drafts.FindAsync(input.DraftId)
                    ?? throw new BusinessException(TicketingErrorCodes.IntakeNotOwned);
        draft.EnsureCaller(CurrentUser.Id, input.AnonymousVisitorId);
        if (draft.IsComplete || draft.ConsumedByTicketId.HasValue)
        {
            var done = await _catalog.LoadAsync(draft.ProjectId);
            return await ToProgressAsync(draft, done);
        }

        var context = await RequireRunnableProjectAsync(draft.ProjectId);
        var state = TicketIntakeDisplay.Deserialize(draft.StateJson);
        var step = TicketIntakePlanner.Next(
            context.Profile,
            context.Units,
            context.Categories,
            context.Bindings,
            draft.OrganizationUnitId,
            draft.CategoryId,
            state.FormCompleted);
        if (step == null || !string.Equals(step.Key, input.StepKey, StringComparison.Ordinal))
        {
            throw new BusinessException(TicketingErrorCodes.IntakeAnswerRejected)
                .WithData("stepKey", input.StepKey);
        }

        if (step.Key == TicketIntakePlanner.FormStepKey)
        {
            await AnswerFormAsync(draft, state, step, input);
        }
        else
        {
            TicketIntakePlanner.EnsureChoice(step, input.SelectedValue);
            var selected = step.Options.First(option =>
                string.Equals(option.Value, input.SelectedValue, StringComparison.OrdinalIgnoreCase));
            if (step.Key == TicketIntakePlanner.OrganizationUnitStepKey)
            {
                draft.SetProgress(
                    Guid.Parse(selected.Value),
                    draft.CategoryId,
                    draft.FormDefinitionId,
                    draft.FormRecordId,
                    draft.StateJson,
                    isComplete: false);
                state.OrganizationUnitName = selected.Label;
            }
            else
            {
                draft.SetProgress(
                    draft.OrganizationUnitId,
                    Guid.Parse(selected.Value),
                    draft.FormDefinitionId,
                    draft.FormRecordId,
                    draft.StateJson,
                    isComplete: false);
                state.CategoryName = selected.Label;
            }
        }

        RebuildLines(state);
        var next = TicketIntakePlanner.Next(
            context.Profile,
            context.Units,
            context.Categories,
            context.Bindings,
            draft.OrganizationUnitId,
            draft.CategoryId,
            state.FormCompleted);
        var complete = next == null;
        draft.SetProgress(
            draft.OrganizationUnitId,
            draft.CategoryId,
            next?.FormDefinitionId ?? draft.FormDefinitionId,
            draft.FormRecordId,
            TicketIntakeDisplay.Serialize(state),
            complete);
        await _drafts.UpdateAsync(draft, autoSave: true);
        return await ToProgressAsync(draft, context);
    }

    [RemoteService(IsEnabled = false)]
    public virtual async Task<bool> IsRequiredAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        if (!await CanSeeProjectAsync(projectId))
        {
            return false;
        }

        var context = await _catalog.LoadAsync(projectId);
        return context.Project is { IsActive: true } && context.IsRequired;
    }

    [RemoteService(IsEnabled = false)]
    public virtual async Task EnsureReadyAsync(
        Guid projectId,
        Guid draftId,
        Guid? userId,
        string? anonymousVisitorId,
        CancellationToken cancellationToken = default)
    {
        var draft = await OwnedCompleteDraftAsync(draftId, userId, anonymousVisitorId);
        if (draft.ProjectId != projectId)
        {
            throw new BusinessException(TicketingErrorCodes.IntakeProjectMismatch);
        }
    }

    [RemoteService(IsEnabled = false)]
    public virtual async Task BindToChatSessionAsync(
        Guid draftId,
        Guid chatSessionId,
        Guid? userId,
        string? anonymousVisitorId,
        CancellationToken cancellationToken = default)
    {
        var draft = await OwnedCompleteDraftAsync(draftId, userId, anonymousVisitorId);
        draft.BindChatSession(chatSessionId);
        await _drafts.UpdateAsync(draft, autoSave: true, cancellationToken: cancellationToken);
    }

    [RemoteService(IsEnabled = false)]
    public virtual async Task<Guid?> FindSubmittedFormRecordAsync(
        Guid draftId,
        Guid formDefinitionId,
        Guid? userId,
        string? anonymousVisitorId,
        CancellationToken cancellationToken = default)
    {
        if (draftId == Guid.Empty || formDefinitionId == Guid.Empty)
        {
            return null;
        }

        var draft = await _drafts.FindAsync(draftId, cancellationToken: cancellationToken)
                    ?? throw new BusinessException(TicketingErrorCodes.IntakeNotOwned);
        draft.EnsureCaller(userId, anonymousVisitorId);
        if (!draft.IsComplete ||
            draft.FormDefinitionId != formDefinitionId ||
            draft.FormRecordId is not Guid recordId ||
            recordId == Guid.Empty)
        {
            return null;
        }

        return recordId;
    }

    private async Task<TicketIntakeDraft> OwnedCompleteDraftAsync(Guid draftId, Guid? userId, string? anonymousVisitorId)
    {
        var draft = await _drafts.FindAsync(draftId)
                    ?? throw new BusinessException(TicketingErrorCodes.IntakeNotOwned);
        draft.EnsureCaller(userId, anonymousVisitorId);
        if (!draft.IsComplete)
        {
            throw new BusinessException(TicketingErrorCodes.IntakeIncomplete);
        }

        if (draft.ConsumedByTicketId.HasValue)
        {
            throw new BusinessException(TicketingErrorCodes.IntakeAlreadyUsed);
        }

        return draft;
    }

    private async Task AnswerFormAsync(
        TicketIntakeDraft draft,
        TicketIntakeStateDto state,
        TicketIntakeStep step,
        AnswerTicketIntakeInput input)
    {
        if (step.FormDefinitionId == null)
        {
            throw new BusinessException(TicketingErrorCodes.IntakeMisconfigured);
        }

        var answers = state.FormAnswers.Select(ToFormAnswer).ToList();
        var before = await _formIntake.GetProgressAsync(step.FormDefinitionId.Value, answers);
        if (before.IsComplete || before.Question == null ||
            !string.Equals(before.Question.FieldKey, input.FieldKey, StringComparison.Ordinal))
        {
            throw new BusinessException(TicketingErrorCodes.IntakeAnswerRejected)
                .WithData("fieldKey", input.FieldKey ?? string.Empty);
        }

        var text = input.Text?.Trim();
        var selected = string.IsNullOrWhiteSpace(input.SelectedValue) ? null : input.SelectedValue.Trim();
        answers.Add(new FormChatIntakeAnswerDto
        {
            FieldKey = before.Question.FieldKey,
            Text = text,
            SelectedOptionKey = selected,
            IsCustomAnswer = input.IsCustomAnswer
        });
        var after = await _formIntake.GetProgressAsync(step.FormDefinitionId.Value, answers);
        state.FormAnswers.Add(new TicketIntakeStoredAnswerDto
        {
            FieldKey = before.Question.FieldKey,
            Text = text,
            SelectedOptionKey = selected,
            IsCustomAnswer = input.IsCustomAnswer
        });
        if (!after.IsComplete)
        {
            return;
        }

        var submission = await _formIntake.SubmitAsync(step.FormDefinitionId.Value, answers);
        state.FormCompleted = true;
        draft.SetProgress(
            draft.OrganizationUnitId,
            draft.CategoryId,
            step.FormDefinitionId,
            submission.FormRecordId,
            draft.StateJson,
            isComplete: false);
        foreach (var answer in submission.Answers)
        {
            state.Lines.Add(new TicketIntakeAnswerLineDto
            {
                Label = answer.FieldKey,
                Text = answer.Text
            });
        }
    }

    private async Task<TicketIntakeContext> RequireRunnableProjectAsync(Guid projectId)
    {
        if (!await CanSeeProjectAsync(projectId))
        {
            throw new BusinessException(TicketingErrorCodes.IntakeProjectNotFound);
        }

        var context = await _catalog.LoadAsync(projectId);
        if (context.Project == null || !context.Project.IsActive)
        {
            throw new BusinessException(TicketingErrorCodes.IntakeProjectNotFound);
        }

        return context;
    }

    private async Task<List<HelpDeskProject>> VisibleProjectsAsync(IEnumerable<HelpDeskProject> projects)
    {
        var access = await LoadAccessAsync();
        return TicketIntakeProjectAccess.Visible(
            access.IsAdministrator,
            access.Actor,
            access.Grants,
            projects).ToList();
    }

    private async Task<bool> CanSeeProjectAsync(Guid projectId)
    {
        var access = await LoadAccessAsync();
        return TicketIntakeProjectAccess.Allows(
            access.IsAdministrator,
            access.Actor,
            access.Grants,
            projectId);
    }

    /// <summary>
    /// Administrators (<c>SufiWorks.Projects.ViewAll</c>) see every project.
    /// Everyone else, including a portal user and an anonymous visitor, is limited to explicit grants.
    /// Missing access services hide every project rather than listing every active name.
    /// </summary>
    private async Task<(bool IsAdministrator, HelpDeskProjectAccessActor Actor, IReadOnlyList<HelpDeskProjectAccessGrant> Grants)> LoadAccessAsync()
    {
        var resolver = LazyServiceProvider.LazyGetService<IHelpDeskProjectAccessActorResolver>();
        var grantRepository = LazyServiceProvider.LazyGetService<IHelpDeskProjectAccessGrantRepository>();
        if (resolver == null || grantRepository == null)
        {
            return (false, HelpDeskProjectAccessActor.Anonymous, Array.Empty<HelpDeskProjectAccessGrant>());
        }

        var actor = await resolver.ResolveAsync();
        if (actor.IsAdministrator || !actor.IsAuthenticated)
        {
            return (actor.IsAdministrator, actor, Array.Empty<HelpDeskProjectAccessGrant>());
        }

        var grants = await grantRepository.GetListForActorAsync(
            actor.UserId,
            actor.RoleIds,
            actor.OrganizationUnitIds);
        return (false, actor, grants);
    }

    private void EnsureOuChoices(TicketIntakeContext context, Guid? organizationUnitId, Guid? categoryId, bool formCompleted)
    {
        var step = TicketIntakePlanner.Next(
            context.Profile,
            context.Units,
            context.Categories,
            context.Bindings,
            organizationUnitId,
            categoryId,
            formCompleted);
        if (step?.Key == TicketIntakePlanner.OrganizationUnitStepKey && step.Options.Count == 0)
        {
            throw new BusinessException(TicketingErrorCodes.IntakeMisconfigured);
        }
    }

    private async Task<TicketIntakeDraft?> FindReusableDraftAsync(Guid projectId, Guid? ownerId, string? visitorId)
    {
        var query = await _drafts.GetQueryableAsync();
        query = query.Where(item => item.ProjectId == projectId && item.ConsumedByTicketId == null);
        query = ownerId.HasValue
            ? query.Where(item => item.OwnerUserId == ownerId)
            : query.Where(item => item.AnonymousVisitorId == visitorId);
        query = query.OrderByDescending(item => item.CreationTime);
        return await AsyncExecuter.FirstOrDefaultAsync(query);
    }

    private async Task SaveProfileAsync(Guid projectId, TicketIntakeSettingsDto input, TicketIntakeContext context)
    {
        var profile = context.Profile;
        if (profile == null)
        {
            profile = new TicketIntakeProfile(GuidGenerator.Create(), projectId, CurrentTenant.Id);
            profile.SetSteps(input.OuStepEnabled, input.CategoryStepEnabled, input.FormStepEnabled);
            profile.SetOrganizationUnits(input.OuMode, input.OuRootId, input.SelectedOrganizationUnitIds);
            await _profiles.InsertAsync(profile, autoSave: true);
            return;
        }

        profile.SetSteps(input.OuStepEnabled, input.CategoryStepEnabled, input.FormStepEnabled);
        profile.SetOrganizationUnits(input.OuMode, input.OuRootId, input.SelectedOrganizationUnitIds);
        await _profiles.UpdateAsync(profile, autoSave: true);
    }

    private async Task SaveCategoriesAsync(Guid projectId, List<TicketIntakeCategoryInput> incoming)
    {
        var existing = await _categories.GetListAsync(item => item.ProjectId == projectId);
        var ids = incoming.Select(item => item.Id).Where(id => id != Guid.Empty).ToHashSet();
        foreach (var stale in existing.Where(item => !ids.Contains(item.Id)))
        {
            await _categories.DeleteAsync(stale);
        }

        foreach (var item in incoming)
        {
            if (item.Id == Guid.Empty)
            {
                throw new BusinessException(TicketingErrorCodes.IntakeBindingInvalid)
                    .WithData("reason", "CategoryId");
            }

            var row = existing.FirstOrDefault(category => category.Id == item.Id);
            if (row == null)
            {
                await _categories.InsertAsync(new TicketIntakeCategory(
                    item.Id,
                    projectId,
                    item.DisplayName,
                    item.IsActive,
                    item.SortOrder,
                    item.OrganizationUnitId,
                    CurrentTenant.Id));
            }
            else
            {
                row.Update(item.DisplayName, item.IsActive, item.SortOrder, item.OrganizationUnitId);
                await _categories.UpdateAsync(row);
            }
        }
    }

    private async Task SaveBindingsAsync(Guid projectId, TicketIntakeSettingsDto input)
    {
        var categoryIds = (input.Categories ?? new List<TicketIntakeCategoryInput>())
            .Select(item => item.Id)
            .Where(id => id != Guid.Empty)
            .ToHashSet();
        var published = await _formDefinitions.GetPublishedListAsync();
        var publishedIds = published.Select(item => item.Id).ToHashSet();
        var incoming = input.FormBindings ?? new List<TicketIntakeFormBindingInput>();
        foreach (var binding in incoming)
        {
            if (binding.Id == Guid.Empty || binding.FormDefinitionId == Guid.Empty || !publishedIds.Contains(binding.FormDefinitionId))
            {
                throw new BusinessException(TicketingErrorCodes.IntakeBindingInvalid);
            }

            if (binding.CategoryId.HasValue && !categoryIds.Contains(binding.CategoryId.Value))
            {
                throw new BusinessException(TicketingErrorCodes.IntakeBindingInvalid)
                    .WithData("categoryId", binding.CategoryId.Value);
            }
        }

        var existing = await _bindings.GetListAsync(item => item.ProjectId == projectId);
        var ids = incoming.Select(item => item.Id).ToHashSet();
        foreach (var stale in existing.Where(item => !ids.Contains(item.Id)))
        {
            await _bindings.DeleteAsync(stale);
        }

        foreach (var item in incoming)
        {
            var row = existing.FirstOrDefault(binding => binding.Id == item.Id);
            if (row == null)
            {
                await _bindings.InsertAsync(new TicketIntakeFormBinding(
                    item.Id,
                    projectId,
                    item.OrganizationUnitId,
                    item.CategoryId,
                    item.FormDefinitionId,
                    item.SortOrder,
                    CurrentTenant.Id));
            }
            else
            {
                row.Update(item.OrganizationUnitId, item.CategoryId, item.FormDefinitionId, item.SortOrder);
                await _bindings.UpdateAsync(row);
            }
        }
    }

    private async Task<TicketIntakeSettingsDto> MapSettingsAsync(TicketIntakeContext context)
    {
        var published = await SafePublishedFormsAsync();
        var profile = context.Profile;
        return new TicketIntakeSettingsDto
        {
            OuStepEnabled = profile?.OuStepEnabled ?? false,
            CategoryStepEnabled = profile?.CategoryStepEnabled ?? false,
            FormStepEnabled = profile?.FormStepEnabled ?? false,
            OuMode = profile?.OuMode ?? TicketIntakeOuMode.Selection,
            OuRootId = profile?.OuRootId,
            SelectedOrganizationUnitIds = profile?.GetSelectedOrganizationUnitIds().ToList() ?? new List<Guid>(),
            Categories = context.Categories
                .OrderBy(item => item.SortOrder)
                .Select(item => new TicketIntakeCategoryInput
                {
                    Id = item.Id,
                    DisplayName = item.DisplayName,
                    IsActive = item.IsActive,
                    SortOrder = item.SortOrder,
                    OrganizationUnitId = item.OrganizationUnitId
                })
                .ToList(),
            FormBindings = context.Bindings
                .OrderBy(item => item.SortOrder)
                .Select(item => new TicketIntakeFormBindingInput
                {
                    Id = item.Id,
                    OrganizationUnitId = item.OrganizationUnitId,
                    CategoryId = item.CategoryId,
                    FormDefinitionId = item.FormDefinitionId,
                    SortOrder = item.SortOrder
                })
                .ToList(),
            OrganizationUnits = context.Units
                .OrderBy(item => item.DisplayName, StringComparer.CurrentCulture)
                .Select(item => new TicketIntakeOrganizationUnitOptionDto
                {
                    Id = item.Id,
                    DisplayName = item.DisplayName,
                    Code = item.Code
                })
                .ToList(),
            PublishedForms = published
        };
    }

    private async Task<List<TicketIntakeFormOptionDto>> SafePublishedFormsAsync()
    {
        try
        {
            var published = await _formDefinitions.GetPublishedListAsync();
            return published
                .OrderBy(item => item.DisplayName, StringComparer.CurrentCulture)
                .Select(item => new TicketIntakeFormOptionDto
                {
                    Id = item.Id,
                    Name = string.IsNullOrWhiteSpace(item.DisplayName) ? item.Name : item.DisplayName
                })
                .ToList();
        }
        catch (JsonException)
        {
            return new List<TicketIntakeFormOptionDto>();
        }
    }

    private async Task<TicketIntakeProgressDto> ToProgressAsync(TicketIntakeDraft draft, TicketIntakeContext context)
    {
        var state = TicketIntakeDisplay.Deserialize(draft.StateJson);
        if (!context.FeatureEnabled || !context.IsRequired)
        {
            return new TicketIntakeProgressDto
            {
                IsActive = false,
                IsComplete = true,
                DraftId = draft.Id
            };
        }

        if (draft.IsComplete)
        {
            return new TicketIntakeProgressDto
            {
                IsActive = true,
                IsComplete = true,
                DraftId = draft.Id,
                FormDefinitionId = draft.FormDefinitionId
            };
        }

        var step = TicketIntakePlanner.Next(
            context.Profile,
            context.Units,
            context.Categories,
            context.Bindings,
            draft.OrganizationUnitId,
            draft.CategoryId,
            state.FormCompleted);
        if (step == null)
        {
            draft.SetProgress(
                draft.OrganizationUnitId,
                draft.CategoryId,
                draft.FormDefinitionId,
                draft.FormRecordId,
                draft.StateJson,
                isComplete: true);
            await _drafts.UpdateAsync(draft, autoSave: true);
            return new TicketIntakeProgressDto
            {
                IsActive = true,
                IsComplete = true,
                DraftId = draft.Id,
                FormDefinitionId = draft.FormDefinitionId
            };
        }

        if (step.Key == TicketIntakePlanner.OrganizationUnitStepKey && step.Options.Count == 0)
        {
            throw new BusinessException(TicketingErrorCodes.IntakeMisconfigured);
        }

        if (step.Key != TicketIntakePlanner.FormStepKey || step.FormDefinitionId == null)
        {
            return new TicketIntakeProgressDto
            {
                IsActive = true,
                DraftId = draft.Id,
                StepKey = step.Key,
                Prompt = step.Key == TicketIntakePlanner.OrganizationUnitStepKey
                    ? L["Ticketing:IntakeOrganizationUnit"]
                    : L["Ticketing:Category"],
                Options = step.Options.Select(option => new TicketIntakeOptionDto
                {
                    Value = option.Value,
                    Label = option.Label
                }).ToList()
            };
        }

        var progress = await _formIntake.GetProgressAsync(
            step.FormDefinitionId.Value,
            state.FormAnswers.Select(ToFormAnswer).ToList());
        if (progress.IsComplete || progress.Question == null)
        {
            state.FormCompleted = true;
            draft.SetProgress(
                draft.OrganizationUnitId,
                draft.CategoryId,
                step.FormDefinitionId,
                draft.FormRecordId,
                TicketIntakeDisplay.Serialize(state),
                isComplete: false);
            await _drafts.UpdateAsync(draft, autoSave: true);
            return await ToProgressAsync(draft, context);
        }

        return new TicketIntakeProgressDto
        {
            IsActive = true,
            DraftId = draft.Id,
            StepKey = TicketIntakePlanner.FormStepKey,
            FieldKey = progress.Question.FieldKey,
            Prompt = progress.Question.Prompt,
            AllowCustomAnswer = progress.Question.AllowCustomAnswer,
            FormDefinitionId = step.FormDefinitionId,
            Options = progress.Question.Options.Select(option => new TicketIntakeOptionDto
            {
                Value = option.Key,
                Label = option.Label
            }).ToList()
        };
    }

    private void RebuildLines(TicketIntakeStateDto state)
    {
        var formLines = state.Lines
            .Where(line => state.FormAnswers.Any(answer => string.Equals(answer.FieldKey, line.Label, StringComparison.Ordinal)))
            .ToList();
        state.Lines = new List<TicketIntakeAnswerLineDto>();
        if (!string.IsNullOrWhiteSpace(state.OrganizationUnitName))
        {
            state.Lines.Add(new TicketIntakeAnswerLineDto
            {
                Label = L["Ticketing:IntakeOrganizationUnit"],
                Text = state.OrganizationUnitName
            });
        }

        if (!string.IsNullOrWhiteSpace(state.CategoryName))
        {
            state.Lines.Add(new TicketIntakeAnswerLineDto
            {
                Label = L["Ticketing:Category"],
                Text = state.CategoryName
            });
        }

        state.Lines.AddRange(formLines);
    }

    private static FormChatIntakeAnswerDto ToFormAnswer(TicketIntakeStoredAnswerDto answer)
    {
        return new FormChatIntakeAnswerDto
        {
            FieldKey = answer.FieldKey,
            Text = answer.Text,
            SelectedOptionKey = answer.SelectedOptionKey,
            IsCustomAnswer = answer.IsCustomAnswer
        };
    }
}
