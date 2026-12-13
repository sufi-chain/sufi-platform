using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiCom.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiCom.Templates;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace SufiChain.SufiPlatform.SufiCom.Repositories;

/// <summary>
/// EF Core repository for MessageTemplate.
/// </summary>
public class EfCoreMessageTemplateRepository
    : EfCoreRepository<ISufiComDbContext, MessageTemplate, Guid>, IMessageTemplateRepository
{
    public EfCoreMessageTemplateRepository(
        IDbContextProvider<ISufiComDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<MessageTemplate?> FindByKeyAsync(
        string templateKey,
        string culture,
        Guid? tenantId,
        CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .Where(t => t.TemplateKey == templateKey && t.Culture == culture)
            .FirstOrDefaultAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<MessageTemplate?> GetSystemDefaultAsync(
        string templateKey,
        string culture,
        CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .Where(t => t.TemplateKey == templateKey
                        && t.Culture == culture
                        && t.IsSystem)
            .FirstOrDefaultAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<MessageTemplate>> GetByChannelAsync(
        MessageChannel channel,
        Guid? tenantId = null,
        CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .Where(t => t.Channel == channel)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<MessageTemplate?> GetWithFallbackAsync(
        string templateKey,
        string culture,
        Guid? tenantId,
        CancellationToken cancellationToken = default)
    {
        var queryable = await GetQueryableAsync();

        var template = await queryable
            .Where(t => t.TemplateKey == templateKey && t.Culture == culture)
            .FirstOrDefaultAsync(GetCancellationToken(cancellationToken));

        if (template != null)
        {
            return template;
        }

        if (culture.Contains('-'))
        {
            var parentCulture = culture.Split('-')[0];
            template = await queryable
                .Where(t => t.TemplateKey == templateKey && t.Culture == parentCulture)
                .FirstOrDefaultAsync(GetCancellationToken(cancellationToken));

            if (template != null)
            {
                return template;
            }
        }

        if (culture != "en")
        {
            template = await queryable
                .Where(t => t.TemplateKey == templateKey && t.Culture == "en")
                .FirstOrDefaultAsync(GetCancellationToken(cancellationToken));
        }

        return template;
    }

    public virtual async Task<bool> ExistsAsync(
        string templateKey,
        string culture,
        Guid? tenantId,
        CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .AnyAsync(t => t.TemplateKey == templateKey && t.Culture == culture,
                GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<MessageTemplate>> GetListAsync(
        string? templateKey = null,
        string? culture = null,
        MessageChannel? channel = null,
        bool? isSystem = null,
        string? searchKeyword = null,
        CancellationToken cancellationToken = default)
    {
        var queryable = await GetQueryableAsync();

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

        return await queryable.ToListAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<string>> GetDistinctCulturesAsync(CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .Select(t => t.Culture)
            .Distinct()
            .OrderBy(c => c)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }
}
