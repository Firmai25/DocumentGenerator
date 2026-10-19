using System.IO;
using System.IO.Compression;
using System.Text.Json;

namespace InvoiceActApp;

/// <summary>Резервная копия: отправители, история, настройки и шаблоны Word — одним zip-файлом.</summary>
public static class BackupService
{
    private static readonly string[] JsonFiles = { "senders.json", "history.json", "settings.json" };
    private const string InvoiceEntry = "templates/invoice.docx"; // внутри архива имена латиницей — так надёжнее
    private const string ActEntry = "templates/act.docx";

    /// <summary>Сохраняет копию данных в zip. Возвращает число сохранённых файлов.</summary>
    public static int Create(string zipPath)
    {
        var files = new List<(string Source, string Entry)>();
        foreach (var f in JsonFiles) files.Add((Path.Combine(AppData.Dir, f), f));
        files.Add((TemplateStore.InvoicePath, InvoiceEntry));
        files.Add((TemplateStore.ActPath, ActEntry));
        files = files.Where(x => File.Exists(x.Source)).ToList();

        if (files.Count == 0)
            throw new InvalidOperationException("Пока нечего сохранять: отправители, история, настройки и шаблоны ещё не созданы.");

        if (File.Exists(zipPath)) File.Delete(zipPath);
        using var zip = ZipFile.Open(zipPath, ZipArchiveMode.Create);
        foreach (var (source, entry) in files)
            zip.CreateEntryFromFile(source, entry);
        return files.Count;
    }

    /// <summary>
    /// Восстанавливает данные из копии. Сначала всё проверяется и только потом записывается;
    /// перед заменой текущие данные сохраняются в папку Backups. Папка сохранения документов не переносится.
    /// </summary>
    public static void Restore(string zipPath)
    {
        using var zip = ZipFile.OpenRead(zipPath);

        var senders = Read<List<SenderRecord>>(zip, "senders.json");
        var history = Read<List<HistoryEntry>>(zip, "history.json");
        var settings = Read<AppSettings>(zip, "settings.json");
        var invoiceTpl = zip.GetEntry(InvoiceEntry);
        var actTpl = zip.GetEntry(ActEntry);

        if (senders is null && history is null && settings is null && invoiceTpl is null && actTpl is null)
            throw new InvalidDataException("Файл не похож на резервную копию программы: внутри нет нужных данных.");

        // Страховка: текущие данные кладём в Backups, чтобы восстановление можно было отменить
        var safety = Path.Combine(AppData.Dir, "Backups", $"before-restore-{DateTime.Now:yyyyMMdd-HHmmss}.zip");
        Directory.CreateDirectory(Path.GetDirectoryName(safety)!);
        try { Create(safety); }
        catch (InvalidOperationException) { /* текущих данных ещё нет */ }

        if (senders is not null) AppData.Save("senders.json", senders);
        if (history is not null) AppData.Save("history.json", history);
        if (settings is not null)
        {
            var current = AppSettings.Load();               // локальная папка сохранения остаётся как есть
            current.Own = settings.Own ?? new OwnCompany();  // переносим реквизиты и действие после создания
            current.AfterCreate = settings.AfterCreate;
            current.Layout = settings.Layout;
            current.Save();
        }

        Directory.CreateDirectory(TemplateStore.Dir);
        invoiceTpl?.ExtractToFile(TemplateStore.InvoicePath, overwrite: true);
        actTpl?.ExtractToFile(TemplateStore.ActPath, overwrite: true);
    }

    // ---------- Автоматическая копия ----------

    private const string AutoPrefix = "Счёт-и-акт-авто-";
    private const int AutoKeep = 8; // сколько последних автоматических копий хранить

    private static List<FileInfo> AutoFiles(string dir) =>
        Directory.Exists(dir) ? new DirectoryInfo(dir).GetFiles(AutoPrefix + "*.zip").ToList() : new();

    /// <summary>Время последней автоматической копии в папке или null, если их нет.</summary>
    public static DateTime? LastAuto(string dir) =>
        string.IsNullOrWhiteSpace(dir) || AutoFiles(dir) is not { Count: > 0 } files
            ? null
            : files.Max(f => f.LastWriteTime);

    /// <summary>Создаёт копию, если прошла неделя с последней; старые копии сверх лимита удаляет.</summary>
    public static void RunAuto(string dir)
    {
        if (string.IsNullOrWhiteSpace(dir)) return;
        if (LastAuto(dir) is { } last && DateTime.Now - last < TimeSpan.FromDays(7)) return;

        Directory.CreateDirectory(dir);
        Create(Path.Combine(dir, $"{AutoPrefix}{DateTime.Now:yyyy-MM-dd}.zip"));

        foreach (var old in AutoFiles(dir).OrderByDescending(f => f.LastWriteTime).Skip(AutoKeep))
        {
            try { old.Delete(); } catch { /* не критично */ }
        }
    }

    private static T? Read<T>(ZipArchive zip, string name) where T : class
    {
        var entry = zip.GetEntry(name);
        if (entry is null) return null;
        using var stream = entry.Open();
        return JsonSerializer.Deserialize<T>(stream);
    }
}
