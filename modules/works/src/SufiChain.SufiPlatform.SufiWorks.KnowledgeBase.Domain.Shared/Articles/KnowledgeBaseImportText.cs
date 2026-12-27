using System.Text;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Articles;

/// <summary>Decodes imported text files (sufi-chain#457): strips a UTF-8/UTF-16 BOM and normalizes line endings.</summary>
public static class KnowledgeBaseImportText
{
    public static string Decode(byte[]? content)
    {
        if (content == null || content.Length == 0)
        {
            return string.Empty;
        }

        string text;
        if (content.Length >= 2 && content[0] == 0xFF && content[1] == 0xFE)
        {
            text = Encoding.Unicode.GetString(content, 2, content.Length - 2);
        }
        else if (content.Length >= 2 && content[0] == 0xFE && content[1] == 0xFF)
        {
            text = Encoding.BigEndianUnicode.GetString(content, 2, content.Length - 2);
        }
        else if (content.Length >= 3 && content[0] == 0xEF && content[1] == 0xBB && content[2] == 0xBF)
        {
            text = Encoding.UTF8.GetString(content, 3, content.Length - 3);
        }
        else
        {
            text = Encoding.UTF8.GetString(content);
        }

        return text.TrimStart('\uFEFF').Replace("\r\n", "\n");
    }
}