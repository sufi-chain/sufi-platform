using Volo.Abp;
using Volo.Abp.Application.Services;

namespace SufiChain.SufiPlatform.SufiForms.Integration;

/// <summary>
/// Form-driven intake for another module. The caller does not trust the client:
/// every answer is checked against the published definition and its branch rules.
/// </summary>
[IntegrationService]
public interface IFormChatIntakeIntegrationService : IApplicationService
{
    Task<FormChatIntakeProgressDto> GetProgressAsync(Guid formDefinitionId, List<FormChatIntakeAnswerDto> answers);

    /// <summary>
    /// Creates the SufiForms submission for a finished walk. <paramref name="chatSessionId"/>
    /// may be empty until <see cref="LinkChatSessionAsync"/> runs.
    /// </summary>
    Task<FormChatIntakeSubmissionDto> SubmitAsync(
        Guid formDefinitionId,
        List<FormChatIntakeAnswerDto> answers,
        Guid? chatSessionId = null);

    Task LinkChatSessionAsync(Guid formRecordId, Guid chatSessionId);
}
