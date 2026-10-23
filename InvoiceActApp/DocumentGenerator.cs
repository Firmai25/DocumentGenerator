using System.IO;
using System.Text.RegularExpressions;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;

namespace InvoiceActApp;

/// <summary>Заполняет Word-шаблон через Open XML SDK (установленный Word не нужен).</summary>
public static class DocumentGenerator
{
    private static readonly Regex Placeholder = new(@"\{\{[^{}]*\}\}", RegexOptions.Compiled);

    /// <summary>Заполняет шаблон и возвращает метки, оставшиеся без значения (чаще всего — опечатки в шаблоне).</summary>
    public static List<string> Fill(string templatePath, string outputPath, Dictionary<string, string> values)
    {
        File.Copy(templatePath, outputPath, overwrite: true);
        var left = new SortedSet<string>();

        using (var doc = WordprocessingDocument.Open(outputPath, true))
        {
            var main = doc.MainDocumentPart!;

            ReplaceIn(main.Document.Body!, values);
            foreach (var h in main.HeaderParts) ReplaceIn(h.Header, values);
            foreach (var f in main.FooterParts) ReplaceIn(f.Footer, values);

            CollectAll(main, left);
            main.Document.Save();
        }

        return left.ToList();
    }

    /// <summary>Все метки {{…}}, найденные в шаблоне (текст, таблицы, колонтитулы).</summary>
    public static List<string> FindPlaceholders(string path)
    {
        // Читаем через память: файл может быть открыт в Word
        var stream = new MemoryStream();
        using (var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            file.CopyTo(stream);
        stream.Position = 0;

        var found = new SortedSet<string>();
        using (var doc = WordprocessingDocument.Open(stream, false))
            CollectAll(doc.MainDocumentPart!, found);
        return found.ToList();
    }

    private static void CollectAll(MainDocumentPart main, ISet<string> into)
    {
        Collect(main.Document.Body!, into);
        foreach (var h in main.HeaderParts) Collect(h.Header, into);
        foreach (var f in main.FooterParts) Collect(f.Footer, into);
    }

    private static void Collect(OpenXmlElement root, ISet<string> into)
    {
        foreach (var p in root.Descendants<Paragraph>())
        {
            // Метка могла быть разбита Word на несколько кусков — собираем текст абзаца целиком
            var text = string.Concat(p.Descendants<Text>().Select(t => t.Text));
            foreach (Match m in Placeholder.Matches(text)) into.Add(m.Value);
        }
    }

    private static void ReplaceIn(OpenXmlElement root, Dictionary<string, string> values)
    {
        foreach (var p in root.Descendants<Paragraph>())
        {
            // 1) Простой случай: метка целиком в одном Text — форматирование сохраняется
            // Собираем Text один раз: перебор потомка меняется после каждого изменённого Text,
            // и при повторном обходе SDK выбрасывает InvalidOperationException
            foreach (var t in p.Descendants<Text>().ToList())
                foreach (var kv in values)
                    if (t.Text.Contains(kv.Key))
                    {
                        t.Text = t.Text.Replace(kv.Key, kv.Value);
                        t.Space = SpaceProcessingModeValues.Preserve;
                    }

            // 2) Word иногда режет метку на несколько кусков (runs) — склеиваем и заменяем
            var texts = p.Descendants<Text>().ToList();
            var full = string.Concat(texts.Select(t => t.Text));
            if (!full.Contains("{{")) continue;

            foreach (var kv in values) full = full.Replace(kv.Key, kv.Value);
            if (texts.Count == 0) continue;

            texts[0].Text = full;
            texts[0].Space = SpaceProcessingModeValues.Preserve;
            foreach (var t in texts.Skip(1)) t.Text = "";
        }
    }
}
