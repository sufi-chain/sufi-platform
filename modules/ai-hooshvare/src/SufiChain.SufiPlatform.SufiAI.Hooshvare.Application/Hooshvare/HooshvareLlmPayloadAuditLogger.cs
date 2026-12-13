using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SufiChain.SufiPlatform.SufiAI;
using Volo.Abp.DependencyInjection;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Timing;
using Volo.Abp.Users;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

public class HooshvareLlmPayloadAuditLogger : ITransientDependency
{
    private const string RedactedValue = "[REDACTED]";
    private const int MinimumMaximumExactPayloadLength = 1_024;
    private static readonly Regex SensitiveJsonValueRegex = new(
        """(?i)("(?:access[_-]?token|api[_-]?key|authorization|client[_-]?secret|connection[_-]?string|credentials?|password|private[_-]?key|refresh[_-]?token|secret|token)"\s*:\s*")[^"]*(")""",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly ConcurrentDictionary<string, SemaphoreSlim> FileLocks = new(StringComparer.OrdinalIgnoreCase);
    private static readonly HashSet<string> SensitivePropertyNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "access_token",
        "accesstoken",
        "api_key",
        "apikey",
        "authorization",
        "client_secret",
        "clientsecret",
        "connection_string",
        "connectionstring",
        "credential",
        "credentials",
        "password",
        "private_key",
        "privatekey",
        "refresh_token",
        "refreshtoken",
        "secret",
        "token"
    };

    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private readonly HooshvareAuditOptions _options;
    private readonly IHostEnvironment _hostEnvironment;
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IClock _clock;
    private readonly ILogger<HooshvareLlmPayloadAuditLogger> _logger;

    public HooshvareLlmPayloadAuditLogger(
        IOptions<HooshvareAuditOptions> options,
        IHostEnvironment hostEnvironment,
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IClock clock,
        ILogger<HooshvareLlmPayloadAuditLogger> logger)
    {
        _options = options.Value;
        _hostEnvironment = hostEnvironment;
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _clock = clock;
        _logger = logger;
    }

    public virtual Task LogAsync(
        HooshvareDefinition definition,
        HooshvareWorkspaceBinding workspace,
        Guid? sessionId,
        SufiAIChatRequest request,
        SufiAIChatResponse? response,
        bool usedRag,
        bool usedMcp,
        bool hasMetadata,
        CancellationToken cancellationToken = default, HooshvareWebResearchDto? webResearch = null)
    {
        return WriteAsync(
            definition.Id,
            definition.Key,
            workspace,
            sessionId,
            request,
            response,
            usedRag,
            usedMcp,
            hasMetadata,
            webResearch,
            cancellationToken);
    }

    public virtual Task LogDirectTurnAsync(
        HooshvareWorkspaceBinding workspace,
        Guid? sessionId,
        SufiAIChatRequest request,
        SufiAIChatResponse? response,
        bool usedMcp,
        CancellationToken cancellationToken = default)
    {
        return WriteAsync(
            Guid.Empty,
            "chat",
            workspace,
            sessionId,
            request,
            response,
            usedRag: false,
            usedMcp,
            hasMetadata: false,
            webResearch: null,
            cancellationToken);
    }

    protected virtual async Task WriteAsync(
        Guid hooshvareId,
        string? hooshvareKey,
        HooshvareWorkspaceBinding workspace,
        Guid? sessionId,
        SufiAIChatRequest request,
        SufiAIChatResponse? response,
        bool usedRag,
        bool usedMcp,
        bool hasMetadata,
        HooshvareWebResearchDto? webResearch,
        CancellationToken cancellationToken)
    {
        _logger.LogDebug(
            "Hooshvare LLM call. HooshvareId={HooshvareId}, HooshvareKey={HooshvareKey}, Workspace={WorkspaceName}, SessionId={SessionId}, Messages={MessageCount}, UsedRag={UsedRag}, UsedMcp={UsedMcp}, HasMetadata={HasMetadata}",
            hooshvareId,
            hooshvareKey,
            workspace.WorkspaceName,
            sessionId,
            request.Messages.Count,
            usedRag,
            usedMcp,
            hasMetadata);

        if (!ShouldWriteExactPayload())
        {
            return;
        }

        var path = ResolveSessionLogPath(sessionId);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        var entry = SanitizeAndLimit(new
        {
            Timestamp = _clock.Now,
            CorrelationId = Guid.NewGuid(),
            TenantId = _currentTenant.Id,
            UserId = _currentUser.Id,
            HooshvareId = hooshvareId,
            HooshvareKey = hooshvareKey,
            WorkspaceId = workspace.WorkspaceId,
            WorkspaceName = workspace.WorkspaceName,
            Model = response?.ModelId,
            SessionId = sessionId,
            Request = request,
            Response = response,
            TokenUsage = response?.Usage,
            UsedRag = usedRag,
            UsedMcp = usedMcp,
            HasMetadata = hasMetadata,
            WebResearch = webResearch == null ? null : new
            {
                webResearch.Attempted, webResearch.Used, webResearch.FailureCode,
                webResearch.DurationMilliseconds, SourceCount = webResearch.Sources.Count,
                webResearch.FetchSuccessCount, webResearch.FetchFailureCount
            }
        });

        var fileLock = FileLocks.GetOrAdd(path, _ => new SemaphoreSlim(1, 1));
        await fileLock.WaitAsync(cancellationToken);
        try
        {
            var entries = await ReadEntriesAsync(path, cancellationToken);
            entries.Add(entry);

            var json = JsonSerializer.Serialize(entries, SerializerOptions);
            await File.WriteAllTextAsync(path, json + Environment.NewLine, Encoding.UTF8, cancellationToken);
            _logger.LogInformation(
                "Wrote hooshvare LLM payload audit entry. Path={Path}, HooshvareKey={HooshvareKey}, SessionId={SessionId}, EntryCount={EntryCount}",
                path,
                hooshvareKey,
                sessionId,
                entries.Count);
        }
        finally
        {
            fileLock.Release();
        }
    }

