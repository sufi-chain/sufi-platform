using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Messages;

public class ChatMessageSessionAccessTests
{
    [Fact]
    public void Message_list_send_and_delete_require_session_access()
    {
        var source = ReadModuleFile("chat", "src", "SufiChain.SufiPlatform.SufiCom.Chat.Application", "Messages", "ChatMessageAppService.cs");

        var getList = Slice(source, "GetListAsync(GetChatMessageListInput input)", "DeleteAsync(Guid messageId)");
        getList.ShouldContain("await EnsureCanAccessSessionAsync(session);");

        var delete = Slice(source, "DeleteAsync(Guid messageId)", "ClearSessionMessagesAsync(Guid sessionId)");
        delete.ShouldContain("await MessageRepository.GetAsync(messageId);");
        delete.ShouldContain("await EnsureCanAccessSessionAsync(session);");

        var send = Slice(source, "SendAsync(SendChatMessageInput input)", "GetListAsync(GetChatMessageListInput input)");
        send.ShouldContain("if (CurrentUser.IsAuthenticated)");
        send.ShouldContain("await EnsureCanAccessSessionAsync(session);");
    }

    [Fact]
    public void Question_cards_and_uploads_require_session_access()
    {
        var cards = ReadModuleFile("chat", "src", "SufiChain.SufiPlatform.SufiCom.Chat.Application", "Messages", "ChatQuestionCardAppService.cs");
        cards.ShouldContain("await EnsureCanAccessSessionAsync(session);");

        var links = ReadModuleFile("chat", "src", "SufiChain.SufiPlatform.SufiCom.Chat.Application", "ConversationLinks", "ConversationLinkAppService.cs");
        var create = Slice(links, "CreateAsync(CreateConversationLinkInput input)", "GetBySessionAsync(Guid sessionId)");
        create.ShouldContain("await EnsureCanAccessSessionAsync(session);");
        var byEntity = Slice(links, "GetByEntityAsync(string linkedEntityType", "DeleteAsync(Guid linkId)");
        byEntity.ShouldContain("CanAccessSessionAsync(session)");
        var delete = links.Substring(links.IndexOf("DeleteAsync(Guid linkId)", StringComparison.Ordinal));
        delete.ShouldContain("await EnsureCanAccessSessionAsync(session);");

        var upload = ReadModuleFile("chat", "src", "SufiChain.SufiPlatform.SufiCom.Chat.Application", "Composer", "ChatComposerUploadAppService.cs");
        var ensureStart = upload.IndexOf("EnsureCanUploadAsync(Guid sessionId", StringComparison.Ordinal);
        ensureStart.ShouldBeGreaterThanOrEqualTo(0);
        var ensure = upload.Substring(ensureStart);
        ensure.ShouldContain("ChatPermissions.Inbox.Reply");
        ensure.ShouldNotContain("ChatPermissions.Inbox.User,");
        ensure.ShouldContain("session.CreatorId == CurrentUser.Id");
    }

    [Fact]
    public void Shared_session_access_matches_session_get()
    {
        var source = ReadModuleFile("chat", "src", "SufiChain.SufiPlatform.SufiCom.Chat.Application", "ChatAppService.cs");
        source.ShouldContain("ChatPermissions.Sessions.Default");
        source.ShouldContain("ChatPermissions.Inbox.Operator");
        source.ShouldContain("ChatParticipantRepository.IsParticipantAsync(session.Id, CurrentUser.Id)");
        source.ShouldContain("throw new AbpAuthorizationException();");
    }

