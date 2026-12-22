using System.Text.Json;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;

/// <summary>
/// One Chat Agent turn. The directory (#314) chooses the product agent and hooshvare.
/// The tool gate (#312) pauses publish-class calls. Confirmation is once per chat session.
/// </summary>
public static class ChatAgentTurnPlanner
{
    public const string CmsEnableFeature = "SufiCMS.Enable";

    public const string CmsHooshvareFeature = "SufiCMS.Hooshvare";

    public const string DraftToolName = "cms.save_page_draft";

    public const string PublishToolName = "cms.publish_page";

    public const string LandingSurface = "landing";

    public const string ChatSurface = "chat";

    public static ChatAgentTurnPlan Plan(ChatAgentTurnRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var culture = string.IsNullOrWhiteSpace(request.Culture) ? "fa" : request.Culture.Trim();
        var text = request.Text ?? string.Empty;
        var rules = request.ApprovalRules ?? AgentToolApprovalList.WithHostMinimum();

        if (IsBanner(text))
        {
            return PlanBanner(request, culture, text, rules);
        }

        if (!string.IsNullOrWhiteSpace(request.RequestedHooshvareKey))
        {
            return PlanRequested(request, culture, rules);
        }

        return Direct(request, culture);
    }

    private static ChatAgentTurnPlan PlanBanner(
        ChatAgentTurnRequest request,
        string culture,
        string text,
        AgentToolApprovalList rules)
    {
        if (!request.CmsProductEnabled)
        {
            return Miss(culture, ChatAgentMissReason.CmsFeatureOff);
        }

        var siteBuilder = OwnedBy(request, ProductAgentKeys.Cms)
            .FirstOrDefault(item => item.Key == PlatformHooshvareKeys.CMSSiteBuilder);
        if (siteBuilder == null)
        {
            var known = request.Hooshvares.Any(item => item.Key == PlatformHooshvareKeys.CMSSiteBuilder);
            return Miss(culture, known ? ChatAgentMissReason.CmsFeatureOff : ChatAgentMissReason.NoMatchingHooshvare);
        }

        if (!string.IsNullOrWhiteSpace(request.RequestedHooshvareKey)
            && !string.Equals(request.RequestedHooshvareKey, siteBuilder.Key, StringComparison.Ordinal)
            && !Owns(request, ProductAgentKeys.Cms, request.RequestedHooshvareKey))
        {
            return Refuse(culture, request.RequestedHooshvareKey);
        }

        if (!request.ConfirmedHooshvareKeys.Contains(siteBuilder.Key))
        {
            return Confirm(culture, ProductAgentKeys.Cms, siteBuilder.Key);
        }

        var publish = IsPublish(text);
        if (publish && !request.PublishApproved)
        {
            return AwaitApproval(culture, ProductAgentKeys.Cms, siteBuilder.Key, request.PageId);
        }

        return Execute(culture, ProductAgentKeys.Cms, siteBuilder.Key, request.PageId, publish, rules);
    }

    private static ChatAgentTurnPlan PlanRequested(
        ChatAgentTurnRequest request,
        string culture,
        AgentToolApprovalList rules)
    {
        var key = request.RequestedHooshvareKey!;
        var hooshvare = request.Hooshvares.FirstOrDefault(item =>
            string.Equals(item.Key, key, StringComparison.Ordinal));
        if (hooshvare == null)
        {
            return Miss(culture, ChatAgentMissReason.NoMatchingHooshvare);
        }

        var owners = ProductAgentDirectory.Owners(hooshvare, request.Additions);
        if (owners.Count == 0)
        {
            return Refuse(culture, key);
        }

        var routed = string.IsNullOrWhiteSpace(request.RoutedAgentKey)
            ? owners[0].Key
            : request.RoutedAgentKey;
        if (!owners.Any(owner => string.Equals(owner.Key, routed, StringComparison.Ordinal))
            || !Owns(request, routed, key))
        {
            return Refuse(culture, key);
        }

        if (!request.ConfirmedHooshvareKeys.Contains(key))
        {
            return Confirm(culture, routed, key);
        }

        return Execute(culture, routed, key, request.PageId, publish: false, rules);
    }

    private static ChatAgentTurnPlan Direct(ChatAgentTurnRequest request, string culture)
    {
        var home = request.Hooshvares.FirstOrDefault(item => item.Key == PlatformHooshvareKeys.ChatHomeAgent);
        if (home == null || !home.IsEnabled)
        {
            return Miss(culture, ChatAgentMissReason.NoMatchingHooshvare);
        }

        return new ChatAgentTurnPlan
        {
            Kind = ChatAgentTurnKind.Direct,
            ProductAgentKey = ProductAgentKeys.Chat,
            HooshvareKey = home.Key,
            CallsRuntime = true,
            MetadataJson = Metadata(request.PageId, culture, ChatSurface),
            Message = null
        };
    }

