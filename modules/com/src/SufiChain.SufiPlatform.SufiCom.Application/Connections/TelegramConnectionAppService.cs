using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.SufiCom.BusinessChannels;
using SufiChain.SufiPlatform.SufiCom.Connections;
using SufiChain.SufiPlatform.SufiCom.Features;
using SufiChain.SufiPlatform.SufiCom.Localization;
using SufiChain.SufiPlatform.Features;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using SufiChain.SufiPlatform.SufiCom.Permissions;

namespace SufiChain.SufiPlatform.SufiCom.Application.Connections;

/// <summary>
/// Manages tenant Telegram user-account connections. Forwards every auth-flow step to the
/// ForeignHost through <see cref="ITelegramForeignGateway"/> and keeps the Iran-side
/// <see cref="TelegramConnection"/> aggregate in sync.
/// </summary>
[RequiresFeature(SufiComFeatures.Names.Enable, SufiComFeatures.Names.TelegramChannel)]
[Authorize(SufiComPermissions.Admin.TelegramConnections.Default)]
public class TelegramConnectionAppService : SufiApplicationService, ITelegramConnectionAppService
{
    protected ITelegramConnectionRepository Repository { get; }
    protected TelegramConnectionManager Manager { get; }
    protected ITelegramForeignGateway Gateway { get; }
    protected IRepository<ChannelConnector, Guid> Connectors { get; }

    public TelegramConnectionAppService(
        ITelegramConnectionRepository repository,
        TelegramConnectionManager manager,
        ITelegramForeignGateway gateway,
        IRepository<ChannelConnector, Guid> connectors)
    {
        Repository = repository;
        Manager = manager;
        Gateway = gateway;
        Connectors = connectors;
        LocalizationResource = typeof(SufiComResource);
    }

    public virtual async Task<List<TelegramConnectionDto>> GetListAsync()
    {
        var connections = await Repository.GetListByTenantAsync(CurrentTenant.Id);
        return connections.Select(Map).OrderByDescending(x => x.CreationTime).ToList();
    }

    [Authorize(SufiComPermissions.Admin.TelegramConnections.View)]
    public virtual async Task<TelegramConnectionDto> GetAsync(Guid id)
    {
        var connection = await GetConnectionAsync(id);
        return Map(connection);
    }

    [Authorize(SufiComPermissions.Admin.TelegramConnections.Manage)]
    public virtual async Task<TelegramConnectionDto> CreateAsync(CreateTelegramConnectionInput input)
    {
        await EnsureUniqueNameAndPhoneAsync(input.DisplayName, input.PhoneNumber);

        var connection = await Manager.CreateAsync(
            input.PhoneNumber,
            input.DisplayName,
            input.RoleLabel,
            input.IsEnabled,
            input.IsDefaultOutbound);

        await Repository.InsertAsync(connection, autoSave: true);
        return Map(connection);
    }

    [Authorize(SufiComPermissions.Admin.TelegramConnections.Manage)]
    public virtual async Task<TelegramConnectionDto> UpdateAsync(Guid id, UpdateTelegramConnectionInput input)
    {
        var connection = await GetConnectionAsync(id);
        connection.Relabel(input.DisplayName, input.RoleLabel);
        connection.SetEnabled(input.IsEnabled);
        await Repository.UpdateAsync(connection, autoSave: true);
        return Map(connection);
    }

    [Authorize(SufiComPermissions.Admin.TelegramConnections.Manage)]
    public virtual async Task DeleteAsync(Guid id)
    {
        var connection = await GetConnectionAsync(id);

        if (connection.AuthState != TelegramAuthState.Disconnected)
        {
            try
            {
                await Gateway.DisconnectAsync(new DisconnectTelegramRequest { ConnectionId = id });
            }
            catch
            {
                // Best-effort: ensure the row is removed even if the foreign edge is unreachable.
            }
        }

        var key = id.ToString("D");
        var bindings = await Connectors.GetListAsync(connector =>
            connector.ConnectorType == ChannelConnectorType.TelegramUser && connector.ExternalAccountKey == key);
        foreach (var binding in bindings)
        {
            await Connectors.DeleteAsync(binding);
        }

        await Repository.DeleteAsync(id);
    }

