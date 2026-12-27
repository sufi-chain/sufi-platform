using System.Text.Json;
using Xunit;

namespace SufiChain.SufiPlatform.SufiWorks.Blazor.Tests;

/// <summary>
/// sufi-chain#341: the ticket detail shows the ticket's project, so QA and agents can see which RAG project applies.
/// </summary>
public class TicketDetailProjectTests
{
    private const string Root = "modules/works/src/";
    private const string RazorPath = Root + "SufiChain.SufiPlatform.SufiWorks.Ticketing.Blazor/Pages/Tickets/TicketDetail.razor";
    private const string AppServicePath = Root + "SufiChain.SufiPlatform.SufiWorks.Ticketing.Application/Tickets/TicketAppService.cs";
    private const string DtoPath = Root + "SufiChain.SufiPlatform.SufiWorks.Ticketing.Application.Contracts/Tickets/TicketDto.cs";
    private const string LocalizationDir = Root + "SufiChain.SufiPlatform.SufiWorks.Ticketing.Domain.Shared/Localization/Ticketing/";

    private static readonly string[] Keys = ["Ticketing:Project", "Ticketing:NoProject", "Ticketing:ProjectUnavailable"];

    [Fact]
    public void Properties_list_shows_the_project_row_from_localized_strings()
    {
        var razor = Read(RazorPath);
        Assert.Contains("<dt>@L[\"Ticketing:Project\"]</dt>", razor, StringComparison.Ordinal);
        Assert.Contains("_ticket.ProjectName", razor, StringComparison.Ordinal);
        Assert.Contains("L[\"Ticketing:NoProject\"]", razor, StringComparison.Ordinal);
        Assert.Contains("L[\"Ticketing:ProjectUnavailable\"]", razor, StringComparison.Ordinal);
    }

    [Fact]
    public void GetAsync_fills_the_project_name()
    {
        Assert.Contains("public string? ProjectName { get; set; }", Read(DtoPath), StringComparison.Ordinal);
        var service = Read(AppServicePath);
        Assert.Contains("dto.ProjectName = await FindProjectNameAsync(ticket.ProjectId);", service, StringComparison.Ordinal);
        Assert.Contains("IHelpDeskProjectRepository", service, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("en")]
    [InlineData("fa")]
    public void Project_strings_exist_in_every_language(string culture)
    {
        using var json = JsonDocument.Parse(Read(LocalizationDir + culture + ".json"));
        var texts = json.RootElement.GetProperty("texts");
        foreach (var key in Keys)
        {
            Assert.True(texts.TryGetProperty(key, out var value) && !string.IsNullOrWhiteSpace(value.GetString()), $"{culture} is missing {key}");
        }
    }

    private static string Read(string relativePath)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var candidate = Path.Combine(dir.FullName, relativePath);
            if (File.Exists(candidate))
            {
                return File.ReadAllText(candidate);
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException(relativePath);
    }
}
