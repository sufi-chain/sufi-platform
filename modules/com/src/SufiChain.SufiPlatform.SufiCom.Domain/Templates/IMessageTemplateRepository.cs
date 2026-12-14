using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;

namespace SufiChain.SufiPlatform.SufiCom.Templates;

/// <summary>
/// Repository for MessageTemplate entity
/// Provides specialized queries for template resolution with fallback logic
/// </summary>
public interface IMessageTemplateRepository : IRepository<MessageTemplate, Guid>
{
    /// <summary>
    /// Find template by key, culture, and tenant
    /// Exact match only - no fallback
    /// </summary>
    Task<MessageTemplate?> FindByKeyAsync(
        string templateKey,
        string culture,
        Guid? tenantId,
        CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Get system default template (tenantId = null)
    /// </summary>
    Task<MessageTemplate?> GetSystemDefaultAsync(
        string templateKey,
        string culture,
        CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Get all templates for a specific channel
    /// Optionally filtered by tenant
    /// </summary>
    Task<List<MessageTemplate>> GetByChannelAsync(
        MessageChannel channel,
        Guid? tenantId = null,
        CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Get template with fallback logic:
    /// 1. Try: templateKey + culture + tenantId
    /// 2. Try: templateKey + parentCulture + tenantId (pt-BR → pt)
    /// 3. Try: templateKey + culture + system (null tenant)
    /// 4. Try: templateKey + "en" + system
    /// Returns null if not found
    /// </summary>
    Task<MessageTemplate?> GetWithFallbackAsync(
        string templateKey,
        string culture,
        Guid? tenantId,
        CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Check if template exists (for uniqueness validation)
    /// </summary>
    Task<bool> ExistsAsync(
        string templateKey,
        string culture,
        Guid? tenantId,
        CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Get all templates with optional filtering
    /// ABP automatically filters by current tenant - this returns both system templates and tenant templates
    /// </summary>
    Task<List<MessageTemplate>> GetListAsync(
        string? templateKey = null,
        string? culture = null,
        MessageChannel? channel = null,
        bool? isSystem = null,
        string? searchKeyword = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get distinct culture codes used by templates in the current tenant context.
    /// </summary>
    Task<List<string>> GetDistinctCulturesAsync(CancellationToken cancellationToken = default);
}

