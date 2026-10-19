namespace InvoiceActApp;

/// <summary>Список известных меток и подсказка «возможно, вы имели в виду…» для опечаток.</summary>
public static class TemplateChecker
{
    public static readonly HashSet<string> Known =
        new InvoiceData().ToPlaceholders().Keys
            .Concat(new OwnCompany().ToPlaceholders().Keys)
            .ToHashSet();

    /// <summary>Самая похожая известная метка или null, если похожих нет.</summary>
    public static string? Suggest(string placeholder)
    {
        var name = placeholder.Trim('{', '}').ToLowerInvariant();
        string? best = null;
        var bestDistance = int.MaxValue;

        foreach (var known in Known)
        {
            var d = Distance(name, known.Trim('{', '}').ToLowerInvariant());
            if (d < bestDistance) { bestDistance = d; best = known; }
        }
        return bestDistance <= Math.Max(2, name.Length / 4) ? best : null;
    }

    /// <summary>Расстояние Левенштейна: сколько правок отделяет одну строку от другой.</summary>
    private static int Distance(string a, string b)
    {
        var row = Enumerable.Range(0, b.Length + 1).ToArray();
        for (var i = 1; i <= a.Length; i++)
        {
            var previous = row[0];
            row[0] = i;
            for (var j = 1; j <= b.Length; j++)
            {
                var current = row[j];
                row[j] = Math.Min(Math.Min(row[j] + 1, row[j - 1] + 1), previous + (a[i - 1] == b[j - 1] ? 0 : 1));
                previous = current;
            }
        }
        return row[b.Length];
    }
}
