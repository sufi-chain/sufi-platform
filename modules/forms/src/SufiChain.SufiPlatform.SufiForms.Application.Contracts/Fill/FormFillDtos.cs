namespace SufiChain.SufiPlatform.SufiForms.Fill;

public class FormQuickReplyDto
{
    public string Value { get; set; } = string.Empty;

    public string Label { get; set; } = string.Empty;
}

public class FormFillToolResultDto
{
    public Guid SessionId { get; set; }

    public string Status { get; set; } = FormFillStatus.Filling;

    public bool Accepted { get; set; }

    public string? ErrorCode { get; set; }

    public string? Question { get; set; }

    public List<FormQuickReplyDto> QuickReplies { get; set; } = new();

    public bool AllowCustomAnswer { get; set; }

    public Guid? SubmissionId { get; set; }

    public bool CreatedSubmission { get; set; }
}

public class FormFillStateDto
{
    public Guid SessionId { get; set; }

    public string FormKey { get; set; } = string.Empty;

    public string Status { get; set; } = FormFillStatus.Filling;

    public List<string> Filled { get; set; } = new();

    public List<string> Missing { get; set; } = new();

    public List<string> Invalid { get; set; } = new();

    public List<string> BranchPath { get; set; } = new();
}
