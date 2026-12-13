namespace SufiChain.SufiPlatform.HelpDesk.Projects;

public interface IHelpDeskProjectLanguageRemovalValidator
{
    Task ValidateAsync(Guid projectId, string languageCode);
}
