using System.Text;
using SufiChain.SufiPlatform.HelpDesk.Ticketing;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Boards;

/// <summary>
/// Lexicographic rank. A move inserts a midpoint and never renumbers the column.
/// </summary>
public static class BoardRank
{
    public const string Alphabet = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz";

    public static string First() => Alphabet[Alphabet.Length / 2].ToString();

    /// <summary>Rank after <paramref name="last"/>. An empty column starts at <see cref="First"/>.</summary>
    public static string Append(string? last) =>
        string.IsNullOrEmpty(last) ? First() : Between(last, null);

    /// <summary>Rank before <paramref name="first"/>. An empty column starts at <see cref="First"/>.</summary>
    public static string Prepend(string? first) =>
        string.IsNullOrEmpty(first) ? First() : Between(null, first);

    public static string Between(string? before, string? after)
    {
        var left = before ?? string.Empty;
        var right = after ?? string.Empty;
        if (right.Length > 0 && string.CompareOrdinal(left, right) >= 0)
        {
            right = string.Empty;
        }

        var result = new StringBuilder();
        var index = 0;
        while (index < TicketingConsts.MaxBoardRankLength)
        {
            var leftCode = index < left.Length ? Code(left[index]) : 0;
            var rightCode = index < right.Length ? Code(right[index]) : Alphabet.Length;
            if (rightCode - leftCode > 1)
            {
                result.Append(Alphabet[(leftCode + rightCode) / 2]);
                return result.ToString();
            }

            result.Append(Alphabet[leftCode]);
            index++;
        }

        return result.ToString();
    }

    /// <summary>
    /// Ordinal pick so SQL and Mongo agree with <see cref="Between"/>.
    /// A case-insensitive database collation would otherwise fold the alphabet.
    /// </summary>
    public static string? Pick(IEnumerable<string> ranks, bool descending, string? beforeRank)
    {
        var ordered = ranks.Where(rank => !string.IsNullOrEmpty(rank));
        if (!string.IsNullOrEmpty(beforeRank))
        {
            ordered = ordered.Where(rank => string.CompareOrdinal(rank, beforeRank) < 0);
        }

        var list = ordered.ToList();
        if (list.Count == 0)
        {
            return null;
        }

        list.Sort(StringComparer.Ordinal);
        return descending ? list[^1] : list[0];
    }

    private static int Code(char value)
    {
        var code = Alphabet.IndexOf(value);
        return code < 0 ? 0 : code;
    }
}
