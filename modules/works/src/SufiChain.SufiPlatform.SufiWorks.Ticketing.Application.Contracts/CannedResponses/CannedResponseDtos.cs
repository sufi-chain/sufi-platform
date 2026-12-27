namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.CannedResponses;

public class CannedResponseDto
{
    public Guid Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Body { get; set; } = string.Empty;

    public string? Shortcut { get; set; }
}

public class CreateCannedResponseDto
{
    public string Title { get; set; } = string.Empty;

    public string Body { get; set; } = string.Empty;

    public string? Shortcut { get; set; }
}

public class UpdateCannedResponseDto
{
    public string Title { get; set; } = string.Empty;

    public string Body { get; set; } = string.Empty;

    public string? Shortcut { get; set; }
}
