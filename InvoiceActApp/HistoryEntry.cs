using System.Globalization;
using System.Text.Json.Serialization;

namespace InvoiceActApp;

/// <summary>Одна запись истории: что создали, когда и с какими данными.</summary>
public class HistoryEntry
{
    private static readonly CultureInfo Ru = CultureInfo.GetCultureInfo("ru-RU");

    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTime CreatedAt { get; set; }
    public bool HasInvoice { get; set; }
    public bool HasAct { get; set; }
    public string InvoicePath { get; set; } = "";
    public string ActPath { get; set; } = "";
    public InvoiceData Data { get; set; } = new();

    // Поля для таблицы (в файл не сохраняются)
    [JsonIgnore] public string CreatedText => CreatedAt.ToString("dd.MM.yyyy HH:mm");
    [JsonIgnore] public string KindText => HasInvoice && HasAct ? "Счёт и акт" : HasInvoice ? "Счёт" : "Акт";
    [JsonIgnore] public string Number => Data.DocumentNumber;
    [JsonIgnore] public string Sender => Data.Sender;
    [JsonIgnore] public string PriceText => Data.Price.ToString("N2", Ru);
}

public static class HistoryStore
{
    private const int MaxEntries = 500;

    public static List<HistoryEntry> Load() => AppData.Load<List<HistoryEntry>>("history.json");

    public static void Save(List<HistoryEntry> list)
    {
        if (list.Count > MaxEntries) list.RemoveRange(0, list.Count - MaxEntries); // старые записи отбрасываем
        AppData.Save("history.json", list);
    }
}
