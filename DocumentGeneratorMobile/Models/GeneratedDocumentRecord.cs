namespace DocumentGeneratorMobile.Models;

public class GeneratedDocumentRecord
{
    public string FileName { get; set; } = "";
    public string FilePath { get; set; } = "";
    public string Number { get; set; } = "";
    public string Sender { get; set; } = "";
    public string Type { get; set; } = "Счёт";
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
