using System.Collections.Generic;

using System.Linq;

using System.Text.Json;

using Microsoft.Extensions.Logging;

using SufiChain.SufiPlatform.Application.Dtos;

using SufiChain.SufiPlatform.Calendar.Calendars;

using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Articles;

using SufiChain.SufiPlatform.SufiWorks.LiveChat.Sessions;

using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;

using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;



namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;



public partial class HooshvarePlaygroundAppService

{

    public virtual async Task<HooshvarePlaygroundContextValuesDto> GetContextValuesAsync(

        GetHooshvarePlaygroundContextValuesInput input)

    {

        await CheckBaseAccessAsync();

        var source = input.Source?.Trim();

        if (string.IsNullOrWhiteSpace(source))

        {

            return new HooshvarePlaygroundContextValuesDto();

        }



        try

        {

            var values = source switch

            {

                HooshvareContextCatalogSources.Tickets =>

                    await HydrateTicketAsync(input.Value),

                HooshvareContextCatalogSources.KbArticles =>

                    await HydrateArticleAsync(input.Value),

                HooshvareContextCatalogSources.KbVersions =>

                    await HydrateVersionAsync(input.ParentValue, input.Value),

                HooshvareContextCatalogSources.LiveChatSessions =>

                    await HydrateLiveChatSessionAsync(input.Value, input.ParentValue, input.PlaygroundSessionId),

                HooshvareContextCatalogSources.ChatSessions or HooshvareContextCatalogSources.PlaygroundSession =>

                    await HydrateChatSessionAsync(input.Value, input.PlaygroundSessionId),

                HooshvareContextCatalogSources.Forms =>

                    await HydrateFormAsync(input.Value),

                HooshvareContextCatalogSources.Calendars =>

                    await HydrateCalendarAsync(input.Value),

                _ => new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)

            };



            return new HooshvarePlaygroundContextValuesDto { Values = values };

        }

        catch (Exception exception)

