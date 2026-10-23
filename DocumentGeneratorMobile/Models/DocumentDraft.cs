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