    [Fact]
    public void Group_join_and_integration_title_updates_require_known_session_access()
    {
        var sessions = ReadModuleFile("chat", "src", "SufiChain.SufiPlatform.SufiCom.Chat.Application", "Sessions", "ChatSessionAppService.cs");
        var join = Slice(sessions, "JoinGroupSessionAsync(Guid sessionId)", "LeaveGroupSessionAsync(Guid sessionId)");
        join.ShouldContain("participants.Any(participant => participant.UserId == CurrentUser.Id)");
        join.ShouldContain("throw new AbpAuthorizationException();");

        var integration = ReadModuleFile("chat", "src", "SufiChain.SufiPlatform.SufiCom.Chat.Application", "Integration", "ChatIntegrationService.cs");
        var title = Slice(integration, "UpdateSessionTitleAsync(", "UpdateOwnedSessionTitleAsync(");
        title.ShouldContain("await SessionAppService.GetAsync(sessionId);");

        var cards = ReadModuleFile("chat", "src", "SufiChain.SufiPlatform.SufiCom.Chat.Application", "Messages", "ChatQuestionCardAppService.cs");
        cards.ShouldContain("CultureInfo.CurrentUICulture.TwoLetterISOLanguageName");
        cards.ShouldNotContain("? \"fa\"");
    }

    [Fact]
    public void Usage_paging_watchdog_and_transcript_export_stay_bounded_and_authorized()
    {
        var usage = ReadModuleFile("chat", "src", "SufiChain.SufiPlatform.SufiCom.Chat.Application", "AiUsage", "ChatAiUsageAppService.cs");
        usage.ShouldContain("await AsyncExecuter.CountAsync(filtered)");
        usage.ShouldNotContain("ApplyReservationFilters(queryable, input.SessionId, null, null, input.StartTime, input.EndTime).ToList()");

        var watchdog = ReadModuleFile("chat", "src", "SufiChain.SufiPlatform.SufiCom.Chat.Application", "Messages", "ChatAssistantReplyWatchdog.cs");
        watchdog.ShouldContain("HasAssistantReplyAfterAsync");
        watchdog.ShouldNotContain("maxResultCount: 50");

        var transcript = ReadModuleFile("chat", "src", "SufiChain.SufiPlatform.SufiCom.Chat.Application", "Transcripts", "ChatTranscriptExporter.cs");
        var export = Slice(transcript, "ExportAsync(Guid sessionId", "ExportAsPlainTextAsync(");
        export.IndexOf("EnsureCanAccessSessionAsync(session)", StringComparison.Ordinal)
            .ShouldBeLessThan(export.IndexOf("DistributedEventBus.PublishAsync", StringComparison.Ordinal));

        var recipients = ReadModuleFile("chat", "src", "SufiChain.SufiPlatform.SufiCom.Chat.Application", "Connectors", "ChatOperatorInboxRecipients.cs");
        recipients.ShouldContain("RoleProvider");
        recipients.ShouldContain("GetListByNormalizedRoleNameAsync");

        var bridge = ReadModuleFile("chat", "src", "SufiChain.SufiPlatform.SufiCom.Chat.Application", "Integration", "TelegramBridgeIntegrationService.cs");
        bridge.ShouldNotContain("Unknown Telegram auth state");

        var efMessages = ReadModuleFile("chat", "src", "SufiChain.SufiPlatform.SufiCom.Chat.EntityFrameworkCore", "Messages", "EfCoreSufiComChatMessageRepository.cs");
        efMessages.ShouldContain("FindFirstMatchAsync");
        var efSessions = ReadModuleFile("chat", "src", "SufiChain.SufiPlatform.SufiCom.Chat.EntityFrameworkCore", "Sessions", "EfCoreChatSessionRepository.cs");
        efSessions.ShouldContain("FindFirstMatchAsync");
        efSessions.ShouldContain("CountSessionsOwnedByUserAsync");

        var integration = ReadModuleFile("chat", "src", "SufiChain.SufiPlatform.SufiCom.Chat.Application", "Integration", "ChatIntegrationService.cs");
        var mySessions = Slice(integration, "GetMySessionsAsync(GetMyChatSessionsInput input)", "UpdateSessionTitleAsync(");
        mySessions.ShouldContain("CountSessionsOwnedByUserAsync");
        mySessions.ShouldNotContain("int.MaxValue");

        efMessages.ShouldContain("Skip(skip)");
        efMessages.ShouldContain("ids.Contains(fileId)");
    }

