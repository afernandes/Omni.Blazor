using Omni.Blazor.Components;
using Omni.Blazor.Spreadsheet;

namespace Omni.Blazor.Tests.Components.Data;

public sealed class OmniSpreadsheetTests : TestContextBase
{
    [Fact]
    public void WriteXlsx_SparseOutOfOrderCells_WritesOrderedRowsAndEscapedText()
    {
        var book = new Workbook();
        var sheet = book.Add("Itens");
        sheet.Set("C10", "9.50");
        sheet.Set("B2", " B & <A> ");
        sheet.Set("A2", "1");
        using var stream = new MemoryStream();
        WorkbookExchange.WriteXlsx(book, stream);
        stream.Position = 0;
        using var zip = new System.IO.Compression.ZipArchive(stream);
        using var entry = zip.GetEntry("xl/worksheets/sheet1.xml")!.Open();
        var document = System.Xml.Linq.XDocument.Load(entry);
        var ns = document.Root!.Name.Namespace;
        Assert.Equal(["2", "10"], document.Descendants(ns + "row").Select(x => x.Attribute("r")!.Value));
        Assert.Equal(["A2", "B2", "C10"], document.Descendants(ns + "c").Select(x => x.Attribute("r")!.Value));
        Assert.Equal(" B & <A> ", document.Descendants(ns + "t").Single().Value);
    }

    [Theory]
    [InlineData("SUM(A1:B1)", "12")]
    [InlineData("AVERAGE(A1:B1)", "6")]
    [InlineData("COUNT(A1:B1)", "2")]
    [InlineData("MIN(A1:B1)", "2")]
    [InlineData("MAX(A1:B1)", "10")]
    [InlineData("ROUND(2.345,2)", "2.34")]
    [InlineData("ABS(-3)+MOD(5,2)", "4")]
    [InlineData("IF(AND(A1>1,NOT(FALSE)),\"sim\",\"não\")", "sim")]
    [InlineData("OR(FALSE,TRUE)", "True")]
    [InlineData("COUNTIF(A1:B1,2)", "1")]
    [InlineData("SUMIF(A1:B1,10)", "10")]
    [InlineData("VLOOKUP(2,A1:B1,2)", "10")]
    [InlineData("XLOOKUP(10,A1:B1,B1:C1)", "7")]
    [InlineData("CONCAT(LEFT(\"abc\",1),RIGHT(\"abc\",1),LEN(\"abc\"))", "ac3")]
    [InlineData("YEAR(DATE(2026,1,1))+MONTH(DATE(2026,1,1))+DAY(DATE(2026,1,1))", "2028")]
    [InlineData("IF(TRUE,42,1/0)", "42")]
    [InlineData("IF(FALSE,D1,IF(TRUE,7,1/0))", "7")]
    [InlineData("IF(FALSE,1,1/0)", "#DIV/0!")]
    [InlineData("IF(TRUE,1,2+)", "#VALUE!")]
    [InlineData("IF(TRUE,1,2,3)", "#VALUE!")]
    [InlineData("1/0", "#DIV/0!")]
    [InlineData("D1", "#CYCLE!")]
    [InlineData("UNKNOWN(2)", "#VALUE!")]
    [InlineData("SUM(A1:Z1000)", "#VALUE!")]
    public void Calculate_Formula_ResolvesOrReturnsError(string formula, string expected)
    {
        var sheet = new Worksheet("Test");
        sheet.Apply([(new(0, 0), "2"), (new(0, 1), "10"), (new(0, 2), "7"), (new(0, 3), "=" + formula)]);
        Assert.Equal(expected, Convert.ToString(sheet.Value(new(0, 3)), System.Globalization.CultureInfo.InvariantCulture));
    }

    [Fact]
    public void Apply_ConditionalDependencyChanges_RecalculatesSelectedBranch()
    {
        var sheet = new Worksheet("Test");
        CellAddress result = new(0, 2);
        sheet.Apply([(new(0, 0), "0"), (new(0, 1), "5"), (result, "=IF(A1=0,0,B1/A1)")]);
        Assert.Equal(0m, sheet.Value(result));
        sheet.Apply([(new(0, 0), "2")]);
        Assert.Equal(2.5m, sheet.Value(result));
        sheet.Apply([(new(0, 1), "8")]);
        Assert.Equal(4m, sheet.Value(result));
    }

