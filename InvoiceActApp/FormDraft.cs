using System.Text.Json.Serialization;

namespace InvoiceActApp;

/// <summary>Снимок формы «как есть» — в том числе наполовину заполненной.</summary>
public class FormDraft
{
    public string DocNumber { get; set; } = "";
    public string Sender { get; set; } = "";
    public string LegalAddress { get; set; } = "";
    public string Req1Type { get; set; } = "ИНН";
    public string Req1Value { get; set; } = "";
    public string Req2Type { get; set; } = "";
    public string Req2Value { get; set; } = "";
    public string RequestNumber { get; set; } = "";
    public DateTime? RequestDate { get; set; }
    public DateTime? LoadingDate { get; set; }
    public string LoadingPlace { get; set; } = "";
    public DateTime? UnloadingDate { get; set; }
    public string UnloadingPlace { get; set; } = "";
    public string Price { get; set; } = "";

    /// <summary>Пустая форма: ничего не введено (выбранные типы реквизитов не считаются).</summary>
    [JsonIgnore]
    public bool IsEmpty =>
        new[] { DocNumber, Sender, LegalAddress, Req1Value, Req2Value, RequestNumber,
                LoadingPlace, UnloadingPlace, Price }.All(string.IsNullOrWhiteSpace)
        && RequestDate is null && LoadingDate is null && UnloadingDate is null;
}
