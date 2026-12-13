namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Boards;

/// <summary>
/// Custom card fields for a project. Issue-type fields (SufiForms) register another implementation.
/// Values are display text. The board does not join the forms database.
/// </summary>
public interface ITicketCardCustomFieldSource
{
    Task<IReadOnlyList<TicketCardCustomFieldDefinitionDto>> GetDefinitionsAsync(Guid projectId, CancellationToken cancellationToken = default);

    Task<IReadOnlyDictionary<Guid, IReadOnlyDictionary<string, string?>>> GetValuesAsync(
        Guid projectId,
        IReadOnlyCollection<Guid> ticketIds,
        IReadOnlyCollection<string> fieldKeys,
        CancellationToken cancellationToken = default);
}
