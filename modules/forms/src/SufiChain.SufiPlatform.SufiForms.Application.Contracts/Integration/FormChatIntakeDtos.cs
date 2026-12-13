namespace SufiChain.SufiPlatform.SufiForms.Integration;

public class FormChatIntakeAnswerDto
{
    public string FieldKey { get; set; } = string.Empty;

    public string? Text { get; set; }

    public string? SelectedOptionKey { get; set; }

    public bool IsCustomAnswer { get; set; }
}

public class FormChatIntakeOptionDto
{
    public string Key { get; set; } = string.Empty;

    public string Label { get; set; } = string.Empty;
}

public class FormChatIntakeQuestionDto
{
    public string FieldKey { get; set; } = string.Empty;

    public string Prompt { get; set; } = string.Empty;

    public bool IsRequired { get; set; }

    public bool AllowCustomAnswer { get; set; }

    public List<FormChatIntakeOptionDto> Options { get; set; } = new();
}

public class FormChatIntakeProgressDto
{
    public bool IsComplete { get; set; }

    public FormChatIntakeQuestionDto? Question { get; set; }

    public List<FormChatIntakeStoredAnswerDto> Answers { get; set; } = new();
}

public class FormChatIntakeStoredAnswerDto
{
    public string FieldKey { get; set; } = string.Empty;

    public string? Text { get; set; }
}

public class FormChatIntakeSubmissionDto
{
    public Guid FormRecordId { get; set; }

    public string FormKey { get; set; } = string.Empty;

    public List<FormChatIntakeStoredAnswerDto> Answers { get; set; } = new();
}
