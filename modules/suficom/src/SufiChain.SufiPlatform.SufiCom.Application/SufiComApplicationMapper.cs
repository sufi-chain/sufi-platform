using System;
using Riok.Mapperly.Abstractions;
using SufiChain.SufiPlatform.SufiCom.Communication;
using MsgType = SufiChain.SufiPlatform.SufiCom.Communication.MessageType;
using SufiChain.SufiPlatform.SufiCom.Communication.Entities;
using SufiChain.SufiPlatform.SufiCom.Templates;
using Volo.Abp.Mapperly;

namespace SufiChain.SufiPlatform.SufiCom;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
public partial class MessageTemplateVariableToDtoMapper : MapperBase<MessageTemplateVariable, TemplateVariableDto>
{
    public override partial TemplateVariableDto Map(MessageTemplateVariable source);

    public override partial void Map(MessageTemplateVariable source, TemplateVariableDto destination);
}

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
public partial class MessageTemplateToDtoMapper : MapperBase<MessageTemplate, MessageTemplateDto>
{
    [MapperIgnoreTarget(nameof(MessageTemplateDto.Variables))]
    public override partial MessageTemplateDto Map(MessageTemplate source);

    [MapperIgnoreTarget(nameof(MessageTemplateDto.Variables))]
    public override partial void Map(MessageTemplate source, MessageTemplateDto destination);

    public override void AfterMap(MessageTemplate source, MessageTemplateDto destination)
    {
        destination.Variables = source.GetVariables()
            .Select(variable => new TemplateVariableDto
            {
                Key = variable.Key,
                Description = variable.Description,
                IsRequired = variable.IsRequired,
                DefaultValue = variable.DefaultValue,
                SampleValue = variable.SampleValue
            })
            .ToList();
    }
}

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
public partial class MessageTemplateToListDtoMapper : MapperBase<MessageTemplate, MessageTemplateListDto>
{
    [MapperIgnoreTarget(nameof(MessageTemplateListDto.ContentPreview))]
    public override partial MessageTemplateListDto Map(MessageTemplate source);

    [MapperIgnoreTarget(nameof(MessageTemplateListDto.ContentPreview))]
    public override partial void Map(MessageTemplate source, MessageTemplateListDto destination);

    public override void AfterMap(MessageTemplate source, MessageTemplateListDto destination)
    {
        destination.ContentPreview = source.Content.Length > 100
            ? source.Content[..100] + "..."
            : source.Content;
    }
}

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
public partial class ChannelMessageAuditToMessageLogDtoMapper : MapperBase<ChannelMessageAudit, MessageLogDto>
{
    [MapperIgnoreTarget(nameof(MessageLogDto.MessageType))]
    [MapperIgnoreTarget(nameof(MessageLogDto.Phone))]
    [MapperIgnoreTarget(nameof(MessageLogDto.Content))]
    [MapperIgnoreTarget(nameof(MessageLogDto.State))]
    [MapperIgnoreTarget(nameof(MessageLogDto.ExtraProperties))]
    public override partial MessageLogDto Map(ChannelMessageAudit source);

    [MapperIgnoreTarget(nameof(MessageLogDto.MessageType))]
    [MapperIgnoreTarget(nameof(MessageLogDto.Phone))]
    [MapperIgnoreTarget(nameof(MessageLogDto.Content))]
    [MapperIgnoreTarget(nameof(MessageLogDto.State))]
    [MapperIgnoreTarget(nameof(MessageLogDto.ExtraProperties))]
    public override partial void Map(ChannelMessageAudit source, MessageLogDto destination);

    public override void AfterMap(ChannelMessageAudit source, MessageLogDto destination)
    {
        destination.MessageType = MapChannel(source.Channel);
        destination.Phone = source.RecipientAddress ?? string.Empty;
        destination.Content = source.RenderedContent ?? source.RenderedSubject ?? string.Empty;
        destination.State = MapState(source.State);
        destination.ProviderCode = source.ProviderCode ?? string.Empty;
        destination.RepeatCount = source.RepeatCount;
        destination.DurationSeconds = source.DurationSeconds;
        foreach (var extraProperty in source.ExtraProperties)
        {
            destination.ExtraProperties[extraProperty.Key] = extraProperty.Value;
        }
    }

    private static MsgType MapChannel(SufiChain.SufiPlatform.SufiCom.Notifications.NotificationChannels channel) => channel switch
    {
        SufiChain.SufiPlatform.SufiCom.Notifications.NotificationChannels.Sms => MsgType.Sms,
        SufiChain.SufiPlatform.SufiCom.Notifications.NotificationChannels.Voice => MsgType.Voice,
        SufiChain.SufiPlatform.SufiCom.Notifications.NotificationChannels.Email => MsgType.Email,
        SufiChain.SufiPlatform.SufiCom.Notifications.NotificationChannels.InApp => MsgType.InApp,
        _ => MsgType.Sms
    };

    private static DeliveryState MapState(ChannelMessageAuditState state) => state switch
    {
        ChannelMessageAuditState.Queued => DeliveryState.Queued,
        ChannelMessageAuditState.Rendering => DeliveryState.Sending,
        ChannelMessageAuditState.Sending => DeliveryState.Sending,
        ChannelMessageAuditState.Sent => DeliveryState.Sent,
        ChannelMessageAuditState.Delivered => DeliveryState.Delivered,
        ChannelMessageAuditState.Failed => DeliveryState.Failed,
        ChannelMessageAuditState.Skipped => DeliveryState.Failed,
        ChannelMessageAuditState.Expired => DeliveryState.Expired,
        _ => DeliveryState.Queued
    };
}
