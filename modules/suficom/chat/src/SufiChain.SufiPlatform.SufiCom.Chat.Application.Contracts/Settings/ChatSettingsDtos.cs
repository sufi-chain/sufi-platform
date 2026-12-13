namespace SufiChain.SufiPlatform.SufiCom.Chat.Settings;

public class ChatAttachmentSettingsDto
{
    public bool EnableFileAttachments { get; set; }

    public bool EnableLocationSharing { get; set; }

    public bool EnableVoiceMessages { get; set; }

    public bool EnableOperatorGallery { get; set; }

    public int MaxFilesPerMessage { get; set; }

    public int MaxVoiceRecordingSeconds { get; set; }

    public ChatAttachmentAllowedFileTypes AllowedFileTypes { get; set; }
}

public class ChatUsageTierSettingsDto
{
    public int MaxSessionsPerUserPerDay { get; set; }

    public int MaxMessagesPerSession { get; set; }

    public int MaxAttachmentsPerSession { get; set; }

    public long MaxAttachmentBytesPerSession { get; set; }

    public LimitExceededAction LimitExceededAction { get; set; }

    public bool EnableIpGuard { get; set; }

    public int MaxSessionsPerIpPerDay { get; set; }

    public int MaxMessagesPerIpPerDay { get; set; }

    public int MaxAiSessionsPerIpPerHour { get; set; }

    public int MaxMessagesBeforeSignupRequired { get; set; }

    public int MaxAiQuestionsBeforeSignupRequired { get; set; }
}

public class ChatSettingsDto
{
    public int MaxConcurrentOpenSessions { get; set; }

    public int MaxMessagesPerTenantPerDay { get; set; }

    public ChatUsageTierSettingsDto PublicAnonymous { get; set; } = new();

    public ChatUsageTierSettingsDto PublicAuthenticated { get; set; } = new();

    public ChatUsageTierSettingsDto Internal { get; set; } = new();

    public bool AiEnabled { get; set; }

    public bool AiUsageGuardEnabled { get; set; }

    public int MaxRepliesPerSession { get; set; }

    public int MaxTokensPerSession { get; set; }

    public int MaxTokensPerTenantPerDay { get; set; }

    public int MaxAnonymousAiSessionsPerHour { get; set; }

    /// <summary>
    /// Hooshvare keys allowed as portal inbox quick-start assistants.
    /// </summary>
    public List<ChatInboxAssistantAccessRuleDto> InboxAssistantAccessRules { get; set; } = new();

    /// <summary>
    /// Public Assistant hooshvares available for inbox allowlist editing.
    /// </summary>
    public List<ChatInboxAssistantCandidateDto> AvailableInboxAssistants { get; set; } = new();

    public List<ChatRoleOptionDto> AvailableRoles { get; set; } = new();

    public int MessageRetentionDays { get; set; }

    public int ClosedSessionRetentionDays { get; set; }

    public int UsageRecordRetentionDays { get; set; }

    public bool RealtimeEnabled { get; set; }

    public ChatAttachmentSettingsDto Attachments { get; set; } = new();
}

public class ChatInboxAssistantCandidateDto
{
    public string Key { get; set; } = string.Empty;

    public string DisplayName { get; set; } = string.Empty;
}

public class ChatInboxAssistantAccessRuleDto
{
    public string Key { get; set; } = string.Empty;

    public List<Guid> RoleIds { get; set; } = new();
}

public class ChatRoleOptionDto
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public bool IsAvailable { get; set; } = true;
}

public class UpdateChatSettingsInput
{
    public ChatUsageTierSettingsDto PublicAnonymous { get; set; } = new();

    public ChatUsageTierSettingsDto PublicAuthenticated { get; set; } = new();

    public ChatUsageTierSettingsDto Internal { get; set; } = new();

    public bool AiEnabled { get; set; }

    public bool AiUsageGuardEnabled { get; set; }

    public int MaxRepliesPerSession { get; set; }

    public int MaxTokensPerSession { get; set; }

    public int MaxTokensPerTenantPerDay { get; set; }

    public int MaxAnonymousAiSessionsPerHour { get; set; }

    public List<ChatInboxAssistantAccessRuleDto> InboxAssistantAccessRules { get; set; } = new();

    public ChatAttachmentSettingsDto Attachments { get; set; } = new();
}
