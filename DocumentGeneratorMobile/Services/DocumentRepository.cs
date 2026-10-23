using DocumentGeneratorMobile.Models;
using System.Text.Json;
using Microsoft.Maui.Storage;

namespace DocumentGeneratorMobile.Services;

public static class DocumentRepository
{
    private const string DraftKey = "document_draft";
    private const string SettingsKey = "app_settings";
    private const string HistoryKey = "generated_history";

    public static DocumentDraft LoadDraft()
    {
        var raw = Preferences.Get(DraftKey, string.Empty);
        if (string.IsNullOrWhiteSpace(raw)) return new DocumentDraft();

        try
        {
            return JsonSerializer.Deserialize<DocumentDraft>(raw) ?? new DocumentDraft();
        }
        catch
        {
            return new DocumentDraft();
        }
    }

    public static void SaveDraft(DocumentDraft draft)
    {
        Preferences.Set(DraftKey, JsonSerializer.Serialize(draft));
    }

    public static AppSettings LoadSettings()
    {
        var raw = Preferences.Get(SettingsKey, string.Empty);
        if (string.IsNullOrWhiteSpace(raw)) return new AppSettings();

        try
        {
            return JsonSerializer.Deserialize<AppSettings>(raw) ?? new AppSettings();
        }
        catch
        {
            return new AppSettings();
        }
    }

    public static void SaveSettings(AppSettings settings)
    {
        Preferences.Set(SettingsKey, JsonSerializer.Serialize(settings));
    }

    public static List<GeneratedDocumentRecord> LoadHistory()
    {
        var raw = Preferences.Get(HistoryKey, string.Empty);
        if (string.IsNullOrWhiteSpace(raw)) return new List<GeneratedDocumentRecord>();

        try
        {
            return JsonSerializer.Deserialize<List<GeneratedDocumentRecord>>(raw) ?? new List<GeneratedDocumentRecord>();
        }
        catch
        {
            return new List<GeneratedDocumentRecord>();
        }
    }

    public static void SaveHistory(List<GeneratedDocumentRecord> history)
    {
        Preferences.Set(HistoryKey, JsonSerializer.Serialize(history));
    }

    public static string ResolveOutputFolder()
    {
        var settings = LoadSettings();
        var folder = string.IsNullOrWhiteSpace(settings.OutputFolder)
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "DocumentGenerator")
            : settings.OutputFolder;

        Directory.CreateDirectory(folder);
        return folder;
    }
}