    [Fact]
    public void Fill_DependenciesAndProtection_UpdatesOnlyValidBatches()
    {
        var sheet = new Worksheet("Test");
        sheet.Set("A1", "2");
        sheet.Set("A2", "5");
        sheet.Set("B1", "=A1*$A$1");
        sheet.Fill(new(0, 1), new(1, 1));
        Assert.Equal(10m, sheet.Value(new(1, 1)));
        sheet.Set("A1", "3");
        Assert.Equal(15m, sheet.Value(new(1, 1)));
        sheet.Undo();
        Assert.Equal(10m, sheet.Value(new(1, 1)));
        sheet.Redo();
        sheet.Protect(new(1, 1));
        Assert.False(sheet.CanUndo);
        sheet.Undo();
        Assert.Equal(15m, sheet.Value(new(1, 1)));
        Assert.Throws<InvalidOperationException>(() => sheet.Apply([(new(0, 0), "4"), (new(1, 1), "1")]));
        Assert.Equal(15m, sheet.Value(new(1, 1)));
        sheet.Merge(new(0, 2), 3);
        Assert.Throws<InvalidOperationException>(() => sheet.Set("D1", "covered"));
        sheet.Merge(new(0, 2), 1);
        Assert.Equal(1, sheet.Span(new(0, 3)));
    }

    [Fact]
    public void WriteXlsx_LogicalResults_UsesNativeBooleansAndImportsAsText()
    {
        var book = new Workbook();
        var sheet = book.Add("Logical");
        sheet.Set("A1", "=2>1");
        sheet.Set("B1", "=1>2");
        using var stream = new MemoryStream();
        WorkbookExchange.WriteXlsx(book, stream);
        stream.Position = 0;
        using (var archive = new System.IO.Compression.ZipArchive(stream, System.IO.Compression.ZipArchiveMode.Read, leaveOpen: true))
        {
            using var part = archive.Entries.Single(e => e.FullName.StartsWith("xl/worksheets/", StringComparison.Ordinal)).Open();
            var xml = System.Xml.Linq.XElement.Load(part);
            var cells = xml.Descendants(xml.Name.Namespace + "c").ToArray();
            Assert.Equal(2, cells.Length);
            Assert.All(cells, cell => Assert.Equal("b", (string?)cell.Attribute("t")));
            Assert.Equal("1", cells[0].Value);
            Assert.Equal("0", cells[1].Value);
        }
        stream.Position = 0;
        var copy = WorkbookExchange.ReadXlsx(stream).Sheets.Single();
        Assert.Equal(bool.TrueString, copy.Raw(new(0, 0)));
        Assert.Equal(bool.FalseString, copy.Raw(new(0, 1)));
    }

    [Fact]
    public void ToCsv_SparseSheet_PreservesEmptyFieldsAndDecimalPrecision()
    {
        var sheet = new Workbook().Add("Sparse", 1000, 100);
        sheet.Set("CV1000", "=1/8");
        var start = GC.GetAllocatedBytesForCurrentThread();
        var text = WorkbookExchange.ToCsv(sheet);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - start;
        Assert.Equal(301005, text.Length);
        Assert.EndsWith("\"\",\"0.125\"\r\n", text);
        Assert.True(allocated < 5_000_000, $"Allocated {allocated} bytes");
    }

    [Fact]
    public void Exchange_TwoSheetsAndCsv_TransfersValuesAndEscapesUntrustedText()
    {
        var book = new Workbook();
        book.Add("One").Set("A1", "=2*3");
        book.Add("Two").Set("C2", "a,b");
        using var stream = new MemoryStream();
        WorkbookExchange.WriteXlsx(book, stream);
        stream.Position = 0;
        var copy = WorkbookExchange.ReadXlsx(stream);
        Assert.Equal(6m, copy.Sheets[0].Value(new(0, 0)));
        Assert.Equal("a,b", copy.Sheets[1].Raw(new(1, 2)));
        var csv = WorkbookExchange.FromCsv(WorkbookExchange.ToCsv(copy.Sheets[1]), "CSV");
        Assert.Equal("a,b", csv.Raw(new(1, 2)));
        Assert.Equal("'=1+1", WorkbookExchange.FromCsv("=1+1", "Text").Raw(new(0, 0)));
    }

    [Fact]
    public async Task Render_FormulaBarAndSheetSwitch_UpdatesCurrentSheet()
    {
        var book = new Workbook();
        var sheet = book.Add("One", 12, 6);
        book.Add("Two").Set("A1", "next");
        var cut = Render<OmniSpreadsheet>(p => p.Add(c => c.Book, book)
            .Add(c => c.Class, "custom").Add(c => c.Style, "width:100%").AddUnmatched("data-sheet", "demo"));
        Assert.Contains("width:100%", cut.Find(".custom[data-sheet=demo]").GetAttribute("style"));
        cut.Find(".sheet-bar input").Input("=1+1");
        cut.Find(".sheet-bar button").Click();
        Assert.Equal(2m, sheet.Value(new(0, 0)));
        Assert.Empty(cut.FindAll(".sheet-tools select"));
        var formats = cut.FindComponent<OmniSelect<string>>();
        await cut.InvokeAsync(() => formats.Instance.ValueChanged.InvokeAsync("P2"));
        Assert.Equal("P2", formats.Instance.Value);
        var sheets = cut.FindComponent<OmniSelect<int>>();
        await cut.InvokeAsync(() => sheets.Instance.ValueChanged.InvokeAsync(1));
        Assert.Equal("G", formats.Instance.Value);
        Assert.Equal("next", cut.Find("output").TextContent);
    }
}