    private static ChatAgentTurnPlan Confirm(string culture, string agentKey, string hooshvareKey)
    {
        var name = DisplayName(hooshvareKey, culture);
        return new ChatAgentTurnPlan
        {
            Kind = ChatAgentTurnKind.Confirm,
            ProductAgentKey = agentKey,
            HooshvareKey = hooshvareKey,
            Question = new ChatAgentQuestionSpec
            {
                Kind = ChatAgentQuestionKind.YesNo,
                Prompt = ConfirmPrompt(culture, name),
                CorrelationKey = ChatAgentSessionKeys.Confirm(hooshvareKey)
            }
        };
    }

    private static ChatAgentTurnPlan AwaitApproval(string culture, string agentKey, string hooshvareKey, string? pageId)
    {
        return new ChatAgentTurnPlan
        {
            Kind = ChatAgentTurnKind.AwaitApproval,
            ProductAgentKey = agentKey,
            HooshvareKey = hooshvareKey,
            PublishRequested = true,
            MetadataJson = Metadata(pageId, culture, LandingSurface),
            Question = new ChatAgentQuestionSpec
            {
                Kind = ChatAgentQuestionKind.YesNo,
                Prompt = PublishPrompt(culture),
                CorrelationKey = ChatAgentSessionKeys.Approve(PublishToolName)
            }
        };
    }

    private static ChatAgentTurnPlan Execute(
        string culture,
        string agentKey,
        string hooshvareKey,
        string? pageId,
        bool publish,
        AgentToolApprovalList rules)
    {
        var tool = publish
            ? new AgentToolModel
            {
                Name = PublishToolName,
                Effect = McpToolEffect.Write,
                Category = AgentToolApprovalCategories.Publish
            }
            : McpToolClassification.Describe(DraftToolName, readOnly: false);
        var decision = AgentToolGate.Evaluate(
            AgentToolGate.AccessFor(HooshvareKind.Agent, AgentAccessLevel.Full),
            tool,
            rules,
            callerPermissions: new HashSet<string>(StringComparer.Ordinal),
            distinctToolCallsThisTurn: new HashSet<string>(StringComparer.Ordinal),
            maxDistinctToolCalls: null,
            approved: publish);
        if (!decision.Execute)
        {
            return AwaitApproval(culture, agentKey, hooshvareKey, pageId);
        }

        return new ChatAgentTurnPlan
        {
            Kind = ChatAgentTurnKind.Execute,
            ProductAgentKey = agentKey,
            HooshvareKey = hooshvareKey,
            CallsRuntime = true,
            PublishRequested = publish,
            ToolName = tool.Name,
            MetadataJson = Metadata(pageId, culture, LandingSurface)
        };
    }

    private static IReadOnlyList<AgentCatalogHooshvare> OwnedBy(ChatAgentTurnRequest request, string agentKey)
    {
        var catalog = ProductAgentDirectory.Query(ToCatalog(request));
        return catalog.HooshvaresByAgent.TryGetValue(agentKey, out var owned)
            ? owned
            : Array.Empty<AgentCatalogHooshvare>();
    }

    private static bool Owns(ChatAgentTurnRequest request, string agentKey, string hooshvareKey)
    {
        return OwnedBy(request, agentKey).Any(item => item.Key == hooshvareKey);
    }

    private static AgentCatalogRequest ToCatalog(ChatAgentTurnRequest request)
    {
        return new AgentCatalogRequest
        {
            EnabledFeatures = request.EnabledFeatures,
            Permissions = request.Permissions,
            Hooshvares = request.Hooshvares,
            Additions = request.Additions
        };
    }

    private static ChatAgentTurnPlan Miss(string culture, string reason)
    {
        var message = reason == ChatAgentMissReason.CmsFeatureOff
            ? CmsFeatureOffMessage(culture)
            : NoMatchingHooshvareMessage(culture);
        return new ChatAgentTurnPlan
        {
            Kind = ChatAgentTurnKind.Miss,
            MissReason = reason,
            Message = message
        };
    }

    private static ChatAgentTurnPlan Refuse(string culture, string hooshvareKey)
    {
        return new ChatAgentTurnPlan
        {
            Kind = ChatAgentTurnKind.Refused,
            HooshvareKey = hooshvareKey,
            MissReason = ChatAgentMissReason.NotOnAllowlist,
            Message = NotOnAllowlistMessage(culture)
        };
    }

