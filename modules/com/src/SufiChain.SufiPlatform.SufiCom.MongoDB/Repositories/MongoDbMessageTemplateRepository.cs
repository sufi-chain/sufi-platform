using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Linq.Dynamic.Core;
using System.Threading;
using System.Threading.Tasks;
using MongoDB.Driver;
using MongoDB.Driver.Linq;
using SufiChain.SufiPlatform.SufiCom.MongoDB;
using SufiChain.SufiPlatform.SufiCom.Templates;
using Volo.Abp.Data;
using Volo.Abp.Domain.Repositories.MongoDB;
using Volo.Abp.MongoDB;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiCom.Repositories;

/// <summary>
/// MongoDB repository for MessageTemplate
/// Complete isolation: Host has its own templates, tenants have their own templates
/// ABP automatically filters by TenantId - no manual filtering needed
/// </summary>
public class MongoDbMessageTemplateRepository : MongoDbRepository<SufiComMongoDbContext, MessageTemplate, Guid>,
    IMessageTemplateRepository
{
    private readonly IDataFilter _dataFilter;
    
    public MongoDbMessageTemplateRepository(
        IMongoDbContextProvider<SufiComMongoDbContext> dbContextProvider,
        IDataFilter dataFilter)
        : base(dbContextProvider)
    {
        _dataFilter = dataFilter;
    }
    
    /// <summary>
    /// Find template by key and culture in current tenant context
    /// ABP automatically filters by TenantId
    /// </summary>
    public virtual async Task<MessageTemplate?> FindByKeyAsync(
        string templateKey,
        string culture,
        Guid? tenantId,
        CancellationToken cancellationToken = default)
    {
        // ABP automatically filters by current tenant - no manual TenantId filtering needed
        return await (await GetQueryableAsync(cancellationToken))
            .Where(t => t.TemplateKey == templateKey && t.Culture == culture)
            .FirstOrDefaultAsync(cancellationToken);
    }
    
    /// <summary>
    /// Get default template for current tenant
    /// ABP automatically filters by TenantId
    /// </summary>
    public virtual async Task<MessageTemplate?> GetSystemDefaultAsync(
        string templateKey,
        string culture,
        CancellationToken cancellationToken = default)
    {
        // Just get the tenant's template marked as system (default/unmodified)
        return await (await GetQueryableAsync(cancellationToken))
            .Where(t => t.TemplateKey == templateKey 
                        && t.Culture == culture 
                        && t.IsSystem == true)
            .FirstOrDefaultAsync(cancellationToken);
    }
    
    /// <summary>
    /// Get templates by channel in current tenant context
    /// ABP automatically filters by TenantId
    /// </summary>
    public virtual async Task<List<MessageTemplate>> GetByChannelAsync(
        MessageChannel channel,
        Guid? tenantId = null,
        CancellationToken cancellationToken = default)
    {
        // ABP automatically filters by current tenant
        return await (await GetQueryableAsync(cancellationToken))
            .Where(t => t.Channel == channel)
            .ToListAsync(cancellationToken);
    }
    
    /// <summary>
    /// Get template with culture fallback within current context (host or tenant)
    /// ABP automatically filters by TenantId
    /// Culture fallback: exact → parent (pt-BR → pt) → English
    /// </summary>
    public virtual async Task<MessageTemplate?> GetWithFallbackAsync(
        string templateKey,
        string culture,
        Guid? tenantId,
        CancellationToken cancellationToken = default)
    {
        // ABP automatically filters by current context (host or tenant)
        var queryable = await GetQueryableAsync(cancellationToken);
        
        // 1. Try: exact culture match
        var template = await queryable
            .Where(t => t.TemplateKey == templateKey && t.Culture == culture)
            .FirstOrDefaultAsync(cancellationToken);
        
        if (template != null) return template;
        
        // 2. Try: parent culture (pt-BR → pt)
        if (culture.Contains("-"))
        {
            var parentCulture = culture.Split('-')[0];
            template = await queryable
                .Where(t => t.TemplateKey == templateKey && t.Culture == parentCulture)
                .FirstOrDefaultAsync(cancellationToken);
            
            if (template != null) return template;
        }
        
        // 3. Try: English as final fallback
        if (culture != "en")
        {
            template = await queryable
                .Where(t => t.TemplateKey == templateKey && t.Culture == "en")
                .FirstOrDefaultAsync(cancellationToken);
            
            if (template != null) return template;
        }
        
        // Not found
        return null;
    }
    
    /// <summary>
    /// Check if template exists in current tenant context
    /// ABP automatically filters by TenantId
    /// </summary>
    public virtual async Task<bool> ExistsAsync(
        string templateKey,
        string culture,
        Guid? tenantId,
        CancellationToken cancellationToken = default)
    {
        // ABP automatically filters by current tenant
        return await (await GetQueryableAsync(cancellationToken))
            .AnyAsync(t => t.TemplateKey == templateKey && t.Culture == culture,
                cancellationToken);
    }
    
    /// <summary>
    /// Get list of templates for current context (host or tenant)
    /// ABP automatically filters by TenantId - complete isolation
    /// </summary>
    public virtual async Task<List<MessageTemplate>> GetListAsync(
        string? templateKey = null,
        string? culture = null,
        MessageChannel? channel = null,
        bool? isSystem = null,
        string? searchKeyword = null,
        CancellationToken cancellationToken = default)
    {
        // ABP automatically filters by current tenant/host - no manual filtering needed!
        var queryable = await GetQueryableAsync(cancellationToken);
        
        // Apply business filters only
        if (!string.IsNullOrWhiteSpace(templateKey))
        {
            queryable = queryable.Where(t => t.TemplateKey == templateKey);
        }
        
        if (!string.IsNullOrWhiteSpace(culture))
        {
            queryable = queryable.Where(t => t.Culture == culture);
        }
        
        if (channel.HasValue)
        {
            queryable = queryable.Where(t => t.Channel == channel.Value);
        }
        
        if (isSystem.HasValue)
        {
            queryable = queryable.Where(t => t.IsSystem == isSystem.Value);
        }
        
        if (!string.IsNullOrWhiteSpace(searchKeyword))
        {
            var keyword = searchKeyword.ToLower();
            queryable = queryable.Where(t => 
                t.TemplateKey.ToLower().Contains(keyword) || 
                (t.Content != null && t.Content.ToLower().Contains(keyword)) ||
                (t.Description != null && t.Description.ToLower().Contains(keyword)));
        }
        
        return await queryable.ToListAsync(cancellationToken);
    }

    public virtual async Task<List<string>> GetDistinctCulturesAsync(CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync(cancellationToken))
            .Select(t => t.Culture)
            .Distinct()
            .OrderBy(c => c)
            .ToListAsync(cancellationToken);
    }
}

