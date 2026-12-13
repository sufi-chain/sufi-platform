using SufiChain.SufiPlatform.SufiForms.Etos;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EventBus.Distributed;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.CustomFields;

public class TicketCustomFieldIndexHandler :
    IDistributedEventHandler<FormRecordCreatedEto>,
    IDistributedEventHandler<FormRecordUpdatedEto>,
    ITransientDependency
{
    private readonly TicketCustomFieldWriter _writer;

    public TicketCustomFieldIndexHandler(TicketCustomFieldWriter writer)
    {
        _writer = writer;
    }

    public virtual async Task HandleEventAsync(FormRecordCreatedEto eventData)
    {
        if (!string.Equals(eventData.SourceModule, TicketingConsts.CustomFieldSourceModule, StringComparison.Ordinal))
        {
            return;
        }

        await _writer.RebuildFromRecordAsync(eventData.FormRecordId);
    }

    public virtual Task HandleEventAsync(FormRecordUpdatedEto eventData) =>
        _writer.RebuildFromRecordAsync(eventData.FormRecordId);
}
