namespace DocumentGeneratorMobile.Models;

public class DocumentDraft
{
    public string DocumentNumber { get; set; } = "";
    public string Sender { get; set; } = "";
    public string LegalAddress { get; set; } = "";
    public string RequestNumber { get; set; } = "";
    public DateTime RequestDate { get; set; } = DateTime.Today;
    public DateTime LoadingDate { get; set; } = DateTime.Today;
    public string LoadingPlace { get; set; } = "";
    public DateTime UnloadingDate { get; set; } = DateTime.Today.AddDays(1);
    public string UnloadingPlace { get; set; } = "";
    public decimal Price { get; set; }
}

public class AppSettings
{
    public string CompanyName { get; set; } = "";
    public string CompanyAddress { get; set; } = "";
    public string CompanyInn { get; set; } = "";
    public string CompanyPhone { get; set; } = "";
    public string OutputFolder { get; set; } = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "DocumentGenerator");
}

public class GeneratedDocumentRecord
{
    public string FileName { get; set; } = "";
    public string FilePath { get; set; } = "";
    public string Number { get; set; } = "";
    public string Sender { get; set; } = "";
    public string Type { get; set; } = "Счёт";
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
