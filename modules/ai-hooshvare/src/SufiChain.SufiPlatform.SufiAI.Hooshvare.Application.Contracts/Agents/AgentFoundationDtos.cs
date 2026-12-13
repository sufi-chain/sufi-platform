namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;

public class AgentToolDescriptorDto
{
    public string Name { get; set; } = string.Empty;

    public McpToolEffect Effect { get; set; }

    public string? Category { get; set; }

    public bool IsPublishClass { get; set; }

    public bool RequiresPermission { get; set; }

    public string? PermissionName { get; set; }

    public bool DescriptionIsTrusted { get; set; }
}

public class AgentToolApprovalRuleDto
{
    public Guid Id { get; set; }

    public Guid? TenantId { get; set; }

    public bool IsHostMinimum { get; set; }

    public AgentToolApprovalMatchKind MatchKind { get; set; }

    public McpToolEffect? Effect { get; set; }

    public string? ToolName { get; set; }

    public string? Category { get; set; }
}

public class AgentRunStepDto
{
    public Guid Id { get; set; }

    public int Sequence { get; set; }

    public AgentRunStepKind Kind { get; set; }

    public AgentRunStepStatus Status { get; set; }

    public string? ToolName { get; set; }

    public string? Result { get; set; }

    public string? Failure { get; set; }
}

public class AgentRunArtifactDto
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Content { get; set; } = string.Empty;
}

public class AgentRunDto
{
    public Guid Id { get; set; }

    public Guid? TenantId { get; set; }

    public Guid? UserId { get; set; }

    public string Request { get; set; } = string.Empty;

    public string RoutedAgentKey { get; set; } = string.Empty;

    public AgentRunStatus Status { get; set; }

    public string? Outcome { get; set; }

    public string? PartialResult { get; set; }

    public int PromptTokens { get; set; }

    public int CompletionTokens { get; set; }

    public IReadOnlyList<AgentRunStepDto> Steps { get; set; } = Array.Empty<AgentRunStepDto>();

    public IReadOnlyList<AgentRunArtifactDto> Artifacts { get; set; } = Array.Empty<AgentRunArtifactDto>();
}

public class AgentHandoffEdgeDto
{
    public string TargetAgentKey { get; set; } = string.Empty;

    public string Reason { get; set; } = string.Empty;
}

public class ProductAgentCardDto
{
    public string Key { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public IReadOnlyList<string> Skills { get; set; } = Array.Empty<string>();

    public IReadOnlyList<string> Tags { get; set; } = Array.Empty<string>();

    public AgentAccessLevel AccessLevel { get; set; }

    public string Version { get; set; } = string.Empty;

    public IReadOnlyList<AgentHandoffEdgeDto> Handoffs { get; set; } = Array.Empty<AgentHandoffEdgeDto>();
}
