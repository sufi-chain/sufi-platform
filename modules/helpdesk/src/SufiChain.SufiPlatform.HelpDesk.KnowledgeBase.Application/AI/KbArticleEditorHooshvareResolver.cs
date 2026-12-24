using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using SufiChain.SufiPlatform.HelpDesk.Ai;
using SufiChain.SufiPlatform.HelpDesk.Features;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Localization;
using SufiChain.SufiPlatform.SufiAI.Hooshvare;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Features;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.AI;

public interface IKbArticleEditorHooshvareResolver
{
    Task<ArticleEditorHooshvareDto> ResolveAsync(
        Guid projectId,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Resolves the article-editor hooshvare from the project's Content Editing assignment,
/// then the canonical <see cref="PlatformHooshvareKeys.HelpDeskKbArticleEditor"/> key.
/// Feature, seed, and binding failures each use their own error code.
/// </summary>
public class KbArticleEditorHooshvareResolver : IKbArticleEditorHooshvareResolver, ITransientDependency
{
    private readonly IFeatureChecker _featureChecker;
    private readonly IHelpDeskAiWorkspaceResolver _workspaceResolver;
    private readonly IHooshvareCatalogAppService? _catalog;
    private readonly IStringLocalizer<KnowledgeBaseResource> _localizer;

    public KbArticleEditorHooshvareResolver(
        IFeatureChecker featureChecker,
        IHelpDeskAiWorkspaceResolver workspaceResolver,
        IHooshvareCatalogAppService catalog,
        IStringLocalizer<KnowledgeBaseResource> localizer)
    {
        _featureChecker = featureChecker;
        _workspaceResolver = workspaceResolver;
        _catalog = catalog;
        _localizer = localizer;
    }

    public KbArticleEditorHooshvareResolver(
        IFeatureChecker featureChecker,
        IHelpDeskAiWorkspaceResolver workspaceResolver,
        IServiceProvider serviceProvider,
        IStringLocalizer<KnowledgeBaseResource> localizer)
    {
        _featureChecker = featureChecker;
        _workspaceResolver = workspaceResolver;
        _catalog = serviceProvider.GetService<IHooshvareCatalogAppService>();
        _localizer = localizer;
    }

    public virtual async Task<ArticleEditorHooshvareDto> ResolveAsync(
        Guid projectId,
        CancellationToken cancellationToken = default)
    {
        var featureName = HelpDeskFeatures.Names.KnowledgeBaseArticleHooshvare;
        if (!await _featureChecker.IsEnabledAsync(featureName))
        {
            throw new BusinessException(
                    KnowledgeBaseErrorCodes.ArticleHooshvareFeatureDisabled,
                    _localizer["KnowledgeBase:ArticleHooshvareFeatureDisabled", featureName].Value)
                .WithData("Feature", featureName)
                .WithData("ProjectId", projectId);
        }

        var binding = await _workspaceResolver.ResolveAsync(
            projectId,
            HelpDeskAiWorkspacePurpose.ContentEditing,
            cancellationToken);
        var contentEditingId = GetContentEditingHooshvareId(binding);

        if (_catalog == null)
        {
            throw new BusinessException(
                    KnowledgeBaseErrorCodes.ArticleHooshvareNotSeeded,
                    _localizer["KnowledgeBase:ArticleHooshvareNotSeeded", PlatformHooshvareKeys.HelpDeskKbArticleEditor].Value)
                .WithData("ProjectId", projectId)
                .WithData("Key", PlatformHooshvareKeys.HelpDeskKbArticleEditor);
        }

        if (contentEditingId.HasValue)
        {
            var byPurpose = await TryGetCatalogItemAsync(() => _catalog.GetAsync(contentEditingId.Value));
            if (byPurpose != null)
            {
                return Map(byPurpose);
            }
        }

        var byKey = await TryGetCatalogItemAsync(
            () => _catalog.GetByKeyAsync(PlatformHooshvareKeys.HelpDeskKbArticleEditor));
        if (byKey != null)
        {
            return Map(byKey);
        }

        if (!contentEditingId.HasValue)
        {
            throw new BusinessException(
                    KnowledgeBaseErrorCodes.ArticleHooshvareNotBound,
                    _localizer["KnowledgeBase:ArticleHooshvareNotBound"].Value)
                .WithData("ProjectId", projectId)
                .WithData("Purpose", HelpDeskAiWorkspacePurpose.ContentEditing.ToString());
        }

        throw new BusinessException(
                KnowledgeBaseErrorCodes.ArticleHooshvareNotSeeded,
                _localizer["KnowledgeBase:ArticleHooshvareNotSeeded", PlatformHooshvareKeys.HelpDeskKbArticleEditor].Value)
            .WithData("ProjectId", projectId)
            .WithData("Key", PlatformHooshvareKeys.HelpDeskKbArticleEditor)
            .WithData("HooshvareId", contentEditingId.Value);
    }

    /// <summary>
    /// Only a project assignment stored for Content Editing counts.
    /// Default-purpose and tenant-default fallbacks are not that purpose; the canonical key is the fallback.
    /// </summary>
    protected virtual Guid? GetContentEditingHooshvareId(HelpDeskAiBindingResultDto binding)
    {
        if (binding.Source != HelpDeskAiBindingSource.Project ||
            binding.HooshvareId is not Guid hooshvareId ||
            hooshvareId == Guid.Empty)
        {
            return null;
        }

        return hooshvareId;
    }

    protected virtual async Task<HooshvareCatalogItemDto?> TryGetCatalogItemAsync(
        Func<Task<HooshvareCatalogItemDto>> load)
    {
        try
        {
            return await load();
        }
        catch (BusinessException ex) when (ex.Code == AIHooshvareErrorCodes.HooshvareNotFound ||
                                           ex.Code == AIHooshvareErrorCodes.HooshvareDisabled)
        {
            return null;
        }
        catch (EntityNotFoundException)
        {
            return null;
        }
    }

    protected virtual ArticleEditorHooshvareDto Map(HooshvareCatalogItemDto item)
    {
        return new ArticleEditorHooshvareDto
        {
            Id = item.Id,
            Key = item.Key,
            DisplayName = item.DisplayName,
            WorkspaceId = item.WorkspaceId,
            WorkspaceName = item.WorkspaceName,
            AllowUserModelSelection = item.AllowUserModelSelection,
            AllowComposerEmoji = item.AllowComposerEmoji,
            AllowComposerAudio = item.AllowComposerAudio,
            AllowComposerAttachment = item.AllowComposerAttachment,
            AllowComposerContext = item.AllowComposerContext,
            ShortcutPromptsJson = item.ShortcutPromptsJson
        };
    }
}
