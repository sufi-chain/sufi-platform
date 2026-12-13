using SufiChain.SufiPlatform.SufiAI;
using Volo.Abp;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare.Knowledge.Conversion;

/// <summary>
/// Transcribes images (uploaded pictures, rendered PDF pages, embedded Word images) through the workspace's
/// vision model configuration.
/// </summary>
public class HooshvareVisionTranscriber : ITransientDependency
{
    private const int MaxOutputTokens = 8192;

    protected IAIService AIService { get; }
    protected ISufiAIWorkspaceCatalog WorkspaceCatalog { get; }

    public HooshvareVisionTranscriber(IAIService aiService, ISufiAIWorkspaceCatalog workspaceCatalog)
    {
        AIService = aiService;
        WorkspaceCatalog = workspaceCatalog;
    }

    public virtual async Task<bool> IsAvailableAsync(string workspaceName, CancellationToken cancellationToken = default)
    {
        var workspace = await WorkspaceCatalog.FindAsync(workspaceName, cancellationToken);
        return workspace is { IsActive: true } &&
               (workspace.ChatAcceptsImageInput || workspace.Capabilities.Contains(SufiAICapability.Vision));
    }

    public virtual async Task EnsureAvailableAsync(string workspaceName, string fileName, CancellationToken cancellationToken = default)
    {
        if (!await IsAvailableAsync(workspaceName, cancellationToken))
        {
            throw new BusinessException(AIHooshvareErrorCodes.KnowledgeConversionRequiresVision)
                .WithData("FileName", fileName);
        }
    }

    public virtual async Task<string> TranscribeAsync(
        string workspaceName,
        byte[] image,
        string imageFormat,
        string? hint = null,
        HooshvareConversionUsage? usage = null,
        CancellationToken cancellationToken = default)
    {
        var prompt = string.IsNullOrWhiteSpace(hint)
            ? HooshvareKnowledgePrompts.Transcription
            : HooshvareKnowledgePrompts.Transcription + HooshvareKnowledgePrompts.PdfPageHintPrefix + "\n" + hint;

        var workspace = await WorkspaceCatalog.FindAsync(workspaceName, cancellationToken);
        if (workspace?.ChatAcceptsImageInput == true)
        {
            var format = GetImageFormat(imageFormat, "image/" + imageFormat);
            var dataUrl = $"data:image/{format};base64,{Convert.ToBase64String(image)}";
            var chat = await AIService.SendChatMessageAsync(new ChatCompletionRequest
            {
                WorkspaceName = workspaceName,
                MaxTokens = MaxOutputTokens,
                Messages =
                [
                    new ChatMessage
                    {
                        Role = "user",
                        Content = prompt,
                        MultiModalContent =
                        [
                            new MessageContent { Type = "text", Text = prompt },
                            new MessageContent { Type = "image_url", ImageUrl = new ImageContent { Url = dataUrl } }
                        ]
                    }
                ]
            }, cancellationToken);
            usage?.AddCall(chat.InputTokens, chat.OutputTokens, chat.TotalTokens);
            return StripCodeFence(chat.Content);
        }

        var response = await AIService.AnalyzeImageAsync(new VisionAnalysisRequest
        {
            WorkspaceName = workspaceName,
            ImageData = image,
            ImageFormat = imageFormat,
            Prompt = prompt,
            MaxTokens = MaxOutputTokens
        }, cancellationToken);

        usage?.AddCall(response.InputTokens, response.OutputTokens, response.TotalTokens);
        return StripCodeFence(response.Description);
    }

    public static string GetImageFormat(string extension, string mimeType)
    {
        var fromMime = mimeType.StartsWith("image/", StringComparison.OrdinalIgnoreCase) ? mimeType[6..] : null;
        var format = (fromMime ?? extension.TrimStart('.')).ToLowerInvariant();
        return format == "jpg" ? "jpeg" : format;
    }

    public static string StripCodeFence(string? text)
    {
        var trimmed = (text ?? string.Empty).Trim();
        if (!trimmed.StartsWith("```", StringComparison.Ordinal))
        {
            return trimmed;
        }

        var firstLineEnd = trimmed.IndexOf('\n');
        var closing = trimmed.LastIndexOf("```", StringComparison.Ordinal);
        return firstLineEnd > 0 && closing > firstLineEnd
            ? trimmed[(firstLineEnd + 1)..closing].Trim()
            : trimmed;
    }
}
