using SufiChain.SufiPlatform.HelpDesk.Ticketing;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Questions;
using Volo.Abp;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Intake;

/// <summary>
/// Decides which intake step comes next and checks choice answers with the shared question engine.
/// </summary>
public static class TicketIntakePlanner
{
    public const string OrganizationUnitStepKey = "ou";

    public const string CategoryStepKey = "category";

    public const string FormStepKey = "form";

    public static bool IsConfigured(TicketIntakeProfile? profile)
    {
        return profile != null &&
               (profile.OuStepEnabled || profile.CategoryStepEnabled || profile.FormStepEnabled);
    }

    public static bool IsRequired(
        TicketIntakeProfile? profile,
        IReadOnlyList<TicketIntakeOrganizationUnit> units,
        IReadOnlyList<TicketIntakeCategory> categories,
        IReadOnlyList<TicketIntakeFormBinding> bindings)
    {
        if (!IsConfigured(profile) || profile == null)
        {
            return false;
        }

        if (profile.OuStepEnabled)
        {
            return true;
        }

        if (profile.CategoryStepEnabled &&
            VisibleCategories(profile, categories, organizationUnitId: null).Count > 0)
        {
            return true;
        }

        return profile.FormStepEnabled &&
               ResolveForm(profile, bindings, organizationUnitId: null, categoryId: null).HasValue;
    }

    public static IReadOnlyList<TicketIntakeChoice> VisibleOrganizationUnits(
        TicketIntakeProfile profile,
        IReadOnlyList<TicketIntakeOrganizationUnit> units)
    {
        if (!profile.OuStepEnabled)
        {
            return Array.Empty<TicketIntakeChoice>();
        }

        IEnumerable<TicketIntakeOrganizationUnit> matched = profile.OuMode switch
        {
            TicketIntakeOuMode.Subtree => Subtree(profile.OuRootId, units),
            _ => Selection(profile.GetSelectedOrganizationUnitIds(), units)
        };

        return matched
            .OrderBy(unit => unit.Code, StringComparer.Ordinal)
            .ThenBy(unit => unit.DisplayName, StringComparer.CurrentCulture)
            .Select(unit => new TicketIntakeChoice(unit.Id.ToString("D"), unit.DisplayName))
            .ToList();
    }

    public static IReadOnlyList<TicketIntakeChoice> VisibleCategories(
        TicketIntakeProfile profile,
        IReadOnlyList<TicketIntakeCategory> categories,
        Guid? organizationUnitId)
    {
        if (!profile.CategoryStepEnabled)
        {
            return Array.Empty<TicketIntakeChoice>();
        }

        var active = categories.Where(category => category.IsActive);
        if (profile.OuStepEnabled)
        {
            active = active.Where(category =>
                category.OrganizationUnitId == null ||
                category.OrganizationUnitId == organizationUnitId);
        }

        return active
            .OrderBy(category => category.SortOrder)
            .ThenBy(category => category.DisplayName, StringComparer.CurrentCulture)
            .Select(category => new TicketIntakeChoice(category.Id.ToString("D"), category.DisplayName))
            .ToList();
    }

    /// <summary>
    /// Most specific binding wins: organization unit and category, then category, then organization unit, then the project default.
    /// Equal specificity uses the lowest sort order.
    /// </summary>
    public static Guid? ResolveForm(
        TicketIntakeProfile profile,
        IReadOnlyList<TicketIntakeFormBinding> bindings,
        Guid? organizationUnitId,
        Guid? categoryId)
    {
        if (!profile.FormStepEnabled)
        {
            return null;
        }

        TicketIntakeFormBinding? best = null;
        var bestScore = 0;
        foreach (var binding in bindings.OrderBy(item => item.SortOrder).ThenBy(item => item.Id))
        {
            var score = Score(binding, organizationUnitId, categoryId);
            if (score > bestScore)
            {
                bestScore = score;
                best = binding;
            }
        }

        return best?.FormDefinitionId;
    }

    public static TicketIntakeStep? Next(
        TicketIntakeProfile? profile,
        IReadOnlyList<TicketIntakeOrganizationUnit> units,
        IReadOnlyList<TicketIntakeCategory> categories,
        IReadOnlyList<TicketIntakeFormBinding> bindings,
        Guid? organizationUnitId,
        Guid? categoryId,
        bool formCompleted)
    {
        if (!IsConfigured(profile) || profile == null)
        {
            return null;
        }

        if (profile.OuStepEnabled && organizationUnitId == null)
        {
            return new TicketIntakeStep(
                OrganizationUnitStepKey,
                VisibleOrganizationUnits(profile, units),
                formDefinitionId: null);
        }

        if (profile.CategoryStepEnabled && categoryId == null)
        {
            var options = VisibleCategories(profile, categories, organizationUnitId);
            if (options.Count > 0)
            {
                return new TicketIntakeStep(CategoryStepKey, options, formDefinitionId: null);
            }
        }

        if (profile.FormStepEnabled && !formCompleted)
        {
            var formId = ResolveForm(profile, bindings, organizationUnitId, categoryId);
            if (formId.HasValue)
            {
                return new TicketIntakeStep(FormStepKey, Array.Empty<TicketIntakeChoice>(), formId);
            }
        }

        return null;
    }

