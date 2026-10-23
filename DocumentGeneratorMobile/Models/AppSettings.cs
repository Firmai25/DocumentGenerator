namespace DocumentGeneratorMobile.Models;

public class AppSettings
{
    public string CompanyName { get; set; } = "";
    public string CompanyAddress { get; set; } = "";
    public string CompanyInn { get; set; } = "";
    public string CompanyPhone { get; set; } = "";
    public string OutputFolder { get; set; } = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "DocumentGenerator");
}