    public static string Metadata(string? pageId, string culture, string surface)
    {
        return JsonSerializer.Serialize(new Dictionary<string, string?>
        {
            ["pageId"] = pageId,
            ["culture"] = culture,
            ["surface"] = surface
        });
    }

    public static bool IsBanner(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var english = text.Contains("banner", StringComparison.OrdinalIgnoreCase)
            && text.Contains("landing", StringComparison.OrdinalIgnoreCase);
        var persian = text.Contains("بنر", StringComparison.Ordinal)
            && (text.Contains("فرود", StringComparison.Ordinal) || text.Contains("لندینگ", StringComparison.Ordinal));
        var arabic = (text.Contains("لافتة", StringComparison.Ordinal) || text.Contains("بانر", StringComparison.Ordinal))
            && (text.Contains("هبوط", StringComparison.Ordinal)
                || text.Contains("لاندينغ", StringComparison.Ordinal)
                || text.Contains("landing", StringComparison.OrdinalIgnoreCase));
        var spanish = (text.Contains("banner", StringComparison.OrdinalIgnoreCase)
                || text.Contains("pancarta", StringComparison.OrdinalIgnoreCase))
            && (text.Contains("aterrizaje", StringComparison.OrdinalIgnoreCase)
                || text.Contains("landing", StringComparison.OrdinalIgnoreCase));
        return english || persian || arabic || spanish;
    }

    public static bool IsPublish(string text)
    {
        return text.Contains("publish", StringComparison.OrdinalIgnoreCase)
            || text.Contains("منتشر", StringComparison.Ordinal)
            || text.Contains("نشر", StringComparison.Ordinal)
            || text.Contains("publicar", StringComparison.OrdinalIgnoreCase)
            || text.Contains("publica", StringComparison.OrdinalIgnoreCase);
    }

    private static string CultureKey(string culture)
    {
        if (culture.StartsWith("fa", StringComparison.OrdinalIgnoreCase))
        {
            return "fa";
        }

        if (culture.StartsWith("ar", StringComparison.OrdinalIgnoreCase))
        {
            return "ar";
        }

        if (culture.StartsWith("es", StringComparison.OrdinalIgnoreCase))
        {
            return "es";
        }

        return "en";
    }

    private static string ConfirmPrompt(string culture, string name) => CultureKey(culture) switch
    {
        "fa" => $"از {name} استفاده کنم، موافقید؟",
        "ar" => $"هل أستخدم {name}؟",
        "es" => $"¿Uso {name}?",
        _ => $"I'll use {name}, OK?"
    };

    private static string PublishPrompt(string culture) => CultureKey(culture) switch
    {
        "fa" => "این کار منتشر شود؟ بدون تأیید شما منتشر نمی‌کنم.",
        "ar" => "هل أنشر هذا؟ لن أنشره دون موافقتك.",
        "es" => "¿Publico esto? No lo publicaré sin su aprobación.",
        _ => "Publish this? I will not publish without your approval."
    };

    private static string CmsFeatureOffMessage(string culture) => CultureKey(culture) switch
    {
        "fa" => "قابلیت سایت‌ساز برای این مستأجر خاموش است، بنابراین پیش‌نویسی ساخته نمی‌شود.",
        "ar" => "ميزة الموقع متوقفة لهذا المستأجر، لذلك لن يُنشأ مسودة.",
        "es" => "La función del sitio está desactivada para este inquilino, así que no se crea ningún borrador.",
        _ => "The site feature is off for this tenant, so no draft is created."
    };

    private static string NoMatchingHooshvareMessage(string culture) => CultureKey(culture) switch
    {
        "fa" => "هوشواره‌ای برای این درخواست پیدا نشد.",
        "ar" => "لم يتم العثور على هوشواره لهذا الطلب.",
        "es" => "Ningún Hooshvare coincide con esta solicitud.",
        _ => "No Hooshvare matches this request."
    };

    private static string NotOnAllowlistMessage(string culture) => CultureKey(culture) switch
    {
        "fa" => "این هوشواره در اختیار عامل انتخاب‌شده نیست.",
        "ar" => "هذا الهوشواره ليس ضمن قائمة السماح للعامل المحدد.",
        "es" => "Ese Hooshvare no está en la lista permitida del agente seleccionado.",
        _ => "That Hooshvare is not on the selected agent's allowlist."
    };

    private static string DisplayName(string hooshvareKey, string culture)
    {
        if (hooshvareKey == PlatformHooshvareKeys.CMSSiteBuilder)
        {
            return CultureKey(culture) switch
            {
                "fa" => "سازنده سایت",
                "ar" => "منشئ الموقع",
                "es" => "Creador del sitio",
                _ => "CMS SiteBuilder"
            };
        }

        return hooshvareKey;
    }
}

