using System.Globalization;

namespace InvoiceActApp;

public class InvoiceData
{
    public string DocumentNumber { get; set; } = "";
    public string Sender { get; set; } = "";
    public string LegalAddress { get; set; } = "";

    /// <summary>Тип первого реквизита (ИНН/КПП/ОГРН) — обязателен.</summary>
    public string Req1Type { get; set; } = "";
    public string Req1Value { get; set; } = "";
    /// <summary>Тип второго реквизита; пустая строка — не выбран.</summary>
    public string Req2Type { get; set; } = "";
    public string Req2Value { get; set; } = "";

    /// <summary>Номер и дата заявки необязательны.</summary>
    public string RequestNumber { get; set; } = "";
    public DateTime? RequestDate { get; set; }

    public DateTime LoadingDate { get; set; }
    public string LoadingPlace { get; set; } = "";
    public DateTime UnloadingDate { get; set; }
    public string UnloadingPlace { get; set; } = "";
    public decimal Price { get; set; }

    private string Req1 => $"{Req1Type} {Req1Value}";
    private string Req2 => Req2Type == "" ? "" : $"{Req2Type} {Req2Value}";

    private string ByType(string type) =>
        Req1Type == type ? Req1Value : Req2Type == type ? Req2Value : "";

    private static string D(DateTime d) => d.ToString("dd.MM.yyyy");

    // Сумма, округлённая до копеек, и её части: 20 000,50 → рубли «20 000», копейки «50»
    private decimal PriceRounded => Math.Round(Price, 2, MidpointRounding.AwayFromZero);
    private string Rubles => Math.Truncate(PriceRounded).ToString("N0", CultureInfo.GetCultureInfo("ru-RU"));
    private string Kopecks => ((int)((PriceRounded - Math.Truncate(PriceRounded)) * 100)).ToString("00");

    private string PriceText(bool withKopecks) =>
        Price.ToString(withKopecks ? "N2" : "N0", CultureInfo.GetCultureInfo("ru-RU"));

    /// <summary>«№ 43 от 14.10.2026», «№ 43», «от 14.10.2026» или пустая строка.</summary>
    private string RequestText
    {
        get
        {
            var parts = new List<string>();
            if (RequestNumber != "") parts.Add($"№ {RequestNumber}");
            if (RequestDate is { } d) parts.Add($"от {D(d)}");
            return string.Join(" ", parts);
        }
    }

    /// <summary>Метки в шаблонах Word → значения.</summary>
    public Dictionary<string, string> ToPlaceholders() => new()
    {
        ["{{НомерДокумента}}"] = DocumentNumber,
        ["{{Отправитель}}"]    = Sender,
        ["{{ЮрАдрес}}"]        = LegalAddress,
        ["{{Реквизит1}}"]      = Req1,
        ["{{Реквизит2}}"]      = Req2,
        ["{{Реквизиты}}"]      = string.Join(", ", new[] { Req1, Req2 }.Where(x => x != "")),
        ["{{ИНН}}"]            = ByType("ИНН"),
        ["{{КПП}}"]            = ByType("КПП"),
        ["{{ОГРН}}"]           = ByType("ОГРН"),
        ["{{НомерЗаявки}}"]    = RequestNumber,
        ["{{ДатаЗаявки}}"]     = RequestDate is { } rd ? D(rd) : "",
        ["{{Заявка}}"]         = RequestText,
        ["{{ПоЗаявке}}"]       = RequestText == "" ? "" : "по заявке " + RequestText,
        ["{{ДатаПогрузки}}"]   = D(LoadingDate),
        ["{{МестоПогрузки}}"]  = LoadingPlace,
        ["{{ДатаВыгрузки}}"]   = D(UnloadingDate),
        ["{{МестоВыгрузки}}"]  = UnloadingPlace,
        ["{{Цена}}"]           = PriceText(withKopecks: Price % 1 != 0), // 123 вместо 123,00; 123,50 остаётся как есть
        ["{{ЦенаСКопейками}}"] = PriceText(withKopecks: true),           // всегда 123,00
        ["{{Рубли}}"]          = Rubles,                                  // 123
        ["{{Копейки}}"]        = Kopecks,                                 // 00 или 50
        ["{{ЦенаПрописью}}"]   = RussianMoney.ToText(Price),
        ["{{ДатаДокумента}}"]  = D(DateTime.Today),
    };
}