    [Authorize(SufiComPermissions.Admin.TelegramConnections.Connect)]
    public virtual async Task<TelegramConnectionDto> PrepareConnectionAsync(Guid id)
    {
        var connection = await GetConnectionAsync(id);

        TelegramGatewayResult result;
        try
        {
            result = await Gateway.PrepareConnectionAsync(new PrepareTelegramConnectionRequest
            {
                ConnectionId = connection.Id,
                TenantId = connection.TenantId,
                PhoneNumber = connection.PhoneNumber
            });
        }
        catch (Exception ex) when (ex is not BusinessException)
        {
            throw new BusinessException(SufiComDomainErrorCodes.TelegramGatewayUnavailable)
                .WithData("Reason", ex.Message);
        }

        EnsureGatewaySucceeded(result);

        connection.PrepareForAuth(result.ForeignSessionKey ?? connection.ForeignSessionKey ?? connection.Id.ToString("N"));

        // Immediately submit the phone (the prepare step on the foreign edge already has the number).
        var phoneResult = await Gateway.SubmitPhoneAsync(new PrepareTelegramConnectionRequest
        {
            ConnectionId = connection.Id,
            TenantId = connection.TenantId,
            PhoneNumber = connection.PhoneNumber
        });

        if (phoneResult.Succeeded)
        {
            connection.MarkWaitCode();
        }
        else
        {
            ApplyFailure(connection, phoneResult);
        }

        await Repository.UpdateAsync(connection, autoSave: true);
        return Map(connection);
    }

    [Authorize(SufiComPermissions.Admin.TelegramConnections.Connect)]
    public virtual async Task<TelegramConnectionDto> SubmitCodeAsync(Guid id, SubmitTelegramCodeInput input)
    {
        var connection = await GetConnectionAsync(id);

        var result = await Gateway.SubmitCodeAsync(new SubmitTelegramCodeRequest
        {
            ConnectionId = connection.Id,
            Code = input.Code
        });

        if (result.Succeeded && result.AuthState == TelegramAuthState.Ready)
        {
            connection.MarkReady();
        }
        else if (result.Succeeded && result.AuthState == TelegramAuthState.WaitPassword)
        {
            connection.MarkWaitPassword();
        }
        else
        {
            ApplyFailure(connection, result);
        }

        await Repository.UpdateAsync(connection, autoSave: true);
        return Map(connection);
    }

    [Authorize(SufiComPermissions.Admin.TelegramConnections.Connect)]
    public virtual async Task<TelegramConnectionDto> SubmitPasswordAsync(Guid id, SubmitTelegramPasswordInput input)
    {
        var connection = await GetConnectionAsync(id);

        var result = await Gateway.SubmitPasswordAsync(new SubmitTelegramPasswordRequest
        {
            ConnectionId = connection.Id,
            Password = input.Password
        });

        if (result.Succeeded)
        {
            connection.MarkReady();
        }
        else
        {
            ApplyFailure(connection, result);
        }

        await Repository.UpdateAsync(connection, autoSave: true);
        return Map(connection);
    }

    [Authorize(SufiComPermissions.Admin.TelegramConnections.Disconnect)]
    public virtual async Task<TelegramConnectionDto> DisconnectAsync(Guid id)
    {
        var connection = await GetConnectionAsync(id);

        var result = await Gateway.DisconnectAsync(new DisconnectTelegramRequest { ConnectionId = connection.Id });
        connection.MarkDisconnected();
        if (result.SessionWiped)
        {
            connection.RecordSessionWipe();
        }
        await Repository.UpdateAsync(connection, autoSave: true);
        return Map(connection);
    }

