using System.IO;
using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCom.Application.Tests.Communication;

public class ComShippedDefectGuardTests
{
    [Fact]
    public void Delivery_status_uses_message_not_found()
    {
        var source = ReadRepoFile("modules", "com", "src", "SufiChain.SufiPlatform.SufiCom.Application", "Communication", "SufiComService.cs");
        var method = source.Substring(source.IndexOf("GetDeliveryStatusAsync", StringComparison.Ordinal));
        method.ShouldContain("SufiComDomainErrorCodes.MessageNotFound");
        method.ShouldNotContain("SufiComDomainErrorCodes.TemplateNotFound");
    }

    [Fact]
    public void Email_channel_tests_do_not_return_raw_exception_text()
    {
        var email = ReadRepoFile("modules", "com", "src", "SufiChain.SufiPlatform.SufiCom.Application", "Configuration", "EmailChannelConfigurationAppService.cs");
        var ticket = ReadRepoFile("modules", "com", "src", "SufiChain.SufiPlatform.SufiCom.Application", "Configuration", "TicketEmailConfigurationAppService.cs");
        email.ShouldNotContain("Details = exception.Message");
        ticket.ShouldNotContain("Details = exception.Message");
    }

    [Fact]
    public void Cleanup_worker_reports_deleted_inbox_rows()
    {
        var source = ReadRepoFile("modules", "com", "src", "SufiChain.SufiPlatform.SufiCom.Application", "Communication", "ChannelMessageAuditCleanupWorker.cs");
        source.ShouldContain("var deletedInbox = await inboxRepository.DeleteOldAsync(cutoff);");
        source.ShouldContain("return (deletedAudits, deletedInbox);");
        source.ShouldNotContain("return (deletedAudits, 0);");
    }

    [Theory]
    [InlineData("en")]
    [InlineData("fa")]
    [InlineData("ar")]
    [InlineData("es")]
    public void Builtin_and_editor_keys_exist(string culture)
    {
        var json = ReadRepoFile("modules", "com", "src", "SufiChain.SufiPlatform.SufiCom.Domain.Shared", "Localization", "SufiCom", culture + ".json");
        json.ShouldContain("\"SufiCom:MessageNotFound\"");
        json.ShouldContain("\"TemplateBuiltin:TenantName\"");
        json.ShouldContain("\"TemplateEditor:Rewrite\"");
        json.ShouldContain("\"TemplateEditor:SaveBeforeAi\"");
        json.ShouldContain("\"EmailConnector:InvalidReplyTo\"");
        json.ShouldContain("\"DefaultTestSmsMessage\"");
        json.ShouldContain("\"DefaultTestVoiceMessage\"");
        json.ShouldContain("\"Communication:ProviderNotConfigured\"");
        json.ShouldContain("\"Communication:KavenegarApiHealthy\"");
        json.ShouldContain("\"Communication:SmsIrApiHealthy\"");
        json.ShouldContain("\"Communication:KavenegarVoiceApiHealthy\"");
        json.ShouldContain("\"TelegramAuthState:WaitCode\"");
        json.ShouldContain("\"TelegramAuthState:Ready\"");
        json.ShouldContain("\"EmailConnector:TestSubject\"");
        json.ShouldContain("\"EmailConnector:TestBody\"");
    }

    [Fact]
    public void Provider_health_checks_use_localization_keys_and_do_not_fail_plain_send_for_missing_otp()
    {
        var kavenegar = ReadRepoFile("modules", "com", "providers", "src", "SufiChain.SufiPlatform.SufiCom.Providers.Sms.Kavenegar", "KavenegarSmsChannel.cs");
        var smsIr = ReadRepoFile("modules", "com", "providers", "src", "SufiChain.SufiPlatform.SufiCom.Providers.Sms.IdehPardazan", "IdehPardazanSmsProvider.cs");
        var voice = ReadRepoFile("modules", "com", "providers", "src", "SufiChain.SufiPlatform.SufiCom.Providers.Voice.Kavenegar", "KavenegarVoiceChannel.cs");

        kavenegar.ShouldContain("Communication:ProviderNotConfigured");
        kavenegar.ShouldContain("Communication:KavenegarApiHealthy");
        kavenegar.ShouldNotContain("Kavenegar API healthy");
        kavenegar.ShouldContain("IsHealthy = true");

        smsIr.ShouldContain("Communication:ProviderNotConfigured");
        smsIr.ShouldContain("Communication:SmsIrApiHealthy");
        smsIr.ShouldNotContain("SMS.ir API healthy");
        smsIr.ShouldContain("IsHealthy = true");

        voice.ShouldContain("Communication:ProviderNotConfigured");
        voice.ShouldContain("Communication:KavenegarVoiceApiHealthy");
        voice.ShouldNotContain("Kavenegar Voice API healthy");
        voice.ShouldContain("IsHealthy = true");
        voice.ShouldNotContain("Kavenegar health check failed.");
    }

