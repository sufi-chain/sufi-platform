using SufiChain.SufiPlatform.Application.Dtos;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Threading.Tasks;
using Volo.Abp.Application.Services;

namespace SufiChain.SufiPlatform.SufiCMS.Webhooks
{
    public class CmsWebhookSubscriptionDto : FullAuditedEntityDto<Guid>
    {
        public string Name { get; set; } = string.Empty;
        public string Url { get; set; } = string.Empty;
        public List<string> Events { get; set; } = new List<string>();
        public bool IsActive { get; set; }
        public string? LastStatus { get; set; }
        public DateTime? LastDeliveredAt { get; set; }
        public int FailureCount { get; set; }
    }

    public class CreateUpdateCmsWebhookDto
    {
        [Required]
        [StringLength(CMSConsts.MaxNameLength)]
        public string Name { get; set; } = string.Empty;

        [Required]
        [StringLength(CMSConsts.MaxUrlLength)]
        public string Url { get; set; } = string.Empty;

        public List<string> Events { get; set; } = new List<string>();

        public bool IsActive { get; set; } = true;
    }

    /// <summary>Returned once on create or secret rotation; the secret is never readable afterwards.</summary>
    public class CmsWebhookSecretDto
    {
        public Guid SubscriptionId { get; set; }
        public string Secret { get; set; } = string.Empty;
    }

    public class CmsWebhookDeliveryDto : EntityDto<Guid>
    {
        public string Event { get; set; } = string.Empty;
        public int Attempt { get; set; }
        public int? StatusCode { get; set; }
        public bool Succeeded { get; set; }
        public string? Error { get; set; }
        public long DurationMs { get; set; }
        public DateTime CreationTime { get; set; }
    }

    public interface ICmsWebhookAppService : IApplicationService
    {
        Task<List<CmsWebhookSubscriptionDto>> GetListAsync();
        Task<CmsWebhookSecretDto> CreateAsync(CreateUpdateCmsWebhookDto input);
        Task<CmsWebhookSubscriptionDto> UpdateAsync(Guid id, CreateUpdateCmsWebhookDto input);
        Task DeleteAsync(Guid id);
        Task<CmsWebhookSecretDto> RotateSecretAsync(Guid id);
        Task<List<CmsWebhookDeliveryDto>> GetDeliveriesAsync(Guid id);
        Task SendTestAsync(Guid id);
    }
}
