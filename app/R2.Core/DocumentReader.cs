using System.IO.Compression;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using UglyToad.PdfPig;

namespace R2.Core;

/// <summary>Text of a PDF, DOCX or XLSX document, read without Office and without running anything in it.</summary>
public static class DocumentReader
{
    private const long MaxFileBytes = 20 * 1024 * 1024;
    private const long MaxXmlCharacters = 10_000_000;

    private static readonly XNamespace Word = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";
    private static readonly XNamespace Sheet = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    private static readonly XNamespace Relation = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";

    public static string Read(string path, int limit)
    {
        if (new FileInfo(path).Length > MaxFileBytes) throw new FileRefusedException("Document trop volumineux : limite de 20 Mo.");
        if (Path.GetExtension(path).Equals(".pdf", StringComparison.OrdinalIgnoreCase)) return ReadPdf(path, limit);
        try
        {
            using var zip = ZipFile.OpenRead(path);
            var text = new StringBuilder();
            if (Path.GetExtension(path).Equals(".docx", StringComparison.OrdinalIgnoreCase)) ReadWord(zip, text, limit);
            else ReadSheets(zip, text, limit);
            return text.Length > limit ? text.ToString(0, limit) + "\n…(tronqué)" : text.ToString().TrimEnd();
        }
        catch (Exception e) when (e is InvalidDataException or XmlException)
        {
            throw new FileRefusedException("Document illisible ou abîmé.");
        }
    }

    private static string ReadPdf(string path, int limit)
    {
        var text = new StringBuilder();
        try
        {
            using var pdf = PdfDocument.Open(path);
            foreach (var page in pdf.GetPages())
            {
                text.AppendJoin(' ', page.GetWords().Select(w => w.Text)).Append('\n');
                if (text.Length > limit) break;
            }
        }
        // The library raises many exception types on a damaged or protected file.
        catch (Exception e) when (e is not OutOfMemoryException)
        {
            throw new FileRefusedException("PDF illisible, abîmé ou protégé par un mot de passe.");
        }
        if (string.IsNullOrWhiteSpace(text.ToString())) return "(Aucun texte : ce PDF ne contient que des images.)";
        return text.Length > limit ? text.ToString(0, limit) + "\n…(tronqué)" : text.ToString().TrimEnd();
    }

    private static void ReadWord(ZipArchive zip, StringBuilder text, int limit)
    {
        foreach (var paragraph in Xml(zip, "word/document.xml").Descendants(Word + "p"))
        {
            foreach (var part in paragraph.Descendants())
            {
                if (part.Name == Word + "t") text.Append(part.Value);
                else if (part.Name == Word + "tab") text.Append('\t');
                else if (part.Name == Word + "br") text.Append('\n');
            }
            text.Append('\n');
            if (text.Length > limit) return;
        }
    }

    private static void ReadSheets(ZipArchive zip, StringBuilder text, int limit)
    {
        var shared = zip.GetEntry("xl/sharedStrings.xml") is null ? []
            : Xml(zip, "xl/sharedStrings.xml").Root!.Elements(Sheet + "si").Select(Text).ToList();
        var targets = Xml(zip, "xl/_rels/workbook.xml.rels").Root!.Elements()
            .ToDictionary(r => (string?)r.Attribute("Id") ?? "", r => (string?)r.Attribute("Target") ?? "");
        foreach (var sheet in Xml(zip, "xl/workbook.xml").Descendants(Sheet + "sheet"))
        {
            if (!targets.TryGetValue((string?)sheet.Attribute(Relation + "id") ?? "", out var target)) continue;
            target = target.TrimStart('/');
            text.Append("Feuille : ").Append((string?)sheet.Attribute("name")).Append('\n');
            foreach (var row in Xml(zip, target.StartsWith("xl/") ? target : "xl/" + target).Descendants(Sheet + "row"))
            {
                var cells = row.Elements(Sheet + "c").Select(cell => (string?)cell.Attribute("t") switch
                {
                    "s" => int.TryParse(cell.Element(Sheet + "v")?.Value, out var i) && i >= 0 && i < shared.Count ? shared[i] : "",
                    "inlineStr" => cell.Element(Sheet + "is") is { } inline ? Text(inline) : "",
                    _ => cell.Element(Sheet + "v")?.Value ?? ""
                });
                text.Append(string.Join('\t', cells)).Append('\n');
                if (text.Length > limit) return;
            }
        }
    }

    // A shared or inline string: plain, or made of formatted runs. Phonetic guides are left out.
    private static string Text(XElement item) =>
        string.Concat(item.Elements(Sheet + "t").Concat(item.Elements(Sheet + "r").Elements(Sheet + "t")).Select(t => t.Value));

    // No DTD and a size limit: a document is untrusted input.
    private static XDocument Xml(ZipArchive zip, string name)
    {
        var entry = zip.GetEntry(name) ?? throw new FileRefusedException("Document incomplet.");
        using var stream = entry.Open();
        using var reader = XmlReader.Create(stream, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, MaxCharactersInDocument = MaxXmlCharacters });
        return XDocument.Load(reader, LoadOptions.PreserveWhitespace);
    }
}
