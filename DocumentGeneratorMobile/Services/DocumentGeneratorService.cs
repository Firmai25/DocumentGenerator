using DocumentGeneratorMobile.Models;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;

namespace DocumentGeneratorMobile.Services;

public enum GenerationMode
{
    Invoice,
    Act,
    Both
}

public static class DocumentGeneratorService
{
    public static List<string> CreateDocuments(DocumentDraft draft, GenerationMode mode)
    {
        var outputFolder = DocumentRepository.ResolveOutputFolder();
        var created = new List<string>();

        if (mode is GenerationMode.Invoice or GenerationMode.Both)
        {
            var invoicePath = Path.Combine(outputFolder, $"Счёт № {Safe(draft.DocumentNumber)}.docx");
            BuildDocument(invoicePath, draft, "Счёт");
            created.Add(invoicePath);
        }

        if (mode is GenerationMode.Act or GenerationMode.Both)
        {
            var actPath = Path.Combine(outputFolder, $"Акт № {Safe(draft.DocumentNumber)}.docx");
            BuildDocument(actPath, draft, "Акт");
            created.Add(actPath);
        }

        return created;
    }

    private static void BuildDocument(string path, DocumentDraft draft, string type)
    {
        using var doc = WordprocessingDocument.Create(path, WordprocessingDocumentType.Document);
        var mainPart = doc.AddMainDocumentPart();
        mainPart.Document = new Document(new Body());

        var body = mainPart.Document.Body!;
        AddParagraph(body, type.ToUpperInvariant());
        AddParagraph(body, $"Номер документа: {draft.DocumentNumber}");
        AddParagraph(body, $"Отправитель: {draft.Sender}");
        AddParagraph(body, $"Юридический адрес: {draft.LegalAddress}");
        AddParagraph(body, $"Номер заявки: {draft.RequestNumber} от {draft.RequestDate:dd.MM.yyyy}");
        AddParagraph(body, $"Погрузка: {draft.LoadingDate:dd.MM.yyyy} — {draft.LoadingPlace}");
        AddParagraph(body, $"Выгрузка: {draft.UnloadingDate:dd.MM.yyyy} — {draft.UnloadingPlace}");
        AddParagraph(body, $"Цена: {draft.Price:N2} ₽");
        AddParagraph(body, $"Дата создания: {DateTime.Now:dd.MM.yyyy HH:mm}");
        AddParagraph(body, "Сформировано в приложении Document Generator Mobile.");

        mainPart.Document.Save();
    }

    private static void AddParagraph(Body body, string text)
    {
        var paragraph = new Paragraph();
        var run = new Run(new Text(text));
        paragraph.Append(run);
        body.Append(paragraph);
    }

    private static string Safe(string value)
    {
        var cleaned = value.Trim();
        if (string.IsNullOrWhiteSpace(cleaned)) return "Без_номера";
        return string.Concat(cleaned.Select(ch => Path.GetInvalidFileNameChars().Contains(ch) ? '_' : ch));
    }
}