    [Fact]
    public void Public_create_and_send_cannot_stamp_reserved_keys_or_spoof_sender_kind()
    {
        var sessions = ReadModuleFile("chat", "src", "SufiChain.SufiPlatform.SufiCom.Chat.Application", "Sessions", "ChatSessionAppService.cs");
        var create = Slice(sessions, "CreateAsync(CreateChatSessionInput input)", "GetAsync(Guid id)");
        create.ShouldContain("ChatSessionExtraPropertyKeys.IsReserved");

        var messages = ReadModuleFile("chat", "src", "SufiChain.SufiPlatform.SufiCom.Chat.Application", "Messages", "ChatMessageAppService.cs");
        var send = Slice(messages, "SendAsync(SendChatMessageInput input)", "GetListAsync(GetChatMessageListInput input)");
        send.ShouldContain("NormalizePublicSenderKindAsync");
        send.ShouldContain("StripReservedMessageExtraProperties");
        messages.ShouldContain("ChatPermissions.Inbox.Reply");
        messages.ShouldContain("ChatMessageSenderKind.Visitor");

        var cards = ReadModuleFile("chat", "src", "SufiChain.SufiPlatform.SufiCom.Chat.Application", "Messages", "ChatQuestionCardAppService.cs");
        cards.ShouldContain("[RemoteService(false)]");

        var integration = ReadModuleFile("chat", "src", "SufiChain.SufiPlatform.SufiCom.Chat.Application", "Integration", "ChatIntegrationService.cs");
        var owned = Slice(integration, "GetOwnedMessagesAsync(GetChatMessageListInput input)", "protected virtual async Task<ChatSession> GetCurrentUserOwnedSessionAsync(");
        owned.ShouldContain("ChatPermissions.Messages.ViewInternal");
        integration.ShouldContain("ChatMessageExtraPropertyKeys.IsReserved");

        var transcript = ReadModuleFile("chat", "src", "SufiChain.SufiPlatform.SufiCom.Chat.Application", "Messages", "ChatAssistantTranscriptWriter.cs");
        transcript.ShouldContain("StripReservedMessageExtraProperties");
    }

    [Fact]
    public void Rate_limit_increments_hold_a_distributed_lock()
    {
        var source = ReadModuleFile("chat", "src", "SufiChain.SufiPlatform.SufiCom.Chat.Domain", "Usage", "ChatRateLimitCounterStore.cs");
        source.ShouldContain("IAbpDistributedLock");
        source.ShouldContain("TryAcquireAsync");
        source.ShouldContain("return long.MaxValue;");
    }

    [Fact]
    public void Admin_and_messenger_join_the_operator_session_group_for_internal_notes()
    {
        var detail = ReadModuleFile("chat", "src", "SufiChain.SufiPlatform.SufiCom.Chat.Blazor", "Pages", "Admin", "ChatSessionDetailPage.razor.cs");
        detail.ShouldContain("JoinOperatorSessionAsync");
        detail.ShouldContain("IsInternal = request.IsInternal");

        var host = ReadModuleFile("chat", "src", "SufiChain.SufiPlatform.SufiCom.Chat.Blazor", "Pages", "ChatMessengerHostBase.cs");
        host.ShouldContain("JoinOperatorSessionAsync");
        host.ShouldContain("IsInternal = request.IsInternal");
    }

    private static string Slice(string source, string start, string end)
    {
        var startIndex = source.IndexOf(start, StringComparison.Ordinal);
        startIndex.ShouldBeGreaterThanOrEqualTo(0);
        var endIndex = source.IndexOf(end, startIndex + start.Length, StringComparison.Ordinal);
        endIndex.ShouldBeGreaterThan(startIndex);
        return source.Substring(startIndex, endIndex - startIndex);
    }

    private static string ReadModuleFile(params string[] relativeParts)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory != null)
        {
            var candidate = Path.Combine(new[] { directory.FullName, "modules", "com" }.Concat(relativeParts).ToArray());
            if (File.Exists(candidate))
            {
                return File.ReadAllText(candidate);
            }

            directory = directory.Parent;
        }

        throw new FileNotFoundException(string.Join("/", relativeParts));
    }
}
