using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Application.Services;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;

public class AgentMemoryFactDto
{
    public Guid Id { get; set; }

    public string Key { get; set; } = string.Empty;

    public string Value { get; set; } = string.Empty;

    public string Provenance { get; set; } = string.Empty;

    public double Confidence { get; set; }

    public DateTime? ExpiresAt { get; set; }
}

public class AgentMemoryHitDto
{
    public Guid Id { get; set; }

    public string Tier { get; set; } = string.Empty;

    public string? Key { get; set; }

    public string Text { get; set; } = string.Empty;

    public double Confidence { get; set; }
}

public class RecordAgentMemoryFactInput
{
    public string SubjectKind { get; set; } = AgentMemorySubjectKinds.User;

    public string SubjectId { get; set; } = string.Empty;

    public string Key { get; set; } = string.Empty;

    public string Value { get; set; } = string.Empty;

    public string Provenance { get; set; } = string.Empty;

    public double Confidence { get; set; } = 1;

    public DateTime? ExpiresAt { get; set; }
}

public class RecordAgentEpisodeInput
{
    public string SubjectKind { get; set; } = AgentMemorySubjectKinds.User;

    public string SubjectId { get; set; } = string.Empty;

    public string SourceKind { get; set; } = "chat";

    public string SourceId { get; set; } = string.Empty;

    public string Excerpt { get; set; } = string.Empty;
}

public class AgentRunMemoryInput
{
    public Guid RunId { get; set; }

    public string SubjectKind { get; set; } = AgentMemorySubjectKinds.User;

    public string SubjectId { get; set; } = string.Empty;

    public string Key { get; set; } = string.Empty;

    public string Value { get; set; } = string.Empty;
}

public class EraseAgentMemoryInput
{
    public string SubjectKind { get; set; } = AgentMemorySubjectKinds.User;

    public string SubjectId { get; set; } = string.Empty;
}

public static class AgentMemorySubjectKinds
{
    public const string User = "user";

    public const string Contact = "contact";

    public const string Tenant = "tenant";

    public const string ChatAgent = "chat-agent";

    public static string DeskSubjectId(Guid userId, string agentKey) =>
        userId.ToString("D") + ":" + agentKey.Trim();
}

public interface IAgentMemoryAppService : IApplicationService
{
    Task<AgentMemoryFactDto> RecordFactAsync(RecordAgentMemoryFactInput input, CancellationToken cancellationToken = default);

    Task UpdateFactAsync(Guid id, string value, CancellationToken cancellationToken = default);

    Task RecordEpisodeAsync(RecordAgentEpisodeInput input, CancellationToken cancellationToken = default);

    Task RememberWorkingAsync(Guid hooshvareId, Guid sessionId, string subjectKind, string subjectId, string summary, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AgentMemoryHitDto>> RetrieveAsync(string subjectKind, string subjectId, string? exactKey, CancellationToken cancellationToken = default);

    Task SetRunMemoryAsync(AgentRunMemoryInput input, CancellationToken cancellationToken = default);

    Task<string?> GetRunMemoryAsync(Guid runId, string key, CancellationToken cancellationToken = default);

    Task<int> EraseAsync(EraseAgentMemoryInput input, CancellationToken cancellationToken = default);

    Task ForgetFactAsync(Guid id, CancellationToken cancellationToken = default);
}

public class CreateAgentApprovalRuleInput
{
    public AgentToolApprovalMatchKind MatchKind { get; set; }

    public McpToolEffect? Effect { get; set; }

    public string? ToolName { get; set; }

    public string? Category { get; set; }

    public bool AsHostMinimum { get; set; }
}

public interface IAgentToolApprovalAppService : IApplicationService
{
    Task<IReadOnlyList<AgentToolApprovalRuleDto>> GetListAsync();

    Task<AgentToolApprovalRuleDto> CreateAsync(CreateAgentApprovalRuleInput input);

    Task DeleteAsync(Guid id);
}
