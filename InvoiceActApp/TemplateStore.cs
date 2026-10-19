using System.IO;

namespace InvoiceActApp;

/// <summary>
/// Шаблоны Word хранятся в папке данных программы (%AppData%\InvoiceActApp\Templates).
/// Поэтому путь к ним не нужен, а сами файлы переносятся вместе с резервной копией.
/// </summary>
public static class TemplateStore
{
    public static string Dir => Path.Combine(AppData.Dir, "Templates");
    public static string InvoicePath => Path.Combine(Dir, "Счёт.docx");
    public static string ActPath => Path.Combine(Dir, "Акт.docx");

    /// <summary>Копирует выбранный файл в папку данных как шаблон (старый заменяется).</summary>
    public static void Import(string source, string target)
    {
        if (string.Equals(Path.GetFullPath(source), Path.GetFullPath(target), StringComparison.OrdinalIgnoreCase))
            return; // выбрали уже загруженный шаблон
        Directory.CreateDirectory(Dir);
        File.Copy(source, target, overwrite: true);
    }

    /// <summary>
    /// Первый запуск версии с хранилищем шаблонов: подхватываем шаблоны по старым путям из настроек
    /// или из папки Templates рядом с программой. Возвращает true, если настройки изменились.
    /// </summary>
    public static bool MigrateFrom(AppSettings s)
    {
        var nearExe = Path.Combine(AppContext.BaseDirectory, "Templates");
        ImportIfMissing(InvoicePath, s.InvoiceTemplate, Path.Combine(nearExe, "Счёт.docx"));
        ImportIfMissing(ActPath, s.ActTemplate, Path.Combine(nearExe, "Акт.docx"));

        if (s.InvoiceTemplate is null && s.ActTemplate is null) return false;
        s.InvoiceTemplate = null; // старые пути больше не нужны
        s.ActTemplate = null;
        return true;
    }

    private static void ImportIfMissing(string target, string? legacyPath, string nearExePath)
    {
        if (File.Exists(target)) return;
        foreach (var candidate in new[] { legacyPath, nearExePath })
        {
            if (string.IsNullOrWhiteSpace(candidate) || !File.Exists(candidate)) continue;
            try { Import(candidate, target); return; }
            catch { /* пробуем следующий вариант */ }
        }
    }
}
