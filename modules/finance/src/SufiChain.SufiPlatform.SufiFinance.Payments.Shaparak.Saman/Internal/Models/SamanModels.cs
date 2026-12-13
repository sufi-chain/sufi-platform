using System.Text.Json.Serialization;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.Shaparak.Saman.Internal.Models;

internal sealed class TokenRequest
{
    [JsonPropertyName("action")] public string Action { get; init; } = "token";
    public required string TerminalId { get; init; }
    public required long Amount { get; init; }
    public required string ResNum { get; init; }
    public required string RedirectUrl { get; init; }
    public string? CellNumber { get; init; }
}

internal sealed class TokenResponse
{
    public int Status { get; init; }
    public string? Token { get; init; }
    public string? ErrorCode { get; init; }
}

internal sealed class TransactionRequest
{
    public required string RefNum { get; init; }
    public required string TerminalNumber { get; init; }
}

internal sealed class TransactionResponse
{
    public TransactionDetail? TransactionDetail { get; init; }
    public int ResultCode { get; init; }
    public bool Success { get; init; }
}

internal sealed class TransactionDetail
{
    public string? Rrn { get; init; }
    public string? RefNum { get; init; }
    public long TerminalNumber { get; init; }
    public long AffectiveAmount { get; init; }
}
