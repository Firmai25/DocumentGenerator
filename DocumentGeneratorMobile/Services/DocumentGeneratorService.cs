using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;

namespace DocumentGeneratorMobile;

public static class DocumentGeneratorService
{
    public static string CreateDocument(DocumentDraft draft)
    {
        var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "DocumentGenerator");
        Directory.CreateDirectory(dir);

        var fileName = $"Счёт № {Safe(draft.DocumentNumber)}.docx";
        var filePath = Path.Combine(dir, fileName);

        using var doc = WordprocessingDocument.Create(filePath, WordprocessingDocumentType.Document);
        var mainPart = doc.AddMainDocumentPart();
        mainPart.Document = new Document(new Body());

        var body = mainPart.Document.Body!;

        AddParagraph(body, "СЧЁТ");
        AddParagraph(body, $"Номер: {draft.DocumentNumber}");
        AddParagraph(body, $"Отправитель: {draft.Sender}");
        AddParagraph(body, $"Юридический адрес: {draft.LegalAddress}");
        AddParagraph(body, $"Заявка: {draft.RequestNumber} от {draft.RequestDate:dd.MM.yyyy}");
        AddParagraph(body, $"Погрузка: {draft.LoadingDate:dd.MM.yyyy} — {draft.LoadingPlace}");
        AddParagraph(body, $"Выгрузка: {draft.UnloadingDate:dd.MM.yyyy} — {draft.UnloadingPlace}");
        AddParagraph(body, $"Сумма: {draft.Price:N2} ₽");
        AddParagraph(body, "Сформировано в приложении Document Generator Mobile.");

        mainPart.Document.Save();
        return filePath;
    }

    private static void AddParagraph(Body body, string text)
    {
        var paragraph = new Paragraph();
        paragraph.Append(new Run(new Text(text)));
        body.Append(paragraph);
    }

    private static string Safe(string value)
    {
        var cleaned = value.Trim();
        if (string.IsNullOrWhiteSpace(cleaned)) return "Без_номера";
        return string.Concat(cleaned.Select(ch => Path.GetInvalidFileNameChars().Contains(ch) ? '_' : ch));
    }
}
