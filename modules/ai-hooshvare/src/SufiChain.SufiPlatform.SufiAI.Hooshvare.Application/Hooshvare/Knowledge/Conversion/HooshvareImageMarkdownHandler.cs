using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare.Knowledge.Conversion;

[ExposeServices(typeof(IHooshvareFileToMarkdownHandler))]
public class HooshvareImageMarkdownHandler : IHooshvareFileToMarkdownHandler, ITransientDependency
{
    protected HooshvareVisionTranscriber Vision { get; }

    public HooshvareImageMarkdownHandler(HooshvareVisionTranscriber vision)
    {
        Vision = vision;
    }

    public virtual bool CanHandle(string extension, string mimeType) =>
        HooshvareKnowledgeLibraryConsts.ImageExtensions.Contains(extension)
        || mimeType.StartsWith("image/", StringComparison.OrdinalIgnoreCase);

    public virtual async Task<string> ConvertAsync(HooshvareMarkdownConversionRequest request, CancellationToken cancellationToken = default)
    {
        await Vision.EnsureAvailableAsync(request.WorkspaceName, request.FileName, cancellationToken);

        var extension = HooshvareKnowledgeLibraryConsts.GetExtension(request.FileName);
        return await Vision.TranscribeAsync(
            request.WorkspaceName,
            request.Content,
            HooshvareVisionTranscriber.GetImageFormat(extension, request.MimeType ?? string.Empty),
            usage: request.Usage,
            cancellationToken: cancellationToken);
    }
}
