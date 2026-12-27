using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.SufiWorks.Settings;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Permissions;
using SufiChain.SufiPlatform.SufiWorks.Ticketing;
using SufiChain.SufiPlatform.Settings;
using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.CannedResponses;

public class CannedResponseAppService : SufiApplicationService, ICannedResponseAppService
{
    public const int MaxTitleLength = 120;
    public const int MaxBodyLength = 2000;
    public const int MaxShortcutLength = 40;

    protected ISettingManager SettingManager { get; }

    public CannedResponseAppService(ISettingManager settingManager)
    {
        SettingManager = settingManager;
    }

    [Authorize(TicketingPermissions.Tickets.Default)]
    public virtual async Task<List<CannedResponseDto>> GetListAsync()
    {
        var items = await LoadAsync();
        return items
            .OrderBy(item => item.Title, StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(item => item.Id)
            .ToList();
    }

    [Authorize(TicketingPermissions.Tickets.Default)]
    public virtual async Task<CannedResponseDto> CreateAsync(CreateCannedResponseDto input)
    {
        var items = await LoadAsync();
        var created = new CannedResponseDto
        {
            Id = GuidGenerator.Create(),
            Title = NormalizeTitle(input.Title),
            Body = NormalizeBody(input.Body),
            Shortcut = NormalizeShortcut(input.Shortcut)
        };
        items.Add(created);
        await SaveAsync(items);
        return created;
    }

    [Authorize(TicketingPermissions.Tickets.Default)]
    public virtual async Task<CannedResponseDto> UpdateAsync(Guid id, UpdateCannedResponseDto input)
    {
        var items = await LoadAsync();
        var existing = items.FirstOrDefault(item => item.Id == id);
        if (existing == null)
        {
            throw new BusinessException(TicketingErrorCodes.CannedResponseNotFound);
        }

        existing.Title = NormalizeTitle(input.Title);
        existing.Body = NormalizeBody(input.Body);
        existing.Shortcut = NormalizeShortcut(input.Shortcut);
        await SaveAsync(items);
        return existing;
    }

    [Authorize(TicketingPermissions.Tickets.Default)]
    public virtual async Task DeleteAsync(Guid id)
    {
        var items = await LoadAsync();
        var removed = items.RemoveAll(item => item.Id == id);
        if (removed == 0)
        {
            throw new BusinessException(TicketingErrorCodes.CannedResponseNotFound);
        }

        await SaveAsync(items);
    }

    protected virtual async Task<List<CannedResponseDto>> LoadAsync()
    {
        var chunks = new string[HelpDeskSettings.TicketingCannedResponsesChunkCount];
        for (var index = 0; index < chunks.Length; index++)
        {
            chunks[index] = await SettingManager.GetOrNullForCurrentTenantAsync(
                HelpDeskSettings.TicketingCannedResponsesChunk(index),
                fallback: false) ?? string.Empty;
        }

        try
        {
            return CannedResponseCatalog.Deserialize(CannedResponseCatalog.Join(chunks));
        }
        catch (JsonException)
        {
            throw new BusinessException(TicketingErrorCodes.CannedResponseCatalogInvalid);
        }
    }

    protected virtual async Task SaveAsync(List<CannedResponseDto> items)
    {
        string[] chunks;
        try
        {
            chunks = CannedResponseCatalog.Split(CannedResponseCatalog.Serialize(items));
        }
        catch (CannedResponseCatalogTooLargeException)
        {
            throw new BusinessException(TicketingErrorCodes.CannedResponseCatalogTooLarge);
        }

        for (var index = 0; index < chunks.Length; index++)
        {
            await SettingManager.SetForCurrentTenantAsync(
                HelpDeskSettings.TicketingCannedResponsesChunk(index),
                chunks[index]);
        }
    }

    private static string NormalizeTitle(string? title)
    {
        var value = title?.Trim() ?? string.Empty;
        if (value.Length == 0)
        {
            throw new BusinessException(TicketingErrorCodes.CannedResponseTitleRequired);
        }

        if (value.Length > MaxTitleLength)
        {
            throw new BusinessException(TicketingErrorCodes.CannedResponseFieldTooLong);
        }

        return value;
    }

    private static string NormalizeBody(string? body)
    {
        var value = body?.Trim() ?? string.Empty;
        if (value.Length == 0)
        {
            throw new BusinessException(TicketingErrorCodes.CannedResponseBodyRequired);
        }

        if (value.Length > MaxBodyLength)
        {
            throw new BusinessException(TicketingErrorCodes.CannedResponseFieldTooLong);
        }

        return value;
    }

    private static string? NormalizeShortcut(string? shortcut)
    {
        var value = shortcut?.Trim();
        if (string.IsNullOrEmpty(value))
        {
            return null;
        }

        if (value.Length > MaxShortcutLength)
        {
            throw new BusinessException(TicketingErrorCodes.CannedResponseFieldTooLong);
        }

        return value;
    }
}
