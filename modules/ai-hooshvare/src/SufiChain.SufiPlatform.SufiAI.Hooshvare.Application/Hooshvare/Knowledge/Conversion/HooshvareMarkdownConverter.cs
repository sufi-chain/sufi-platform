using Microsoft.Extensions.Logging;
using Volo.Abp;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare.Knowledge.Conversion;

public class HooshvareMarkdownConverter : IHooshvareMarkdownConverter, ITransientDependency
{
    protected IEnumerable<IHooshvareFileToMarkdownHandler> Handlers { get; }
    protected ILogger<HooshvareMarkdownConverter> Logger { get; }

    public HooshvareMarkdownConverter(
        IEnumerable<IHooshvareFileToMarkdownHandler> handlers,
        ILogger<HooshvareMarkdownConverter> logger)
    {
        Handlers = handlers;
        Logger = logger;
    }

    public virtual async Task<string> ConvertAsync(HooshvareMarkdownConversionRequest request, CancellationToken cancellationToken = default)
    {
        var extension = HooshvareKnowledgeLibraryConsts.GetExtension(request.FileName);
        if (extension == ".doc")
        {
            throw new BusinessException(AIHooshvareErrorCodes.KnowledgeLegacyWordNotSupported);
        }

        var mimeType = request.MimeType ?? string.Empty;
        var handler = Handlers.FirstOrDefault(candidate => candidate.CanHandle(extension, mimeType));
        if (handler == null)
        {
            throw new BusinessException(AIHooshvareErrorCodes.KnowledgeFileTypeNotSupported)
                .WithData("Extension", string.IsNullOrEmpty(extension) ? mimeType : extension);
        }

        string markdown;
        try
        {
            markdown = await handler.ConvertAsync(request, cancellationToken);
        }
        catch (Exception exception) when (exception is not BusinessException and not OperationCanceledException)
        {
            Logger.LogWarning(exception, "Converting {FileName} to Markdown failed.", request.FileName);
            throw new BusinessException(AIHooshvareErrorCodes.KnowledgeConversionFailed, innerException: exception)
                .WithData("FileName", request.FileName);
        }

        return PersianTextNormalizer.Normalize(markdown);
    }
}
