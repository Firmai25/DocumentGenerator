using System.Numerics;
using System.Text.RegularExpressions;

namespace InvoiceActApp;

/// <summary>Подбирает следующий номер документа по предыдущему.</summary>
public static class NumberSuggester
{
    private static readonly Regex Digits = new(@"\d+", RegexOptions.Compiled);

    /// <summary>
    /// «34» → «35», «034» → «035», «A-9» → «A-10», «15/2026» → «16/2026», «2026-034» → «2026-035».
    /// Увеличивается последняя группа цифр, кроме четырёхзначной в начале номера, похожей на год
    /// («2026-15» → «2026-16»). Если цифр нет, возвращает null.
    /// </summary>
    public static string? Next(string last)
    {
        var matches = Digits.Matches(last).ToList();
        if (matches.Count == 0) return null;

        var target = matches.LastOrDefault(m => !(m.Index == 0 && LooksLikeYear(m.Value))) ?? matches[^1];
        var next = (BigInteger.Parse(target.Value) + 1).ToString().PadLeft(target.Value.Length, '0');
        return last[..target.Index] + next + last[(target.Index + target.Length)..];
    }

    private static bool LooksLikeYear(string s) =>
        s.Length == 4 && (s.StartsWith("19") || s.StartsWith("20"));
}
