namespace SufiChain.SufiPlatform.SufiCom.Channels.TelegramBot;

public interface ITelegramBotApiClient
{
    Task<string> CallAsync(string botToken, string method, string jsonBody, CancellationToken cancellationToken = default);

    Task<string> SendFileAsync(
        string botToken,
        string method,
        string chatId,
        string fileField,
        string fileName,
        string mimeType,
        byte[] content,
        CancellationToken cancellationToken = default);

    Task<byte[]> DownloadFileAsync(string botToken, string filePath, CancellationToken cancellationToken = default);
}