        {

            Logger.LogWarning(

                exception,

                "Unable to hydrate playground context values. Source={Source}",

                source);

            return new HooshvarePlaygroundContextValuesDto();

        }

    }



    protected virtual async Task<List<HooshvarePlaygroundCatalogItemDto>> LoadChatSessionCatalogAsync(

        string? filter,

        Guid? playgroundSessionId)

    {

        var items = new List<HooshvarePlaygroundCatalogItemDto>();

        if (ChatSessions != null)

        {

            try

            {

                var result = await ChatSessions.GetMySessionsAsync(new GetMyChatSessionsInput

                {

                    MaxResultCount = 200

                });

                items.AddRange(result.Items.Select(session => new HooshvarePlaygroundCatalogItemDto

                {

                    Value = session.Id.ToString("D"),

                    Label = string.IsNullOrWhiteSpace(session.Title)

                        ? session.Id.ToString("D")[..8]

                        : session.Title

                }));

            }

            catch (Exception exception)

            {

                Logger.LogWarning(exception, "Unable to load chat session catalog for playground context.");

            }

        }



        return await PrependPlaygroundSessionAsync(items, playgroundSessionId, filter);

    }



    protected virtual async Task<List<HooshvarePlaygroundCatalogItemDto>> PrependPlaygroundSessionAsync(

        List<HooshvarePlaygroundCatalogItemDto> items,

        Guid? playgroundSessionId,

        string? filter)

    {

        if (!playgroundSessionId.HasValue || playgroundSessionId.Value == Guid.Empty)

        {

            return items;

        }



        var value = playgroundSessionId.Value.ToString("D");

        if (items.TrueForAll(item => !string.Equals(item.Value, value, StringComparison.OrdinalIgnoreCase)))

        {

            var label = await ResolvePlaygroundSessionLabelAsync(playgroundSessionId.Value);

            items.Insert(0, new HooshvarePlaygroundCatalogItemDto

            {

                Value = value,

                Label = label

            });

        }



        if (string.IsNullOrWhiteSpace(filter))

        {

            return items;

        }



        return items

            .Where(item =>

                item.Label.Contains(filter, StringComparison.OrdinalIgnoreCase)

                || item.Value.Contains(filter, StringComparison.OrdinalIgnoreCase))

            .ToList();

    }



    protected virtual async Task<string> ResolvePlaygroundSessionLabelAsync(Guid sessionId)

    {

        try

        {

            var session = await ChatIntegrationService.GetOwnedSessionAsync(sessionId);

            return FormatPlaygroundSessionLabel(sessionId, session.Title);

        }

        catch (Exception exception)

        {

            Logger.LogWarning(exception, "Unable to label current playground session {SessionId}.", sessionId);

            return FormatPlaygroundSessionLabel(sessionId, title: null);

        }

    }

    private string FormatPlaygroundSessionLabel(Guid sessionId, string? title)
    {
        var prefix = L["Hooshvare:CurrentPlaygroundSession"];
        return string.IsNullOrWhiteSpace(title)
            ? $"{prefix} · {sessionId.ToString("D")[..8]}"
            : $"{prefix} · {title}";
    }



    protected virtual async Task<string> ResolveCurrentDraftStampAsync(Guid articleId)

    {

        if (KbArticles == null)

        {

            return "working";

        }



        try

        {

            var article = await KbArticles.GetAsync(articleId);

            return article.LastModificationTime?.Ticks.ToString()

                ?? article.CreationTime.Ticks.ToString();

        }

        catch (Exception exception)

        {

            Logger.LogWarning(exception, "Unable to resolve current-draft stamp for article {ArticleId}.", articleId);

            return "working";

        }

    }



    protected virtual async Task<string> StitchPlaygroundContextAsync(

        string? hooshvareKey,

        Guid playgroundSessionId,

        string? metadataJson)

    {

        var fields = PlatformHooshvareContextFields.GetFields(hooshvareKey);

        if (fields.Count == 0)

        {

            return metadataJson ?? string.Empty;

        }



        if (!HasSessionContextContract(fields))

        {

            return metadataJson ?? string.Empty;

        }



        var values = new Dictionary<string, string>(

            HooshvareRequestContextMetadata.TryParseContext(metadataJson),

            StringComparer.OrdinalIgnoreCase);

        var stitched = await HydrateChatSessionAsync(null, playgroundSessionId);

        var visitorConversation = fields.Any(item =>

            string.Equals(item.Key, "sessionId", StringComparison.OrdinalIgnoreCase)

            && item.Required

            && string.Equals(item.Source, HooshvareContextCatalogSources.LiveChatSessions, StringComparison.Ordinal));



        foreach (var field in fields)

        {

            if (values.TryGetValue(field.Key, out var existing) && !string.IsNullOrWhiteSpace(existing))

            {

                continue;

            }



            if (!IsSessionStitchField(field))

            {

                continue;

            }



            if (string.Equals(field.Key, "conversation", StringComparison.OrdinalIgnoreCase)

                && visitorConversation)

            {

                values[field.Key] = JsonSerializer.Serialize(new { SessionId = playgroundSessionId.ToString("D") });

                continue;

            }



            if (stitched.TryGetValue(field.Key, out var stitchedValue)

                && !string.IsNullOrWhiteSpace(stitchedValue)

                && IsAllowedStitchedValue(field, stitchedValue))

            {

                values[field.Key] = stitchedValue;

            }

        }



        return values.Count == 0

            ? metadataJson ?? string.Empty

            : HooshvareRequestContextMetadata.Merge(metadataJson, values);

    }



    protected virtual async Task<Dictionary<string, string>> HydrateTicketAsync(string? ticketId)

    {

        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        if (Tickets == null || !Guid.TryParse(ticketId, out var parsedTicketId))

        {

            return values;

        }



        var ticket = await Tickets.GetAsync(parsedTicketId);

        values["subject"] = ticket.Subject ?? string.Empty;

        values["description"] = string.IsNullOrWhiteSpace(ticket.Description)

            ? HooshvareContextSentinels.Empty

            : ticket.Description;

        values["thread"] = BuildTicketThreadText(ticket);

        values["priority"] = ticket.Priority.ToString();

        return values;

    }



    protected virtual async Task<Dictionary<string, string>> HydrateArticleAsync(string? articleId)

    {

        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        if (KbArticles == null || !Guid.TryParse(articleId, out var parsedArticleId))

        {

            return values;

        }



        var article = await KbArticles.GetAsync(parsedArticleId);

        ApplyArticleContent(values, article.Content, article.LanguageCode);

        return values;

    }



    protected virtual async Task<Dictionary<string, string>> HydrateVersionAsync(

        string? articleId,

        string? versionId)

    {

        if (string.IsNullOrWhiteSpace(versionId)

            || versionId.StartsWith("current-draft:", StringComparison.OrdinalIgnoreCase))

        {

            return await HydrateArticleAsync(articleId);

        }



        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        if (KbVersions == null

            || !Guid.TryParse(articleId, out var parsedArticleId)

            || !Guid.TryParse(versionId, out var parsedVersionId))

        {

            return values;

        }



        var versions = await KbVersions.GetVersionsAsync(

            parsedArticleId,

            new PagedAndSortedResultRequestDto

            {

                MaxResultCount = 200

            });

        var match = versions.Items.FirstOrDefault(item => item.Id == parsedVersionId);

        if (match == null)

        {

            return await HydrateArticleAsync(articleId);

        }



        var version = await KbVersions.GetVersionAsync(parsedArticleId, match.VersionNumber);

        ApplyArticleContent(values, version.Content, version.LanguageCode);

        return values;

    }



    protected virtual async Task<Dictionary<string, string>> HydrateLiveChatSessionAsync(

        string? sessionId,

        string? projectId,

        Guid? playgroundSessionId)

    {

        var resolvedSessionId = ResolveSessionId(sessionId, playgroundSessionId);

        var values = await HydrateChatSessionAsync(resolvedSessionId, playgroundSessionId);

        values["conversation"] = JsonSerializer.Serialize(new { SessionId = resolvedSessionId });



        if (LiveChatSessions == null

            || !Guid.TryParse(resolvedSessionId, out var parsedSessionId)

            || !Guid.TryParse(projectId, out var parsedProjectId))

        {

            return values;

        }



        try

        {

            var result = await LiveChatSessions.GetListAsync(new GetLiveChatSessionsInput

            {

                ProjectId = parsedProjectId,

                MaxResultCount = 200

            });

            var match = result.Items.FirstOrDefault(item => item.ChatSessionId == parsedSessionId);

            if (match == null)

            {

                return values;

            }



            var detail = await LiveChatSessions.GetAsync(match.Id);

            AddIfPresent(values, "firstName", detail.ContactFirstName);

            AddIfPresent(values, "surname", detail.ContactSurname);

            AddIfPresent(values, "phoneNumber", detail.ContactPhoneNumber);

            AddIfPresent(

                values,

                "contactName",

                string.IsNullOrWhiteSpace(detail.VisitorDisplayName)

                    ? $"{detail.ContactFirstName} {detail.ContactSurname}".Trim()

                    : detail.VisitorDisplayName);

        }

        catch (Exception exception)

        {

            Logger.LogWarning(

                exception,

                "Unable to hydrate LiveChat identity for session {SessionId}.",

                resolvedSessionId);

        }



        return values;

    }



    protected virtual async Task<Dictionary<string, string>> HydrateChatSessionAsync(

        string? sessionId,

        Guid? playgroundSessionId)

    {

        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        var resolvedSessionId = ResolveSessionId(sessionId, playgroundSessionId);

        values["sessionId"] = resolvedSessionId;



        ChatSessionDto? session = null;

        if (Guid.TryParse(resolvedSessionId, out var parsedSessionId))

        {

            session = await TryGetOwnedOrCatalogSessionAsync(parsedSessionId);

        }



        values["conversation"] = session == null

            ? JsonSerializer.Serialize(new { SessionId = resolvedSessionId })

            : JsonSerializer.Serialize(new

            {

                session.Id,

                session.Title,

                session.Status

            });

        values["customer"] = JsonSerializer.Serialize(new

        {

            DisplayName = session?.Participants

                .Select(participant => participant.DisplayName)

                .FirstOrDefault(name => !string.IsNullOrWhiteSpace(name))

                ?? string.Empty

        });

        values["channel"] = session?.ChannelOrigin.ToString() ?? "Web";

        return values;

    }



    protected virtual async Task<Dictionary<string, string>> HydrateFormAsync(string? formKey)

    {

        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        if (Forms == null || string.IsNullOrWhiteSpace(formKey))

        {

            return values;

        }



        var form = await Forms.GetByKeyAsync(formKey);

        values["schemaVersion"] = form.SchemaVersion.ToString();

        return values;

    }



    protected virtual async Task<Dictionary<string, string>> HydrateCalendarAsync(string? calendarId)

    {

        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        if (CalendarCatalog == null)

        {

            return values;

        }



        var calendars = await CalendarCatalog.GetVisibleCalendarsAsync();

        var selected = calendars.FirstOrDefault(calendar =>

            string.Equals(calendar.Id.ToString("D"), calendarId, StringComparison.OrdinalIgnoreCase))

            ?? calendars.FirstOrDefault();

        if (selected != null)

        {

            values["calendarId"] = selected.Id.ToString("D");

        }



        if (calendars.Count > 0)

        {

            values[CalendarVisibleCatalogJson.ContextKey] = CalendarVisibleCatalogJson.Serialize(calendars);

        }



        return values;

    }



    protected virtual string ResolveSessionId(string? sessionId, Guid? playgroundSessionId)

    {

        if (!string.IsNullOrWhiteSpace(sessionId))

        {

            return sessionId.Trim();

        }



        if (playgroundSessionId.HasValue && playgroundSessionId.Value != Guid.Empty)

        {

            return playgroundSessionId.Value.ToString("D");

        }



        return string.Empty;

    }



    protected virtual async Task<ChatSessionDto?> TryGetOwnedOrCatalogSessionAsync(Guid sessionId)

    {

        try

        {

            return await ChatIntegrationService.GetOwnedSessionAsync(sessionId);

        }

        catch (Exception ownedException)

        {

            Logger.LogDebug(ownedException, "Playground session {SessionId} is not an owned chat session.", sessionId);

        }



        if (ChatSessions == null)

        {

            return null;

        }



        try

        {

            return await ChatSessions.GetAsync(sessionId);

        }

        catch (Exception catalogException)

        {

            Logger.LogWarning(catalogException, "Unable to load chat session {SessionId} for playground context.", sessionId);

            return null;

        }

    }



    private static void ApplyArticleContent(

        IDictionary<string, string> values,

        string? content,

        string? languageCode)

    {

        var body = string.IsNullOrWhiteSpace(content) ? HooshvareContextSentinels.Empty : content;

        values["body"] = body;

        values["selectedMarkdown"] = body;

        var culture = NormalizeCulture(languageCode);

        if (!string.IsNullOrWhiteSpace(culture))

        {

            values["culture"] = culture;

        }

    }



    private static string? NormalizeCulture(string? languageCode)

    {

        if (string.IsNullOrWhiteSpace(languageCode))

        {

            return null;

        }



        var trimmed = languageCode.Trim();

        if (PlatformHooshvareContextFields.PlatformCultures.Contains(trimmed, StringComparer.OrdinalIgnoreCase))

        {

            return PlatformHooshvareContextFields.PlatformCultures.First(item =>

                string.Equals(item, trimmed, StringComparison.OrdinalIgnoreCase));

        }



        var prefix = trimmed.Split('-', '_')[0];

        return PlatformHooshvareContextFields.PlatformCultures.FirstOrDefault(item =>

            string.Equals(item, prefix, StringComparison.OrdinalIgnoreCase));

    }



    private static bool HasSessionContextContract(IReadOnlyList<HooshvareContextFieldDescriptor> fields) =>

        fields.Any(item =>

            string.Equals(item.Key, "sessionId", StringComparison.OrdinalIgnoreCase)

            || string.Equals(item.Key, "conversation", StringComparison.OrdinalIgnoreCase)

            || string.Equals(item.Key, "customer", StringComparison.OrdinalIgnoreCase)

            || string.Equals(item.Source, HooshvareContextCatalogSources.LiveChatSessions, StringComparison.Ordinal)

            || string.Equals(item.Source, HooshvareContextCatalogSources.ChatSessions, StringComparison.Ordinal));



    private static bool IsSessionStitchField(HooshvareContextFieldDescriptor field) =>

        string.Equals(field.Key, "sessionId", StringComparison.OrdinalIgnoreCase)

        || string.Equals(field.Key, "conversation", StringComparison.OrdinalIgnoreCase)

        || string.Equals(field.Key, "customer", StringComparison.OrdinalIgnoreCase)

        || string.Equals(field.Key, "channel", StringComparison.OrdinalIgnoreCase);



    private static bool IsAllowedStitchedValue(HooshvareContextFieldDescriptor field, string value) =>

        field.AllowedValues is not { Count: > 0 }

        || field.AllowedValues.Contains(value, StringComparer.OrdinalIgnoreCase);



    private static string BuildTicketThreadText(TicketDto ticket)

    {

        var comments = ticket.Comments

            .OrderBy(comment => comment.CreationTime)

            .TakeLast(10)

            .ToList();

        if (comments.Count == 0)

        {

            return HooshvareContextSentinels.NoCommentsYet;

        }



        return string.Join("\n\n", comments.Select(comment => $"[{comment.SenderKind}] {comment.Body}"));

    }



    private static void AddIfPresent(IDictionary<string, string> values, string key, string? value)

    {

        if (!string.IsNullOrWhiteSpace(value))

        {

            values[key] = value.Trim();

        }

    }

}

