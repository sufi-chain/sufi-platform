namespace SufiChain.SufiPlatform.SufiWorks.Projects;

public interface IHelpDeskProjectLanguageRemovalValidator
{
    Task ValidateAsync(Guid projectId, string languageCode);
}