    protected virtual string ResolveSessionLogPath(Guid? sessionId)
    {
        var root = string.IsNullOrWhiteSpace(_options.LogDirectory)
            ? Path.Combine(_hostEnvironment.ContentRootPath, "Logs", "HooshvareLlmPayloads")
            : _options.LogDirectory!;

        if (!Path.IsPathRooted(root))
        {
            root = Path.GetFullPath(Path.Combine(_hostEnvironment.ContentRootPath, root));
        }

        var tenantSegment = _currentTenant.Id.HasValue
            ? Path.Combine("tenants", _currentTenant.Id.Value.ToString("D"))
            : "host";

        var fileName = sessionId.HasValue
            ? $"{sessionId.Value:D}.json"
            : "no-session.json";

        return Path.Combine(root, tenantSegment, fileName);
    }

    protected virtual async Task<List<JsonElement>> ReadEntriesAsync(string path, CancellationToken cancellationToken)
    {
        if (!File.Exists(path))
        {
            return [];
        }

        var existing = await File.ReadAllTextAsync(path, Encoding.UTF8, cancellationToken);
        if (string.IsNullOrWhiteSpace(existing))
        {
            return [];
        }

        try
        {
            return JsonSerializer.Deserialize<List<JsonElement>>(existing, SerializerOptions) ?? [];
        }
        catch (JsonException ex)
        {
            _logger.LogWarning(
                ex,
                "Hooshvare LLM payload audit file is not a valid JSON array. Recreating file. Path={Path}",
                path);
            return [];
        }
    }

    protected virtual bool ShouldWriteExactPayload()
    {
        if (!_options.EnableExactLlmPayloadLogs)
        {
            _logger.LogDebug(
                "Skipping exact LLM payload file log because SufiAI:Hooshvare:Audit:EnableExactLlmPayloadLogs is false.");
            return false;
        }

        if (_hostEnvironment.IsProduction() && !_options.ExactPayloadLogsAllowedInProduction)
        {
            _logger.LogWarning(
                "Skipping exact LLM payload file log in Production because ExactPayloadLogsAllowedInProduction is false.");
            return false;
        }

        return true;
    }

    protected virtual JsonElement SanitizeAndLimit(object entry)
    {
        var node = JsonSerializer.SerializeToNode(entry, SerializerOptions)
                   ?? new JsonObject();
        RedactSensitiveValues(node);

        var json = node.ToJsonString(SerializerOptions);
        var maximumLength = Math.Max(
            MinimumMaximumExactPayloadLength,
            _options.MaximumExactPayloadLength);
        if (json.Length <= maximumLength)
        {
            return JsonSerializer.SerializeToElement(node, SerializerOptions);
        }

        var previewLength = Math.Min(maximumLength / 2, json.Length);
        while (previewLength > 0)
        {
            var limitedEntry = new JsonObject
            {
                ["Truncated"] = true,
                ["OriginalSerializedLength"] = json.Length,
                ["MaximumSerializedLength"] = maximumLength,
                ["RedactedPreview"] = json[..previewLength]
            };
            var limitedJson = limitedEntry.ToJsonString(SerializerOptions);
            if (limitedJson.Length <= maximumLength)
            {
                return JsonSerializer.SerializeToElement(limitedEntry, SerializerOptions);
            }

            previewLength /= 2;
        }

        return JsonSerializer.SerializeToElement(
            new
            {
                Truncated = true,
                OriginalSerializedLength = json.Length,
                MaximumSerializedLength = maximumLength
            },
            SerializerOptions);
    }

    protected virtual void RedactSensitiveValues(JsonNode node)
    {
        if (node is JsonObject jsonObject)
        {
            foreach (var property in jsonObject.ToArray())
            {
                if (IsSensitivePropertyName(property.Key))
                {
                    jsonObject[property.Key] = RedactedValue;
                    continue;
                }

                if (property.Value is not null)
                {
                    RedactSensitiveValues(property.Value);
                }
            }

            return;
        }

        if (node is JsonArray jsonArray)
        {
            foreach (var item in jsonArray)
            {
                if (item is not null)
                {
                    RedactSensitiveValues(item);
                }
            }

            return;
        }

        if (node is JsonValue jsonValue
            && jsonValue.TryGetValue<string>(out var value)
            && TryRedactStringValue(value, out var redactedValue))
        {
            jsonValue.ReplaceWith(JsonValue.Create(redactedValue));
        }
    }

    protected virtual bool IsSensitivePropertyName(string propertyName)
    {
        var normalizedName = propertyName
            .Replace("-", string.Empty, StringComparison.Ordinal)
            .Replace("_", string.Empty, StringComparison.Ordinal);

        return SensitivePropertyNames.Contains(propertyName)
               || SensitivePropertyNames.Contains(normalizedName);
    }

    protected virtual bool TryRedactStringValue(string value, out string redactedValue)
    {
        var trimmedValue = value.TrimStart();
        if (trimmedValue.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
            || trimmedValue.StartsWith("sk-", StringComparison.OrdinalIgnoreCase))
        {
            redactedValue = RedactedValue;
            return true;
        }

        redactedValue = SensitiveJsonValueRegex.Replace(value, $"$1{RedactedValue}$2");
        return !string.Equals(value, redactedValue, StringComparison.Ordinal);
    }
}
