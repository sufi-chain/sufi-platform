using SufiChain.SufiPlatform.Application.Dtos;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Volo.Abp.Application.Services;

namespace SufiChain.SufiPlatform.SufiCMS.Engagement
{
    public interface IPublicEngagementAppService : IApplicationService
    {
        Task<EngagementSummaryDto> GetSummaryAsync(Guid pageId);
        Task<PublicCommentDto> AddCommentAsync(CreateCommentDto input);
        Task<ReactionSummaryDto> ReactAsync(ReactToContentDto input);
        Task<RatingSummaryDto> RateAsync(RateContentDto input);
    }

    public interface IEngagementModerationAppService : IApplicationService
    {
        Task<List<CommentDto>> GetPendingCommentsAsync();
        Task<PagedResultDto<CommentDto>> GetCommentsAsync(GetCommentsInput input);
        Task<CommentDto> ModerateCommentAsync(Guid id, ModerateCommentDto input);
        Task DeleteCommentAsync(Guid id);
    }
}