    [Fact]
    public void Sms_and_voice_test_defaults_and_template_preview_follow_culture()
    {
        var sms = ReadRepoFile("modules", "com", "src", "SufiChain.SufiPlatform.SufiCom.Blazor", "Pages", "Admin", "SmsProviderConfiguration.razor.cs");
        var voice = ReadRepoFile("modules", "com", "src", "SufiChain.SufiPlatform.SufiCom.Blazor", "Pages", "Admin", "VoiceProviderConfiguration.razor.cs");
        var preview = ReadRepoFile("modules", "com", "src", "SufiChain.SufiPlatform.SufiCom.Blazor", "Components", "Templates", "TemplatePreviewPanel.razor");
        var previewCode = ReadRepoFile("modules", "com", "src", "SufiChain.SufiPlatform.SufiCom.Blazor", "Components", "Templates", "TemplatePreviewPanel.razor.cs");
        var mailbox = ReadRepoFile("modules", "com", "src", "SufiChain.SufiPlatform.SufiCom.Blazor", "Components", "Templates", "TemplateMailboxPreview.razor");

        sms.ShouldContain("L[\"DefaultTestSmsMessage\"]");
        sms.ShouldNotContain("This is a test message from SufiCom.");
        voice.ShouldContain("L[\"DefaultTestVoiceMessage\"]");
        voice.ShouldNotContain("This is a test voice call from SufiCom.");
        preview.ShouldContain("dir=\"@PreviewDirection\"");
        preview.ShouldNotContain("dir=\"ltr\"");
        previewCode.ShouldContain("StartsWith(\"fa\"");
        previewCode.ShouldContain("ApplyPreviewDirection");
        mailbox.ShouldContain("dir=\"@PreviewDirection\"");
        mailbox.ShouldContain("HtmlPreviewDocument");
        mailbox.ShouldNotContain("dir=\"ltr\"");

        var previewCss = ReadRepoFile("modules", "com", "src", "SufiChain.SufiPlatform.SufiCom.Blazor", "Components", "Templates", "TemplatePreviewPanel.razor.css");
        previewCss.ShouldContain("direction: inherit");
        previewCss.ShouldNotContain("direction: ltr");

        var tester = ReadRepoFile("modules", "com", "channels", "src", "SufiChain.SufiPlatform.SufiCom.Channels.Email", "EmailChannelConnectionTester.cs");
        tester.ShouldContain("EmailConnector:TestSubject");
        tester.ShouldContain("EmailConnector:TestBody");
        tester.ShouldNotContain("SufiCom email connector test");
        tester.ShouldNotContain("This message confirms that the SufiCom support mailbox can send outbound email.");

        var helper = ReadRepoFile("modules", "com", "src", "SufiChain.SufiPlatform.SufiCom.Domain.Shared", "Templates", "TemplateHtmlDirectionHelper.cs");
        helper.ShouldContain("EnsureDocumentShell");
        helper.ShouldContain("dir=\"{dir}\"");
        helper.ShouldContain("StartsWith(\"fa\"");
        var previewApp = ReadRepoFile("modules", "com", "src", "SufiChain.SufiPlatform.SufiCom.Application", "Templates", "MessageTemplateAppService.cs");
        previewApp.ShouldContain("EnsureDocumentShell(renderedContent, culture)");
    }

    [Fact]
    public void System_templates_cannot_be_deleted()
    {
        var manager = ReadRepoFile("modules", "com", "src", "SufiChain.SufiPlatform.SufiCom.Domain", "Templates", "MessageTemplateManager.cs");
        var delete = manager.Substring(manager.IndexOf("DeleteTemplateAsync(MessageTemplate template)", StringComparison.Ordinal));
        delete.ShouldContain("SufiComDomainErrorCodes.SystemTemplateCannotBeModified");
        delete.ShouldContain("if (template.IsSystem)");

        var app = ReadRepoFile("modules", "com", "src", "SufiChain.SufiPlatform.SufiCom.Application", "Templates", "MessageTemplateAppService.cs");
        var reset = app.Substring(app.IndexOf("ResetToSystemDefaultAsync(string templateKey, string culture)", StringComparison.Ordinal));
        reset = reset.Substring(0, reset.IndexOf("GetAvailableCulturesAsync(string templateKey)", StringComparison.Ordinal));
        reset.ShouldContain("if (tenantTemplate.IsSystem)");
        reset.ShouldContain("return;");
    }

    [Fact]
    public void Tenant_message_logs_stay_inside_the_current_tenant()
    {
        var source = ReadRepoFile("modules", "com", "src", "SufiChain.SufiPlatform.SufiCom.Application", "Communication", "MessageLogAppService.cs");
        var list = source.Substring(source.IndexOf("GetListAsync(GetMessageLogsInput input)", StringComparison.Ordinal));
        list = list.Substring(0, list.IndexOf("GetAsync(Guid id, MessageType messageType)", StringComparison.Ordinal));
        list.ShouldContain("if (_currentTenant.Id == null)");
        list.ShouldNotContain("input.TenantId.HasValue");

        var page = ReadRepoFile("modules", "com", "src", "SufiChain.SufiPlatform.SufiCom.Blazor", "Pages", "Admin", "MessageLogs.razor.cs");
        page.ShouldContain("CurrentTenant.Id == null");
    }

    private static string ReadRepoFile(params string[] parts)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory != null)
        {
            var candidate = Path.Combine(new[] { directory.FullName }.Concat(parts).ToArray());
            if (File.Exists(candidate))
            {
                return File.ReadAllText(candidate);
            }

            directory = directory.Parent;
        }

        throw new FileNotFoundException(string.Join('/', parts));
    }
}
