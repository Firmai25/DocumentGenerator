using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;

namespace DocumentGeneratorMobile.Services;

public static class TemplateManager
{
    public const string InvoiceTemplateName = "invoice_template.docx";
    public const string ActTemplateName = "act_template.docx";

    public static string TemplateFolder => Path.Combine(DocumentRepository.AppDataFolder, "Templates");

    public static void EnsureDefaultTemplates()
    {
        Directory.CreateDirectory(TemplateFolder);
        CreateDefaultIfMissing(InvoiceTemplateName, "СЧЁТ");
        CreateDefaultIfMissing(ActTemplateName, "АКТ");
    }

    public static string GetInvoiceTemplatePath() => Path.Combine(TemplateFolder, InvoiceTemplateName);
    public static string GetActTemplatePath() => Path.Combine(TemplateFolder, ActTemplateName);

    private static void CreateDefaultIfMissing(string fileName, string title)
    {
        var path = Path.Combine(TemplateFolder, fileName);
        if (File.Exists(path)) return;

        using var document = WordprocessingDocument.Create(path, WordprocessingDocumentType.Document);
        var mainPart = document.AddMainDocumentPart();
        mainPart.Document = new Document(new Body());
        var body = mainPart.Document.Body!;

        AddParagraph(body, title);
        AddParagraph(body, "{{НомерДокумента}}");
        AddParagraph(body, "{{ДатаДокумента}}");
        AddParagraph(body, "{{Отправитель}}");
        AddParagraph(body, "{{ЮрАдрес}}");
        AddParagraph(body, "{{Реквизиты}}");
        AddParagraph(body, "{{Заявка}}");
        AddParagraph(body, "{{ДатаПогрузки}} — {{МестоПогрузки}}");
        AddParagraph(body, "{{ДатаВыгрузки}} — {{МестоВыгрузки}}");
        AddParagraph(body, "{{Цена}} ₽");
        AddParagraph(body, "{{ИсполнительНазвание}}\n{{ИсполнительАдрес}}\n{{ИсполнительТелефон}}");

        mainPart.Document.Save();
    }

    private static void AddParagraph(Body body, string text)
    {
        var paragraph = new Paragraph();
        paragraph.Append(new Run(new Text(text)));
        body.Append(paragraph);
    }

    public static void ImportCustomTemplate(string filePath, string templateKind)
    {
        var target = templateKind == "act" ? GetActTemplatePath() : GetInvoiceTemplatePath();
        if (!File.Exists(filePath)) return;

        File.Copy(filePath, target, overwrite: true);
    }
}