    /// <summary>
    /// Rejects a choice the current step did not offer. The shared question engine is the checker.
    /// </summary>
    public static void EnsureChoice(TicketIntakeStep step, string? selected)
    {
        var script = new QuestionScript
        {
            Mode = QuestionRunMode.ScriptedFlow,
            Steps = new[]
            {
                new QuestionStep
                {
                    Key = step.Key,
                    StepType = BotIntakeStepType.SingleChoice,
                    Required = true,
                    AllowCustomAnswer = false,
                    Options = step.Options
                        .Select(option => new QuestionOption { Value = option.Value, Label = option.Label })
                        .ToList()
                }
            }
        };

        var visible = QuestionEngine.FirstVisible(script, Array.Empty<QuestionStoredAnswer>());
        if (visible == null)
        {
            throw new BusinessException(TicketingErrorCodes.IntakeAnswerRejected)
                .WithData("stepKey", step.Key);
        }

        try
        {
            QuestionEngine.EnsureAcceptable(visible, selected, text: null, custom: false);
        }
        catch (Volo.Abp.BusinessException exception)
        {
            throw new BusinessException(TicketingErrorCodes.IntakeAnswerRejected)
                .WithData("stepKey", step.Key)
                .WithData("reason", exception.Code ?? string.Empty);
        }
    }

    private static int Score(TicketIntakeFormBinding binding, Guid? organizationUnitId, Guid? categoryId)
    {
        var ouSet = binding.OrganizationUnitId.HasValue;
        var categorySet = binding.CategoryId.HasValue;
        if (ouSet && binding.OrganizationUnitId != organizationUnitId)
        {
            return 0;
        }

        if (categorySet && binding.CategoryId != categoryId)
        {
            return 0;
        }

        if (ouSet && categorySet)
        {
            return 4;
        }

        if (categorySet)
        {
            return 3;
        }

        if (ouSet)
        {
            return 2;
        }

        return 1;
    }

    private static IEnumerable<TicketIntakeOrganizationUnit> Subtree(
        Guid? rootId,
        IReadOnlyList<TicketIntakeOrganizationUnit> units)
    {
        if (rootId == null || rootId == Guid.Empty)
        {
            return Array.Empty<TicketIntakeOrganizationUnit>();
        }

        var root = units.FirstOrDefault(unit => unit.Id == rootId.Value);
        if (root == null)
        {
            return Array.Empty<TicketIntakeOrganizationUnit>();
        }

        var prefix = string.IsNullOrWhiteSpace(root.Code) ? null : root.Code + ".";
        return units.Where(unit =>
            unit.Id == root.Id ||
            (prefix != null && unit.Code.StartsWith(prefix, StringComparison.Ordinal)));
    }

    private static IEnumerable<TicketIntakeOrganizationUnit> Selection(
        IReadOnlyList<Guid> selectedIds,
        IReadOnlyList<TicketIntakeOrganizationUnit> units)
    {
        var selected = selectedIds.ToHashSet();
        return units.Where(unit => selected.Contains(unit.Id));
    }
}

public sealed class TicketIntakeOrganizationUnit
{
    public TicketIntakeOrganizationUnit(Guid id, Guid? parentId, string code, string displayName)
    {
        Id = id;
        ParentId = parentId;
        Code = code ?? string.Empty;
        DisplayName = displayName ?? string.Empty;
    }

    public Guid Id { get; }

    public Guid? ParentId { get; }

    public string Code { get; }

    public string DisplayName { get; }
}

public sealed class TicketIntakeChoice
{
    public TicketIntakeChoice(string value, string label)
    {
        Value = value;
        Label = label;
    }

    public string Value { get; }

    public string Label { get; }
}

public sealed class TicketIntakeStep
{
    public TicketIntakeStep(string key, IReadOnlyList<TicketIntakeChoice> options, Guid? formDefinitionId)
    {
        Key = key;
        Options = options;
        FormDefinitionId = formDefinitionId;
    }

    public string Key { get; }

    public IReadOnlyList<TicketIntakeChoice> Options { get; }

    public Guid? FormDefinitionId { get; }
}
