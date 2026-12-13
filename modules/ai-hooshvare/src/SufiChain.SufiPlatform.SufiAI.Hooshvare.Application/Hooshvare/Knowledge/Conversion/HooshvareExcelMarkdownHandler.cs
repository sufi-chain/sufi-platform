using System.Globalization;
using System.Text;
using ExcelDataReader;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare.Knowledge.Conversion;

/// <summary>
/// Each visible sheet becomes <c>## {SheetName}</c> plus Markdown tables. The header row is repeated every
/// <see cref="RowsPerBlock"/> rows so every RAG chunk keeps the column names.
/// </summary>
[ExposeServices(typeof(IHooshvareFileToMarkdownHandler))]
public class HooshvareExcelMarkdownHandler : IHooshvareFileToMarkdownHandler, ITransientDependency
{
    public const int RowsPerBlock = 50;
    public const int MaxRowsPerSheet = 5000;
    private const int Windows1256CodePage = 1256;

    static HooshvareExcelMarkdownHandler()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
    }

    public virtual bool CanHandle(string extension, string mimeType) =>
        HooshvareKnowledgeLibraryConsts.SpreadsheetExtensions.Contains(extension)
        || string.Equals(mimeType, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", StringComparison.OrdinalIgnoreCase)
        || string.Equals(mimeType, "application/vnd.ms-excel", StringComparison.OrdinalIgnoreCase);

    public virtual Task<string> ConvertAsync(HooshvareMarkdownConversionRequest request, CancellationToken cancellationToken = default)
    {
        using var stream = new MemoryStream(request.Content, writable: false);
        using var reader = ExcelReaderFactory.CreateReader(stream, new ExcelReaderConfiguration
        {
            FallbackEncoding = Encoding.GetEncoding(Windows1256CodePage)
        });

        var builder = new StringBuilder();
        do
        {
            cancellationToken.ThrowIfCancellationRequested();
            var sheetName = reader.Name;
            var isVisible = string.IsNullOrEmpty(reader.VisibleState)
                || string.Equals(reader.VisibleState, "visible", StringComparison.OrdinalIgnoreCase);

            var rows = new List<List<string>>();
            var totalRows = 0;
            while (reader.Read())
            {
                totalRows++;
                if (!isVisible || rows.Count > MaxRowsPerSheet)
                {
                    continue;
                }

                var row = new List<string>(reader.FieldCount);
                for (var column = 0; column < reader.FieldCount; column++)
                {
                    row.Add(FormatCell(reader.GetValue(column)));
                }

                rows.Add(row);
            }

            if (!isVisible)
            {
                continue;
            }

            ApplyMergedCells(rows, reader.MergeCells);
            AppendSheet(builder, sheetName, rows, totalRows);
        }
        while (reader.NextResult());

        return Task.FromResult(builder.ToString());
    }

    public static void AppendSheet(StringBuilder builder, string? sheetName, List<List<string>> rows, int totalRows)
    {
        var trimmed = TrimEmpty(rows);
        if (trimmed.Count == 0)
        {
            return;
        }

        builder.Append("## ").Append(string.IsNullOrWhiteSpace(sheetName) ? "Sheet" : sheetName.Trim()).Append("\n\n");

        var header = trimmed[0];
        var dataRows = trimmed.Skip(1).Take(MaxRowsPerSheet).ToList();
        for (var offset = 0; offset < Math.Max(dataRows.Count, 1); offset += RowsPerBlock)
        {
            var block = dataRows.Skip(offset).Take(RowsPerBlock).Cast<IReadOnlyList<string>>().ToList();
            builder.Append(MarkdownTable.Render(header, block)).Append('\n');
        }

        if (totalRows - 1 > MaxRowsPerSheet)
        {
            builder.Append("<!-- truncated: ")
                .Append(MaxRowsPerSheet.ToString(CultureInfo.InvariantCulture))
                .Append(" of ")
                .Append((totalRows - 1).ToString(CultureInfo.InvariantCulture))
                .Append(" rows -->\n\n");
        }
    }

    public static void ApplyMergedCells(List<List<string>> rows, IEnumerable<CellRange>? mergedCells)
    {
        if (mergedCells == null)
        {
            return;
        }

        foreach (var range in mergedCells)
        {
            if (range.FromRow >= rows.Count || range.FromColumn >= rows[range.FromRow].Count)
            {
                continue;
            }

            var value = rows[range.FromRow][range.FromColumn];
            for (var rowIndex = range.FromRow; rowIndex <= range.ToRow && rowIndex < rows.Count; rowIndex++)
            {
                var row = rows[rowIndex];
                for (var columnIndex = range.FromColumn; columnIndex <= range.ToColumn && columnIndex < row.Count; columnIndex++)
                {
                    row[columnIndex] = value;
                }
            }
        }
    }

    /// <summary>Drops empty rows, then columns that are empty in every remaining row.</summary>
    public static List<List<string>> TrimEmpty(List<List<string>> rows)
    {
        var nonEmptyRows = rows.Where(row => row.Any(cell => !string.IsNullOrWhiteSpace(cell))).ToList();
        if (nonEmptyRows.Count == 0)
        {
            return nonEmptyRows;
        }

        var columnCount = nonEmptyRows.Max(row => row.Count);
        var keptColumns = Enumerable.Range(0, columnCount)
            .Where(column => nonEmptyRows.Any(row => column < row.Count && !string.IsNullOrWhiteSpace(row[column])))
            .ToList();

        return nonEmptyRows
            .Select(row => keptColumns.Select(column => column < row.Count ? row[column] : string.Empty).ToList())
            .ToList();
    }

    public static string FormatCell(object? value) => value switch
    {
        null => string.Empty,
        DateTime date when date.TimeOfDay == TimeSpan.Zero => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        DateTime date => date.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture),
        double number => number.ToString("0.##########", CultureInfo.InvariantCulture),
        bool flag => flag ? "TRUE" : "FALSE",
        _ => Convert.ToString(value, CultureInfo.InvariantCulture)?.Trim() ?? string.Empty
    };
}
