using Shouldly;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCom.Chat;

public class AssistantOperationLookupTests
{
    [Fact]
    public void GetListByAssistantOperation_PredicateMatchesFilteredIndex()
    {
        var lookup = File.ReadAllText(Find("AssistantOperationLookup.cs"));
        lookup.ShouldContain("AssistantOperationId != null");
        lookup.ShouldContain("AssistantOperationId == operationId");
        lookup.ShouldContain("Take(MaxParts)");
    }

    [Fact]
    public void GetListByAssistantOperation_IsBounded()
    {
        AssistantOperationLookup.CommandTimeoutSeconds.ShouldBeLessThan(30);
        AssistantOperationLookup.MaxParts.ShouldBeGreaterThan(0);
        var repository = File.ReadAllText(Find("EfCoreSufiComChatMessageRepository.cs"));
        repository.ShouldContain("SetCommandTimeout(AssistantOperationLookup.CommandTimeoutSeconds)");
        repository.ShouldContain("AssistantOperationLookup");
    }

    [Fact]
    public void SaveAssistantTranscript_DoesNotWaitOnLongHeldMessagesLocks()
    {
        var manager = File.ReadAllText(Find("ChatMessageManager.cs"));
        var methodStart = manager.IndexOf("SaveAssistantTranscriptAsync", StringComparison.Ordinal);
        var begin = manager.IndexOf("requiresNew: true", methodStart, StringComparison.Ordinal);
        var lookup = manager.IndexOf("FindAssistantTranscriptAsync", methodStart, StringComparison.Ordinal);
        begin.ShouldBeGreaterThan(methodStart);
        lookup.ShouldBeGreaterThan(begin);
    }

    private static string Find(string fileName)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "modules", "suficom", "chat")))
        {
            dir = dir.Parent;
        }

        dir.ShouldNotBeNull();
        return Directory.EnumerateFiles(
            Path.Combine(dir!.FullName, "modules", "suficom", "chat", "src"),
            fileName,
            SearchOption.AllDirectories).Single();
    }
}
