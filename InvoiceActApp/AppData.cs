using System.IO;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace InvoiceActApp;

/// <summary>Чтение и запись JSON-файлов в %AppData%\InvoiceActApp.</summary>
public static class AppData
{
    public static readonly string Dir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "InvoiceActApp");

    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    public static T Load<T>(string fileName) where T : new()
    {
        try
        {
            var path = Path.Combine(Dir, fileName);
            return File.Exists(path)
                ? JsonSerializer.Deserialize<T>(File.ReadAllText(path), Options) ?? new T()
                : new T();
        }
        catch
        {
            return new T(); // повреждённый файл не должен ломать запуск
        }
    }

    public static void Delete(string fileName)
    {
        var path = Path.Combine(Dir, fileName);
        if (File.Exists(path)) File.Delete(path);
    }

    public static void Save<T>(string fileName, T value)
    {
        Directory.CreateDirectory(Dir);
        File.WriteAllText(Path.Combine(Dir, fileName), JsonSerializer.Serialize(value, Options));
    }
}
