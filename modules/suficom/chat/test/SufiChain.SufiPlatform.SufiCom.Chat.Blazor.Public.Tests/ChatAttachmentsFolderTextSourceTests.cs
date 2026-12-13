using System;
using System.IO;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Tests;

/// <summary>sufi-chain#479: the chat attachments folder reads «پیوست‌های گفت‌وگو» (with ZWNJ), never «گفتگو».</summary>
public class ChatAttachmentsFolderTextSourceTests
{
    [Fact]
    public void Chat_attachments_folder_and_feature_use_the_approved_term()
    {
        var seed = Read("modules/suficom/chat/src/SufiChain.SufiPlatform.SufiCom.Chat.Application/Data/ChatFileStructureSeedTexts.cs");
        var fa = Read("modules/suficom/chat/src/SufiChain.SufiPlatform.SufiCom.Chat.Domain.Shared/Localization/Chat/fa.json");

        Assert.DoesNotContain("گفتگو", seed);
        Assert.Contains("[\"fa\"] = \"پیوست‌های گفت‌وگو\"", seed);
        Assert.Contains("\"Feature:Chat.Attachments\": \"پیوست‌های گفت‌وگو\"", fa);
        Assert.Contains("\"Feature:Chat.Attachments.Description\": \"پیوست فایل در پیام‌های گفت‌وگو را فعال می‌کند.\"", fa);
    }

    private static string Read(string relative)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var candidate = Path.Combine(dir.FullName, relative.Replace('/', Path.DirectorySeparatorChar));
            if (File.Exists(candidate))
            {
                return File.ReadAllText(candidate);
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException(relative);
    }
}