    [Authorize(SufiComPermissions.Admin.TelegramConnections.Manage)]
    public virtual async Task<TelegramConnectionDto> ClearSpamRestrictionAsync(Guid id)
    {
        var connection = await GetConnectionAsync(id);
        connection.ClearSpamRestriction();
        await Repository.UpdateAsync(connection, autoSave: true);
        return Map(connection);
    }

    [Authorize(SufiComPermissions.Admin.TelegramConnections.Manage)]
    public virtual async Task<TelegramConnectionDto> SetDefaultOutboundAsync(Guid id, SetTelegramDefaultOutboundInput input)
    {
        var connection = await GetConnectionAsync(id);

        if (input.IsDefaultOutbound)
        {
            await Manager.SetDefaultOutboundAsync(connection);
        }
        else
        {
            connection.SetDefaultOutbound(false);
        }

        await Repository.UpdateAsync(connection, autoSave: true);
        return Map(connection);
    }

    [Authorize(SufiComPermissions.Admin.TelegramConnections.Manage)]
    public virtual async Task<TelegramConnectionDto> SetEnabledAsync(Guid id, bool isEnabled)
    {
        var connection = await GetConnectionAsync(id);
        connection.SetEnabled(isEnabled);
        await Repository.UpdateAsync(connection, autoSave: true);
        return Map(connection);
    }

    protected virtual async Task EnsureUniqueNameAndPhoneAsync(string displayName, string phoneNumber)
    {
        var name = (displayName ?? string.Empty).Trim();
        var phone = (phoneNumber ?? string.Empty).Trim();
        var existing = await Repository.GetListByTenantAsync(CurrentTenant.Id);
        if (existing.Any(x =>
                string.Equals(x.DisplayName.Trim(), name, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(x.PhoneNumber.Trim(), phone, StringComparison.OrdinalIgnoreCase)))
        {
            throw new BusinessException(SufiComDomainErrorCodes.TelegramConnectionDuplicate)
                .WithData("DisplayName", name)
                .WithData("PhoneNumber", phone);
        }
    }

    protected virtual async Task<TelegramConnection> GetConnectionAsync(Guid id)
    {
        var connection = await Repository.FindAsync(id);
        if (connection == null)
        {
            throw new BusinessException(SufiComDomainErrorCodes.TelegramConnectionNotFound)
                .WithData("ConnectionId", id);
        }

        return connection;
    }

    protected virtual void EnsureGatewaySucceeded(TelegramGatewayResult result)
    {
        if (!result.Succeeded)
        {
            throw new BusinessException(SufiComDomainErrorCodes.TelegramGatewayUnavailable)
                .WithData("Reason", result.FailureReason ?? L["SufiCom:TelegramGatewayUnavailable"].Value);
        }
    }

    protected virtual void ApplyFailure(TelegramConnection connection, TelegramGatewayResult result)
    {
        connection.MarkError(result.ErrorCode, result.FloodWaitUntil, result.SpamRestricted);
    }

    protected virtual TelegramConnectionDto Map(TelegramConnection connection)
    {
        return new TelegramConnectionDto
        {
            Id = connection.Id,
            TenantId = connection.TenantId,
            PhoneNumber = connection.PhoneNumber,
            DisplayName = connection.DisplayName,
            RoleLabel = connection.RoleLabel,
            IsEnabled = connection.IsEnabled,
            IsDefaultOutbound = connection.IsDefaultOutbound,
            AuthState = connection.AuthState,
            FloodWaitUntil = connection.FloodWaitUntil,
            SpamRestricted = connection.SpamRestricted,
            ForeignSessionKey = connection.ForeignSessionKey,
            LastHealthAt = connection.LastHealthAt,
            LastErrorCode = connection.LastErrorCode,
            LastWipedAt = connection.LastWipedAt,
            CreationTime = connection.CreationTime
        };
    }
}
