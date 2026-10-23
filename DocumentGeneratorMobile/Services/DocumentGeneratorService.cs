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
    public static List<string> CreateDocuments(DocumentDraft draft, AppSettings settings, GenerationMode mode)
    {
        TemplateManager.EnsureDefaultTemplates();

        var outputFolder = string.IsNullOrWhiteSpace(settings.OutputFolder)
            ? DocumentRepository.ResolveOutputFolder()
            : settings.OutputFolder;
        Directory.CreateDirectory(outputFolder);

        var created = new List<string>();

        if (mode is GenerationMode.Invoice or GenerationMode.Both)
        {
            var invoicePath = Path.Combine(outputFolder, $"Счёт № {SafeFileName(draft.DocumentNumber)}.docx");
            GenerateFromTemplate(TemplateManager.GetInvoiceTemplatePath(), invoicePath, draft, settings);
            created.Add(invoicePath);
        }

        if (mode is GenerationMode.Act or GenerationMode.Both)
        {
            var actPath = Path.Combine(outputFolder, $"Акт № {SafeFileName(draft.DocumentNumber)}.docx");
            GenerateFromTemplate(TemplateManager.GetActTemplatePath(), actPath, draft, settings);
            created.Add(actPath);
        }

        return created;
    }

    private static void GenerateFromTemplate(string templatePath, string outputPath, DocumentDraft draft, AppSettings settings)
    {
        var values = new Dictionary<string, string>
        {
            ["{{НомерДокумента}}"] = draft.DocumentNumber,
            ["{{ДатаДокумента}}"] = DateTime.Today.ToString("dd.MM.yyyy"),
            ["{{Отправитель}}"] = draft.Sender,
            ["{{ЮрАдрес}}"] = draft.LegalAddress,
            ["{{Реквизит1}}"] = string.IsNullOrWhiteSpace(settings.CompanyInn) ? "" : $"ИНН {settings.CompanyInn}",
            ["{{Реквизит2}}"] = string.IsNullOrWhiteSpace(settings.CompanyPhone) ? "" : $"Телефон {settings.CompanyPhone}",
            ["{{Реквизиты}}"] = string.Join(", ", new[]
            {
                string.IsNullOrWhiteSpace(settings.CompanyInn) ? "" : $"ИНН {settings.CompanyInn}",
                string.IsNullOrWhiteSpace(settings.CompanyPhone) ? "" : $"Телефон {settings.CompanyPhone}"
            }.Where(v => !string.IsNullOrWhiteSpace(v))),
            ["{{ИНН}}"] = settings.CompanyInn,
            ["{{КПП}}"] = "",
            ["{{ОГРН}}"] = "",
            ["{{НомерЗаявки}}"] = draft.RequestNumber,
            ["{{ДатаЗаявки}}"] = draft.RequestDate == default ? "" : draft.RequestDate.ToString("dd.MM.yyyy"),
            ["{{Заявка}}"] = string.IsNullOrWhiteSpace(draft.RequestNumber) ? "" : $"№ {draft.RequestNumber} от {draft.RequestDate:dd.MM.yyyy}",
            ["{{ПоЗаявке}}"] = string.IsNullOrWhiteSpace(draft.RequestNumber) ? "" : $"по заявке № {draft.RequestNumber} от {draft.RequestDate:dd.MM.yyyy}",
            ["{{ДатаПогрузки}}"] = draft.LoadingDate.ToString("dd.MM.yyyy"),
            ["{{МестоПогрузки}}"] = draft.LoadingPlace,
            ["{{ДатаВыгрузки}}"] = draft.UnloadingDate.ToString("dd.MM.yyyy"),
            ["{{МестоВыгрузки}}"] = draft.UnloadingPlace,
            ["{{Цена}}"] = draft.Price.ToString("0.##"),
            ["{{ЦенаСКопейками}}"] = draft.Price.ToString("0.00"),
            ["{{Рубли}}"] = ((int)Math.Truncate(draft.Price)).ToString(),
            ["{{Копейки}}"] = ((int)((draft.Price - Math.Truncate(draft.Price)) * 100)).ToString("00"),
            ["{{ИсполнительНазвание}}"] = settings.CompanyName,
            ["{{ИсполнительАдрес}}"] = settings.CompanyAddress,
            ["{{ИсполнительИНН}}"] = settings.CompanyInn,
            ["{{ИсполнительТелефон}}"] = settings.CompanyPhone,
            ["{{ИсполнительРеквизиты}}"] = string.Join(", ", new[]
            {
                string.IsNullOrWhiteSpace(settings.CompanyInn) ? "" : $"ИНН {settings.CompanyInn}",
                string.IsNullOrWhiteSpace(settings.CompanyAddress) ? "" : settings.CompanyAddress,
                string.IsNullOrWhiteSpace(settings.CompanyPhone) ? "" : $"тел. {settings.CompanyPhone}"
            }.Where(v => !string.IsNullOrWhiteSpace(v)))
        };

        File.Copy(templatePath, outputPath, overwrite: true);

        using var doc = WordprocessingDocument.Open(outputPath, true);
        var mainPart = doc.MainDocumentPart!;

        ReplaceIn(mainPart.Document.Body!, values);
        foreach (var header in mainPart.HeaderParts) ReplaceIn(header.Header, values);
        foreach (var footer in mainPart.FooterParts) ReplaceIn(footer.Footer, values);
        mainPart.Document.Save();
    }

    private static void ReplaceIn(OpenXmlElement root, IReadOnlyDictionary<string, string> values)
    {
        foreach (var paragraph in root.Descendants<Paragraph>())
        {
            var texts = paragraph.Descendants<Text>().ToList();
            if (texts.Count == 0) continue;

            var fullText = string.Concat(texts.Select(t => t.Text));
            foreach (var kvp in values) fullText = fullText.Replace(kvp.Key, kvp.Value);

            texts[0].Text = fullText;
            for (var i = 1; i < texts.Count; i++) texts[i].Text = string.Empty;
        }

        foreach (var table in root.Descendants<Table>())
        {
            foreach (var cell in table.Descendants<TableCell>())
            {
                foreach (var paragraph in cell.Descendants<Paragraph>())
                {
                    var texts = paragraph.Descendants<Text>().ToList();
                    if (texts.Count == 0) continue;

                    var fullText = string.Concat(texts.Select(t => t.Text));
                    foreach (var kvp in values) fullText = fullText.Replace(kvp.Key, kvp.Value);

                    texts[0].Text = fullText;
                    for (var i = 1; i < texts.Count; i++) texts[i].Text = string.Empty;
                }
            }
        }
    }

    private static string SafeFileName(string value)
    {
        var cleaned = value.Trim();
        if (string.IsNullOrWhiteSpace(cleaned)) return "Без_номера";
        return string.Concat(cleaned.Select(ch => Path.GetInvalidFileNameChars().Contains(ch) ? '_' : ch));
    }
}
