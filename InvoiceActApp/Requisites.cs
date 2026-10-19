namespace InvoiceActApp;

/// <summary>Проверка ИНН, КПП и ОГРН: длина, цифры и контрольные числа.</summary>
public static class Requisites
{
    private static readonly Dictionary<string, int[]> Lengths = new()
    {
        ["ИНН"] = new[] { 10, 12 },
        ["КПП"] = new[] { 9 },
        ["ОГРН"] = new[] { 13, 15 },
    };

    /// <summary>Жёсткая проверка: только цифры и допустимая длина. Возвращает текст ошибки или null.</summary>
    public static string? Check(string type, string value)
    {
        if (!value.All(char.IsDigit)) return $"{type} должен состоять только из цифр";
        if (!Lengths[type].Contains(value.Length))
            return $"{type}: допустимая длина — {string.Join(" или ", Lengths[type])} цифр";
        return null;
    }

    private static readonly int[] Inn10 = { 2, 4, 10, 3, 5, 9, 4, 6, 8 };
    private static readonly int[] Inn12A = { 7, 2, 4, 10, 3, 5, 9, 4, 6, 8 };
    private static readonly int[] Inn12B = { 3, 7, 2, 4, 10, 3, 5, 9, 4, 6, 8 };

    private static int Control(string digits, int[] weights) =>
        digits.Take(weights.Length).Select((c, i) => (c - '0') * weights[i]).Sum() % 11 % 10;

    /// <summary>Ожидается строка из цифр длиной 10 или 12; другую длину не проверяем.</summary>
    public static bool InnOk(string inn) => inn.Length switch
    {
        10 => Control(inn, Inn10) == inn[9] - '0',
        12 => Control(inn, Inn12A) == inn[10] - '0' && Control(inn, Inn12B) == inn[11] - '0',
        _ => true,
    };

    /// <summary>Ожидается строка из цифр длиной 13 (ОГРН) или 15 (ОГРНИП).</summary>
    public static bool OgrnOk(string ogrn) => ogrn.Length switch
    {
        13 => long.Parse(ogrn[..12]) % 11 % 10 == ogrn[12] - '0',
        15 => long.Parse(ogrn[..14]) % 13 % 10 == ogrn[14] - '0',
        _ => true,
    };
}
