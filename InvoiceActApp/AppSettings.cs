using System.IO;
using System.Text.Json.Serialization;

namespace InvoiceActApp;

/// <summary>Что делать после создания документов.</summary>
public enum AfterCreate { Ask, Open, Print, Nothing }

/// <summary>Как раскладывать готовые документы по подпапкам.</summary>
public enum FolderLayout { Flat, Year, YearMonth, Sender }

/// <summary>Реквизиты вашей организации — подставляются в шаблоны метками {{Исполнитель…}}.</summary>
public class OwnCompany
{
    public string Name { get; set; } = "";
    public string Address { get; set; } = "";
    public string Inn { get; set; } = "";
    public string Kpp { get; set; } = "";
    public string Ogrn { get; set; } = "";
    public string Bank { get; set; } = "";
    public string Bik { get; set; } = "";
    public string Account { get; set; } = "";
    public string CorrAccount { get; set; } = "";
    public string Director { get; set; } = "";
    public string Phone { get; set; } = "";

    public Dictionary<string, string> ToPlaceholders() => new()
    {
        ["{{ИсполнительНазвание}}"]     = Name,
        ["{{ИсполнительАдрес}}"]        = Address,
        ["{{ИсполнительИНН}}"]          = Inn,
        ["{{ИсполнительКПП}}"]          = Kpp,
        ["{{ИсполнительОГРН}}"]         = Ogrn,
        ["{{ИсполнительБанк}}"]         = Bank,
        ["{{ИсполнительБИК}}"]          = Bik,
        ["{{ИсполнительРС}}"]           = Account,
        ["{{ИсполнительКС}}"]           = CorrAccount,
        ["{{ИсполнительРуководитель}}"] = Director,
        ["{{ИсполнительТелефон}}"]      = Phone,
        // «ИНН 1234567890, КПП 123456789, ОГРН …» — только заполненные
        ["{{ИсполнительРеквизиты}}"] = string.Join(", ", new[]
        {
            Inn != "" ? $"ИНН {Inn}" : "",
            Kpp != "" ? $"КПП {Kpp}" : "",
            Ogrn != "" ? $"ОГРН {Ogrn}" : "",
        }.Where(x => x != "")),
    };
}

public class AppSettings
{
    public string OutputDir { get; set; } = DefaultOutputDir;
    public AfterCreate AfterCreate { get; set; } = AfterCreate.Ask;
    public OwnCompany Own { get; set; } = new();
    public FolderLayout Layout { get; set; } = FolderLayout.Flat;

    // Автоматическая резервная копия: раз в неделю при закрытии программы
    public bool AutoBackupEnabled { get; set; }
    public string AutoBackupDir { get; set; } = "";

    // Устаревшие поля (пути к шаблонам из прошлых версий). Читаются один раз,
    // чтобы перенести шаблоны в папку данных, и в файл больше не записываются.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? InvoiceTemplate { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? ActTemplate { get; set; }

    public static string DefaultOutputDir =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Счета и акты");

    public static AppSettings Load()
    {
        var s = AppData.Load<AppSettings>("settings.json");
        if (string.IsNullOrWhiteSpace(s.OutputDir)) s.OutputDir = DefaultOutputDir;
        s.Own ??= new OwnCompany();
        return s;
    }

    public void Save() => AppData.Save("settings.json", this);
}
