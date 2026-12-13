using System.Text;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare.Knowledge.Conversion;

public static class MarkdownTable
{
    public static string Render(IReadOnlyList<string> header, IReadOnlyList<IReadOnlyList<string>> rows)
    {
        var columnCount = Math.Max(header.Count, rows.Count == 0 ? 0 : rows.Max(row => row.Count));
        if (columnCount == 0)
        {
            return string.Empty;
        }

        var builder = new StringBuilder();
        AppendRow(builder, header, columnCount);
        builder.Append('|');
        for (var index = 0; index < columnCount; index++)
        {
            builder.Append(" --- |");
        }

        builder.Append('\n');
        foreach (var row in rows)
        {
            AppendRow(builder, row, columnCount);
        }

        return builder.ToString();
    }

    public static string EscapeCell(string? value) =>
        (value ?? string.Empty)
            .Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("|", "\\|", StringComparison.Ordinal)
            .Replace("\r\n", "<br>", StringComparison.Ordinal)
            .Replace("\n", "<br>", StringComparison.Ordinal)
            .Trim();

    private static void AppendRow(StringBuilder builder, IReadOnlyList<string> cells, int columnCount)
    {
        builder.Append('|');
        for (var index = 0; index < columnCount; index++)
        {
            builder.Append(' ').Append(index < cells.Count ? EscapeCell(cells[index]) : string.Empty).Append(" |");
        }

        builder.Append('\n');
    }
}
