namespace InvoiceActApp;

/// <summary>Сумма прописью: 12345.60 → «Двенадцать тысяч триста сорок пять рублей 60 копеек».</summary>
public static class RussianMoney
{
    private static readonly string[] UnitsM = { "", "один", "два", "три", "четыре", "пять", "шесть", "семь", "восемь", "девять" };
    private static readonly string[] UnitsF = { "", "одна", "две", "три", "четыре", "пять", "шесть", "семь", "восемь", "девять" };
    private static readonly string[] Teens = { "десять", "одиннадцать", "двенадцать", "тринадцать", "четырнадцать",
                                               "пятнадцать", "шестнадцать", "семнадцать", "восемнадцать", "девятнадцать" };
    private static readonly string[] Tens = { "", "", "двадцать", "тридцать", "сорок", "пятьдесят",
                                              "шестьдесят", "семьдесят", "восемьдесят", "девяносто" };
    private static readonly string[] Hundreds = { "", "сто", "двести", "триста", "четыреста", "пятьсот",
                                                  "шестьсот", "семьсот", "восемьсот", "девятьсот" };

    public static string ToText(decimal amount)
    {
        amount = Math.Round(Math.Abs(amount), 2, MidpointRounding.AwayFromZero);
        if (amount > long.MaxValue / 100) return ""; // за пределами разряда миллиардов суммой прописью не пользуемся
        var rub = (long)Math.Truncate(amount);
        var kop = (int)((amount - rub) * 100);

        var words = rub == 0 ? "ноль" : NumberToWords(rub);
        var result = $"{words} {Plural(rub, "рубль", "рубля", "рублей")} {kop:00} {Plural(kop, "копейка", "копейки", "копеек")}";

        return char.ToUpper(result[0]) + result[1..];
    }

    private static string NumberToWords(long n)
    {
        var parts = new List<string>();

        AddGroup(parts, (int)(n / 1_000_000_000 % 1000), false, "миллиард", "миллиарда", "миллиардов");
        AddGroup(parts, (int)(n / 1_000_000 % 1000),     false, "миллион",  "миллиона",  "миллионов");
        AddGroup(parts, (int)(n / 1_000 % 1000),         true,  "тысяча",   "тысячи",    "тысяч");
        AddGroup(parts, (int)(n % 1000),                 false, "", "", "");

        return string.Join(" ", parts);
    }

    private static void AddGroup(List<string> parts, int value, bool feminine, string one, string two, string five)
    {
        if (value == 0) return;
        parts.Add(Triplet(value, feminine));
        if (one != "") parts.Add(Plural(value, one, two, five));
    }

    private static string Triplet(int n, bool feminine)
    {
        var units = feminine ? UnitsF : UnitsM;
        var h = n / 100;
        var t = n % 100 / 10;
        var u = n % 10;

        var words = new List<string> { Hundreds[h] };
        if (t == 1) words.Add(Teens[u]);
        else { words.Add(Tens[t]); words.Add(units[u]); }

        return string.Join(" ", words.Where(w => w != ""));
    }

    private static string Plural(long n, string one, string two, string five)
    {
        var last2 = n % 100;
        if (last2 is >= 11 and <= 19) return five;
        return (n % 10) switch { 1 => one, 2 or 3 or 4 => two, _ => five };
    }
}
