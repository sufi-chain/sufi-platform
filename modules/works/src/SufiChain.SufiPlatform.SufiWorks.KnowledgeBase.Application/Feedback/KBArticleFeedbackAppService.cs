using System.Globalization;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Caching.Distributed;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Articles;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Repositories;
using SufiChain.SufiPlatform.SufiWorks.Projects;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Guids;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Feedback;

public class KBArticleFeedbackAppService : SufiApplicationService, IKBArticleFeedbackAppService
{
    private readonly IDistributedCache _cache;
    private readonly IGuidGenerator _guidGenerator;
    private readonly IKBArticleRepository _articleRepository;
    private readonly IHelpDeskProjectRepository _projectRepository;

    public KBArticleFeedbackAppService(
        IDistributedCache cache,
        IGuidGenerator guidGenerator,
        IKBArticleRepository articleRepository,
        IHelpDeskProjectRepository projectRepository)
    {
        _cache = cache;
        _guidGenerator = guidGenerator;
        _articleRepository = articleRepository;
        _projectRepository = projectRepository;
    }

    [AllowAnonymous]
    public virtual async Task<KBArticleFeedbackResultDto> CreateAsync(CreateKBArticleFeedbackDto input)
    {
        await EnsurePublicArticleAsync(input);

        var principal = CurrentUser.Id.HasValue
            ? "user:" + CurrentUser.Id.Value.ToString("N")
            : "visitor:" + NormalizeVisitor(input.VisitorId);
        var key = string.Create(
            CultureInfo.InvariantCulture,
            $"kb:feedback:{(CurrentTenant.Id ?? Guid.Empty):N}:{input.ArticleId:N}:{principal}");
        var existing = await _cache.GetStringAsync(key);
        if (!string.IsNullOrWhiteSpace(existing) &&
            JsonSerializer.Deserialize<StoredFeedback>(existing) is { } stored)
        {
            return ToResult(input, stored, alreadyRecorded: true);
        }

        var created = new StoredFeedback(_guidGenerator.Create(), input.Helpful, Clock.Now);
        await _cache.SetStringAsync(
            key,
            JsonSerializer.Serialize(created),
            new DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromDays(180)
            });
        return ToResult(input, created, alreadyRecorded: false);
    }

    private async Task EnsurePublicArticleAsync(CreateKBArticleFeedbackDto input)
    {
        var project = await _projectRepository.FindAsync(input.ProjectId);
        var article = await _articleRepository.FindAsync(input.ArticleId, includeDetails: true);
        if (article == null
            || article.ProjectId != input.ProjectId
            || !KnowledgeBasePublicVisibility.IsArticlePubliclyVisible(project, article, input.LanguageCode))
        {
            throw new EntityNotFoundException(typeof(KBArticle), input.ArticleId);
        }
    }

    private static string NormalizeVisitor(string? visitorId)
    {
        var value = (visitorId ?? string.Empty).Trim();
        if (value.Length == 0 || value.Length > 64)
        {
            return "anonymous:" + Guid.NewGuid().ToString("N");
        }

        foreach (var character in value)
        {
            if (!char.IsLetterOrDigit(character) && character is not ('-' or '_'))
            {
                return "anonymous:" + Guid.NewGuid().ToString("N");
            }
        }

        return value;
    }

    private KBArticleFeedbackResultDto ToResult(
        CreateKBArticleFeedbackDto input,
        StoredFeedback stored,
        bool alreadyRecorded)
    {
        return new KBArticleFeedbackResultDto
        {
            Id = stored.Id,
            TenantId = CurrentTenant.Id,
            ProjectId = input.ProjectId,
            ArticleId = input.ArticleId,
            LanguageCode = input.LanguageCode,
            Helpful = stored.Helpful,
            CreationTime = stored.CreationTime,
            AlreadyRecorded = alreadyRecorded
        };
    }

    private sealed record StoredFeedback(Guid Id, bool Helpful, DateTime CreationTime);
}
