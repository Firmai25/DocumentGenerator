using System.Text.Json;
using DocumentGeneratorMobile.Models;

namespace DocumentGeneratorMobile.Services;

public static class DocumentRepository
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    public static string AppDataFolder => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DocumentGeneratorMobile");
    public static string DraftFile => Path.Combine(AppDataFolder, "draft.json");
    public static string SettingsFile => Path.Combine(AppDataFolder, "settings.json");
    public static string HistoryFile => Path.Combine(AppDataFolder, "history.json");

    static DocumentRepository()
    {
        Directory.CreateDirectory(AppDataFolder);
    }

    public static DocumentDraft LoadDraft()
    {
        if (!File.Exists(DraftFile)) return new DocumentDraft();
        try
        {
            var text = File.ReadAllText(DraftFile);
            return JsonSerializer.Deserialize<DocumentDraft>(text, Options) ?? new DocumentDraft();
        }
        catch
        {
            return new DocumentDraft();
        }
    }

    public static void SaveDraft(DocumentDraft draft)
    {
        File.WriteAllText(DraftFile, JsonSerializer.Serialize(draft, Options));
    }

    public static AppSettings LoadSettings()
    {
        if (!File.Exists(SettingsFile)) return new AppSettings();
        try
        {
            var text = File.ReadAllText(SettingsFile);
            return JsonSerializer.Deserialize<AppSettings>(text, Options) ?? new AppSettings();
        }
        catch
        {
            return new AppSettings();
        }
    }

    public static void SaveSettings(AppSettings settings)
    {
        File.WriteAllText(SettingsFile, JsonSerializer.Serialize(settings, Options));
    }

    public static List<GeneratedDocumentRecord> LoadHistory()
    {
        if (!File.Exists(HistoryFile)) return new List<GeneratedDocumentRecord>();
        try
        {
            var text = File.ReadAllText(HistoryFile);
            return JsonSerializer.Deserialize<List<GeneratedDocumentRecord>>(text, Options) ?? new List<GeneratedDocumentRecord>();
        }
        catch
        {
            return new List<GeneratedDocumentRecord>();
        }
    }

    public static void SaveHistory(List<GeneratedDocumentRecord> history)
    {
        File.WriteAllText(HistoryFile, JsonSerializer.Serialize(history, Options));
    }

    public static string ResolveOutputFolder()
    {
        var folder = LoadSettings().OutputFolder;
        var finalFolder = string.IsNullOrWhiteSpace(folder)
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "DocumentGenerator")
            : folder;

        Directory.CreateDirectory(finalFolder);
        return finalFolder;
    }
}
