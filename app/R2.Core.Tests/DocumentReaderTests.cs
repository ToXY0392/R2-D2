using System.IO.Compression;
using R2.Core;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Fonts.Standard14Fonts;
using UglyToad.PdfPig.Writer;
using Xunit;

namespace R2.Core.Tests;

public sealed class DocumentReaderTests : IDisposable
{
    private readonly string _zone = Directory.CreateTempSubdirectory("r2docs-").FullName;

    public void Dispose() => Directory.Delete(_zone, recursive: true);

    private string Make(string name, params (string Entry, string Xml)[] entries)
    {
        var path = Path.Combine(_zone, name);
        using var zip = ZipFile.Open(path, ZipArchiveMode.Create);
        foreach (var (entry, xml) in entries)
        {
            using var writer = new StreamWriter(zip.CreateEntry(entry).Open());
            writer.Write(xml);
        }
        return path;
    }

    [Fact]
    public void Word_paragraphs_are_read()
    {
        var path = Make("a.docx", ("word/document.xml",
            """<w:document xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main"><w:body><w:p><w:r><w:t>Bon</w:t></w:r><w:r><w:t>jour</w:t></w:r></w:p><w:p><w:r><w:t>R2</w:t></w:r></w:p></w:body></w:document>"""));
        Assert.Equal("Bonjour\nR2", DocumentReader.Read(path, 100));
        Assert.Equal("Bon\n…(tronqué)", DocumentReader.Read(path, 3));
    }

    [Fact]
    public void Spreadsheet_cells_are_read()
    {
        var path = Make("a.xlsx",
            ("xl/workbook.xml", """<workbook xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main" xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships"><sheets><sheet name="Courses" r:id="rId1"/></sheets></workbook>"""),
            ("xl/_rels/workbook.xml.rels", """<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="rId1" Target="worksheets/sheet1.xml"/></Relationships>"""),
            ("xl/sharedStrings.xml", """<sst xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main"><si><t>pain</t></si></sst>"""),
            ("xl/worksheets/sheet1.xml", """<worksheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main"><sheetData><row><c t="s"><v>0</v></c><c><v>2</v></c></row></sheetData></worksheet>"""));
        Assert.Equal("Feuille : Courses\npain\t2", DocumentReader.Read(path, 100));
    }

    [Fact]
    public void Pdf_words_are_read()
    {
        var builder = new PdfDocumentBuilder();
        var page = builder.AddPage(PageSize.A4);
        page.AddText("Facture du mois", 12, new PdfPoint(50, 700), builder.AddStandard14Font(Standard14Font.Helvetica));
        var path = Path.Combine(_zone, "a.pdf");
        File.WriteAllBytes(path, builder.Build());
        Assert.Equal("Facture du mois", DocumentReader.Read(path, 100));
    }

    [Fact]
    public void A_damaged_pdf_is_refused()
    {
        var path = Path.Combine(_zone, "x.pdf");
        File.WriteAllText(path, "pas un PDF");
        Assert.Throws<FileRefusedException>(() => DocumentReader.Read(path, 100));
    }

    [Theory]
    [InlineData("pas une archive")]
    [InlineData("")]
    public void A_damaged_document_is_refused(string content)
    {
        var path = Path.Combine(_zone, "x.docx");
        File.WriteAllText(path, content);
        Assert.Throws<FileRefusedException>(() => DocumentReader.Read(path, 100));
    }

    [Fact]
    public void External_entities_are_refused()
    {
        var path = Make("x.docx", ("word/document.xml", """<!DOCTYPE a [<!ENTITY e SYSTEM "file:///c:/windows/win.ini">]><a>&e;</a>"""));
        Assert.Throws<FileRefusedException>(() => DocumentReader.Read(path, 100));
    }
}
