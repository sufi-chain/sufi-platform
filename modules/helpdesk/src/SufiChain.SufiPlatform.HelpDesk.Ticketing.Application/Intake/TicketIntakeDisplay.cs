using System.Text.Json;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Intake;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Intake;

public static class TicketIntakeDisplay
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public static void Copy(Ticket ticket, TicketDto dto)
    {
        dto.IntakeOrganizationUnitId = ticket.IntakeOrganizationUnitId;
        dto.IntakeFormDefinitionId = ticket.IntakeFormDefinitionId;
        dto.IntakeFormRecordId = ticket.IntakeFormRecordId;
        dto.IntakeAnswers = new List<TicketIntakeAnswerLineDto>();
        if (string.IsNullOrWhiteSpace(ticket.IntakeAnswersJson))
        {
            return;
        }

        try
        {
            var state = JsonSerializer.Deserialize<TicketIntakeStateDto>(ticket.IntakeAnswersJson, JsonOptions);
            if (state == null)
            {
                return;
            }

            dto.IntakeOrganizationUnitName = state.OrganizationUnitName;
            dto.IntakeCategoryName = state.CategoryName;
            dto.IntakeAnswers = state.Lines ?? new List<TicketIntakeAnswerLineDto>();
        }
        catch (JsonException)
        {
            dto.IntakeAnswers = new List<TicketIntakeAnswerLineDto>();
        }
    }

    public static string? Serialize(TicketIntakeStateDto state)
    {
        return JsonSerializer.Serialize(state, JsonOptions);
    }

    public static TicketIntakeStateDto Deserialize(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return new TicketIntakeStateDto();
        }

        try
        {
            return JsonSerializer.Deserialize<TicketIntakeStateDto>(json, JsonOptions) ?? new TicketIntakeStateDto();
        }
        catch (JsonException)
        {
            return new TicketIntakeStateDto();
        }
    }
}
