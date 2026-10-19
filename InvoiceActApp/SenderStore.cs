using System.IO;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace InvoiceActApp;

/// <summary>Сохранённый отправитель: наименование, адрес и реквизиты.</summary>
public class SenderRecord
{
    public string Name { get; set; } = "";
    public string LegalAddress { get; set; } = "";
    public string Req1Type { get; set; } = "ИНН";
    public string Req1Value { get; set; } = "";
    public string Req2Type { get; set; } = "";
    public string Req2Value { get; set; } = "";
}

/// <summary>Хранит список отправителей в %AppData%\InvoiceActApp\senders.json.</summary>
public static class SenderStore
{
    private static readonly string FilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "InvoiceActApp", "senders.json");

    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping, // кириллица читается в файле как есть
    };

    public static List<SenderRecord> Load()
    {
        try
        {
            if (!File.Exists(FilePath)) return new();
            return JsonSerializer.Deserialize<List<SenderRecord>>(File.ReadAllText(FilePath), Options) ?? new();
        }
        catch
        {
            return new(); // повреждённый файл не должен ломать запуск
        }
    }

    public static void Save(List<SenderRecord> list)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        File.WriteAllText(FilePath, JsonSerializer.Serialize(list, Options));
    }
}