public static class ChatAgentMissReason
{
    public const string NoMatchingHooshvare = "NoMatchingHooshvare";

    public const string CmsFeatureOff = "CmsFeatureOff";

    public const string NotOnAllowlist = "NotOnAllowlist";
}

public static class ChatAgentSessionKeys
{
    public static string Prefix(Guid sessionId) => $"session:{sessionId:D}:";

    public static string Turn(Guid sessionId, Guid messageId) => $"{Prefix(sessionId)}turn:{messageId:D}";

    public static bool TryReadSession(string? idempotencyKey, out Guid sessionId)
    {
        sessionId = Guid.Empty;
        const string marker = "session:";
        if (string.IsNullOrWhiteSpace(idempotencyKey) ||
            !idempotencyKey.StartsWith(marker, StringComparison.Ordinal))
        {
            return false;
        }

        var rest = idempotencyKey.Substring(marker.Length);
        var split = rest.IndexOf(':');
        var token = split < 0 ? rest : rest.Substring(0, split);
        return Guid.TryParse(token, out sessionId);
    }

    public static string Confirm(string hooshvareKey) => "confirm:" + hooshvareKey;

    public static string Approve(string toolName) => "approve:" + toolName;
}

public static class ChatAgentAudit
{
    public const string Asked = "Asked";

    public const string Confirmed = "Confirmed";

    public const string Executed = "Executed";

    public const string Miss = "Miss";

    public const string Refused = "Refused";

    public static string Detail(Guid? userId, string? agentKey, string? hooshvareKey, string? draftOrPageId)
    {
        return $"user={userId?.ToString("D") ?? ""};agent={agentKey ?? ""};hooshvare={hooshvareKey ?? ""};draftOrPage={draftOrPageId ?? ""}";
    }

    public static string? TryReadDraftOrPage(string? detail)
    {
        const string marker = "draftOrPage=";
        if (string.IsNullOrWhiteSpace(detail))
        {
            return null;
        }

        var index = detail.IndexOf(marker, StringComparison.Ordinal);
        if (index < 0)
        {
            return null;
        }

        var value = detail.Substring(index + marker.Length);
        var end = value.IndexOf(';');
        if (end >= 0)
        {
            value = value.Substring(0, end);
        }

        return string.IsNullOrWhiteSpace(value) ? null : value;
    }
}

public enum ChatAgentTurnKind
{
    Direct = 0,
    Confirm = 1,
    Execute = 2,
    Miss = 3,
    Refused = 4,
    AwaitApproval = 5
}

public enum ChatAgentQuestionKind
{
    FreeText = 0,
    Choice = 1,
    YesNo = 2
}

public sealed class ChatAgentQuestionSpec
{
    public ChatAgentQuestionKind Kind { get; init; }

    public string Prompt { get; init; } = string.Empty;

    public string CorrelationKey { get; init; } = string.Empty;

    public IReadOnlyList<ChatAgentQuestionOption> Options { get; init; } = Array.Empty<ChatAgentQuestionOption>();
}

public sealed class ChatAgentQuestionOption
{
    public required string Value { get; init; }

    public required string Label { get; init; }
}

public sealed class ChatAgentTurnRequest
{
    public string Text { get; init; } = string.Empty;

    public string Culture { get; init; } = "fa";

    public bool CmsProductEnabled { get; init; }

    public string? RequestedHooshvareKey { get; init; }

    public string? RoutedAgentKey { get; init; }

    public bool PublishApproved { get; init; }

    public string? PageId { get; init; }

    public IReadOnlySet<string> EnabledFeatures { get; init; } = new HashSet<string>(StringComparer.Ordinal);

    public IReadOnlySet<string> Permissions { get; init; } = new HashSet<string>(StringComparer.Ordinal);

    public IReadOnlySet<string> ConfirmedHooshvareKeys { get; init; } = new HashSet<string>(StringComparer.Ordinal);

    public IReadOnlyList<AgentCatalogHooshvare> Hooshvares { get; init; } = Array.Empty<AgentCatalogHooshvare>();

    public IReadOnlyList<AgentHooshvareAddition> Additions { get; init; } = Array.Empty<AgentHooshvareAddition>();

    public AgentToolApprovalList? ApprovalRules { get; init; }
}

public sealed class ChatAgentTurnPlan
{
    public ChatAgentTurnKind Kind { get; init; }

    public string? ProductAgentKey { get; init; }

    public string? HooshvareKey { get; init; }

    public string? Message { get; init; }

    public string? MissReason { get; init; }

    public string? MetadataJson { get; init; }

    public string? ToolName { get; init; }

    public bool CallsRuntime { get; init; }

    public bool PublishRequested { get; init; }

    public ChatAgentQuestionSpec? Question { get; init; }
}
