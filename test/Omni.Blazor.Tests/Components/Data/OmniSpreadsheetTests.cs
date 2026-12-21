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

    [Fact]
    public async Task ReadOnly_EnabledAfterEdit_BlocksCommandsAndPasteWithoutDiscardingHistory()
    {
        var book = new Workbook();
        var sheet = book.Add("Budget", 4, 4);
        sheet.Set("A1", "7");
        var calls = 0;
        var cut = Render<OmniSpreadsheet>(p => p.Add(c => c.Book, book).Add(c => c.Changed, _ => calls++));
        var format = cut.FindComponent<OmniSelect<string>>().Instance.ValueChanged;
        cut.Find(".sheet-bar input").Input("stale");
        cut.Render(p => p.Add(c => c.ReadOnly, true));
        Assert.True(cut.Find(".sheet-bar input").HasAttribute("readonly"));
        Assert.True(cut.Find(".sheet-bar button").HasAttribute("disabled"));
        Assert.Single(cut.FindAll(".sheet-tools > button:not([disabled])"));
        var grid = cut.FindComponent<OmniDataGrid<int>>().Instance;
        Assert.False(grid.AllowCellEditing);
        Assert.Null(grid.ValidatePaste);
        await cut.InvokeAsync(() => format.InvokeAsync("P2"));
        await cut.InvokeAsync(() => grid.SelectRangeAsync(new(0, 1, 0, 1)));
        await cut.InvokeAsync(() => grid.PasteRangeAsync("42"));
        Assert.Equal("7", sheet.Display(new(0, 0)));
        Assert.True(sheet.CanUndo);
        Assert.Equal(0, calls);
        cut.Render(p => p.Add(c => c.ReadOnly, false));
        Assert.Equal("7", cut.Find(".sheet-bar input").GetAttribute("value"));
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void Render_IndependentBars_PreservesGrid(bool tools, bool formula)
    {
        var book = new Workbook();
        book.Add("A", 2, 2);
        var cut = Render<OmniSpreadsheet>(p => p.Add(c => c.Book, book)
            .Add(c => c.ShowToolbar, tools).Add(c => c.ShowFormulaBar, formula));
        Assert.Equal(tools, cut.FindAll(".sheet-tools").Count == 1);
        Assert.Equal(formula, cut.FindAll(".sheet-bar").Count == 1);
        Assert.True(cut.FindComponent<OmniDataGrid<int>>().Instance.AllowCellEditing);
    }

    [Fact]
    public void ProtectRange_OverlappingRules_RejectsWholeChangeAndPreservesOtherLocks()
    {
        var sheet = new Worksheet("Stock", 5, 5);
        sheet.Set("A1", "old");
        sheet.ProtectRow(1);
        sheet.ProtectColumn(2);
        SheetRegion region = new(new(1, 1), new(3, 3));
        sheet.ProtectRange(region);
        sheet.ProtectRow(1, false);
        Assert.True(sheet.CanEdit(new(1, 0)));
        Assert.False(sheet.CanEdit(new(1, 1)));
        Assert.Throws<InvalidOperationException>(() => sheet.Apply([(new(0, 0), "new"), (new(3, 3), "x")]));
        Assert.Equal("old", sheet.Raw(new(0, 0)));
        Assert.Throws<InvalidOperationException>(() => sheet.Format(new(3, 3), "N2"));
        sheet.ProtectRange(region, false);
        Assert.False(sheet.CanEdit(new(1, 2)));
        Assert.False(sheet.CanUndo);
        sheet.Merge(new(0, 0), 2);
        sheet.ProtectColumn(1);
        Assert.Throws<InvalidOperationException>(() => sheet.Merge(new(0, 0), 1));
        Assert.Equal(2, sheet.Span(new(0, 0)));
        Assert.Throws<ArgumentOutOfRangeException>(() => sheet.ProtectRow(5));
    }

    [Fact]
    public void SetValidation_ListsNumbersAndDates_ValidatesBeforeCommittingAnyCell()
    {
        var sheet = new Worksheet("Stock");
        sheet.SetValidation(new(new(0, 0), new(2, 0)), CellValidation.List(["A", "B"], "List", false));
        sheet.SetValidation(new(new(0, 1), new(2, 1)), CellValidation.Number(0, 12.5m, "Limit"));
        sheet.SetValidation(new(new(0, 2), new(2, 2)), CellValidation.Date(new(2024, 1, 1), new(2024, 12, 31), "Date"));
        sheet.Apply([(new(0, 0), "a"), (new(0, 1), "12.5"), (new(0, 2), "2024-02-29")]);
        Assert.Equal("List", sheet.Validate(new(1, 0), ""));
        Assert.Equal("List", sheet.Validate(new(1, 0), "X"));
        Assert.Null(sheet.Validate(new(1, 1), ""));
        Assert.Equal("Limit", sheet.Validate(new(1, 1), "=1+2"));
        Assert.Equal("Limit", sheet.Validate(new(1, 1), "12.51"));
        var error = Assert.Throws<InvalidOperationException>(() =>
            sheet.Apply([(new(0, 0), "B"), (new(0, 2), "2024-02-30")]));
        Assert.Equal("Date", error.Message);
        Assert.Equal("a", sheet.Raw(new(0, 0)));
    }

    [Fact]
    public void GetCellClass_FormulaChanges_ReevaluatesOverlappingStylesAfterUndo()
    {
        var sheet = new Worksheet("Budget") { ConditionalClass = (_, _) => "base" };
        SheetRegion range = new(new(0, 1), new(2, 1));
        sheet.SetConditionalClass(range, (_, value) => value is decimal n && n < 0 ? "negative" : null);
        sheet.Set("A1", "-2");
        sheet.Set("B1", "=A1*2");
        Assert.Equal("base", sheet.GetCellClass(new(0, 0)));
        Assert.Equal("base negative", sheet.GetCellClass(new(0, 1)));
        sheet.Set("A1", "2");
        Assert.Equal("base", sheet.GetCellClass(new(0, 1)));
        sheet.Undo();
        Assert.Equal("base negative", sheet.GetCellClass(new(0, 1)));
        sheet.SetConditionalClass(range, null);
        Assert.Equal("base", sheet.GetCellClass(new(0, 1)));
    }

    [Fact]
    public void FitContents_SparseMultilineAndLongValues_ClampsWidthAndSizesRows()
    {
        var sheet = new Worksheet("Plan");
        sheet.Set("B700", "one\ntwo");
        sheet.Set("C1", new string('x', 180));
        sheet.FitContents(2);
        Assert.Equal(720, sheet.ColumnWidth(2));
        Assert.Equal(120, sheet.ColumnWidth(1));
        Assert.Equal(62, sheet.RowHeight);
        sheet.ResizeRows(60);
        sheet.ResizeColumn(2, 140);
        Assert.Equal(60, sheet.RowHeight);
        Assert.Equal(140, sheet.ColumnWidth(2));
        Assert.Throws<ArgumentOutOfRangeException>(() => sheet.ResizeColumn(100, 60));
        Assert.Throws<ArgumentOutOfRangeException>(() => sheet.ResizeRows(0));
    }

    [Fact]
    public async Task ResizeColumnAsync_Enabled_UpdatesOnlyTheResizedDataColumn()
    {
        var book = new Workbook();
        var sheet = book.Add("Test", 5, 4);
        var cut = Render<OmniSpreadsheet>(p => p.Add(x => x.Book, book).Add(x => x.AllowResizing, true));
        var grid = cut.FindComponent<OmniDataGrid<int>>().Instance;
        await cut.InvokeAsync(() => grid.OnColumnResized(2, 178));
        Assert.Equal(178, sheet.ColumnWidth(1));
        Assert.Equal(120, sheet.ColumnWidth(0));
        cut.Render(p => p.Add(x => x.ReadOnly, true));
        Assert.False(grid.AllowColumnResize);
    }

    [Fact]
    public void Paste_OverlappingCut_ValidatesBeforeClearingAndUndoesInOneStep()
    {
        var sheet = new Worksheet("Move");
        sheet.Set("A1", "1");
        sheet.Set("B1", "2");
        var cut = sheet.Copy(new(new(0, 0), new(0, 1)), cut: true);
        sheet.Protect(new(0, 2));
        Assert.Throws<InvalidOperationException>(() => cut.Paste(new(0, 1)));
        Assert.Equal("1", sheet.Raw(new(0, 0)));
        sheet.Protect(new(0, 2), false);
        cut.Paste(new(0, 1));
        Assert.Equal("", sheet.Raw(new(0, 0)));
        Assert.Equal("1", sheet.Raw(new(0, 1)));
        Assert.Equal("2", sheet.Raw(new(0, 2)));
        Assert.Throws<InvalidOperationException>(() => cut.Paste(new(1, 0)));
        sheet.Undo();
        Assert.Equal("1", sheet.Raw(new(0, 0)));
        Assert.Equal("2", sheet.Raw(new(0, 1)));
        Assert.Equal("", sheet.Raw(new(0, 2)));
    }

    [Fact]
    public void Copy_ProtectedSource_TranslatesMixedReferencesWithoutRewritingOrigin()
    {
        var sheet = new Worksheet("Copy");
        sheet.Set("B1", "=A1+$A$1");
        sheet.Protect(new(0, 1));
        var copy = sheet.Copy(new(new(0, 1), new(0, 1)));
        copy.Paste(new(1, 2));
        Assert.Equal("=B2+$A$1", sheet.Raw(new(1, 2)));
        sheet.Fill(new(0, 1), new(1, 1));
        Assert.Equal("=A2+$A$1", sheet.Raw(new(1, 1)));
        Assert.Throws<InvalidOperationException>(() => sheet.Copy(new(new(0, 1), new(0, 1)), cut: true));
    }

    [Fact]
    public void Paste_ChangedCutSource_RejectsStaleSnapshot()
    {
        var sheet = new Worksheet("Stale");
        sheet.Set("A1", "old");
        var cut = sheet.Copy(new(new(0, 0), new(0, 0)), cut: true);
        sheet.Set("A1", "new");
        Assert.Throws<InvalidOperationException>(() => cut.Paste(new(0, 1)));
        Assert.Equal("new", sheet.Raw(new(0, 0)));
        Assert.Equal("", sheet.Raw(new(0, 1)));
    }

    [Theory]
    [InlineData("=IFERROR(1/0,42)", "42")]
    [InlineData("=IFERROR(42,1/0)", "42")]
    [InlineData("=IFERROR(1+,42)", "#VALUE!")]
    [InlineData("=IFERROR(D1,42)", "#CYCLE!")]
    [InlineData("=IFERROR(#REF!,42)", "42")]
    [InlineData("=XLOOKUP(9,A1:B1,B1:C1)", "#N/A")]
    [InlineData("=PRODUCT(A1:C1)", "12")]
    [InlineData("=COUNTA(A1:C1)", "2")]
    [InlineData("=COUNTBLANK(A1:C1)", "1")]
    [InlineData("=SIGN(-3)+INT(-1.1)", "-3")]
    [InlineData("=UPPER(TRIM(LOWER(\" Ab  Cd \")))", "AB CD")]
    [InlineData("=LEN(\"a\"\"b\")", "3")]
    [InlineData("=AVERAGE(C1:C1)", "#DIV/0!")]
    public void Value_ExtendedFunctions_PreservesShortCircuitAndErrors(string expression, string expected)
    {
        var sheet = new Worksheet("Functions");
        sheet.Set("A1", "3");
        sheet.Set("B1", "4");
        sheet.Set("D1", expression);
        Assert.Equal(expected, sheet.Display(new(0, 3)));
    }

    [Fact]
    public void Value_RepeatedFailedReference_RecoversAfterDependencyChanges()
    {
        var sheet = new Worksheet("Functions");
        sheet.Set("A1", "0");
        sheet.Set("B1", "=10/A1");
        sheet.Set("C1", "=IFERROR(B1,2)+IFERROR(B1,3)");
        Assert.Equal(5m, sheet.Value(new(0, 2)));
        sheet.Set("A1", "2");
        Assert.Equal(10m, sheet.Value(new(0, 2)));
    }

    [Fact]
    public void ReadXlsx_SparseLayout_RestoresDimensionsStylesAndHorizontalMerges()
    {
        var book = new Workbook();
        var sheet = book.Add("Layout", 50, 12);
        sheet.Set("A1", "=1/4");
        sheet.Format(new(0, 0), "P2");
        sheet.ResizeRows(60);
        sheet.ResizeColumn(2, 173);
        sheet.Merge(new(1, 1), 3);
        using var stream = new MemoryStream();
        WorkbookExchange.WriteXlsx(book, stream);
        stream.Position = 0;
        var copy = WorkbookExchange.ReadXlsx(stream).Sheets.Single();
        Assert.Equal((50, 12, 60, 173), (copy.Rows, copy.Columns, copy.RowHeight, copy.ColumnWidth(2)));
        Assert.Equal(3, copy.Span(new(1, 1)));
        Assert.Equal(0, copy.Span(new(1, 2)));
        Assert.Equal(sheet.Display(new(0, 0)), copy.Display(new(0, 0)));
        Assert.Equal("0.25", copy.Raw(new(0, 0)));
    }

    [Fact]
    public void Undo_ValidatorReplaced_DoesNotRestoreDisallowedInput()
    {
        var sheet = new Worksheet("Policy");
        sheet.Set("A1", "old");
        sheet.Set("A1", "new");
        sheet.Validator = (_, value) => value == "old" ? "blocked" : null;
        sheet.Undo();
        Assert.Equal("new", sheet.Raw(new(0, 0)));
        Assert.False(sheet.CanUndo);
    }

    [Fact]
    public void ReadXlsx_ExternalFormulaAndUntrustedLiteral_UsesOnlyCachedValueAndEscapesText()
    {
        var book = new Workbook();
        book.Add("External").Set("A1", "1");
        using var stream = new MemoryStream();
        WorkbookExchange.WriteXlsx(book, stream);
        stream.Position = 0;
        using (var zip = new System.IO.Compression.ZipArchive(stream, System.IO.Compression.ZipArchiveMode.Update, true))
        {
            const string path = "xl/worksheets/sheet1.xml";
            zip.GetEntry(path)!.Delete();
            using var writer = new StreamWriter(zip.CreateEntry(path).Open());
            writer.Write("""
                <worksheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main">
                  <sheetData><row r="1">
                    <c r="A1"><f>2+3</f><v>42</v></c>
                    <c r="B1" t="inlineStr"><is><t>=A1+1</t></is></c>
                  </row></sheetData>
                </worksheet>
                """);
        }
        stream.Position = 0;
        var copy = WorkbookExchange.ReadXlsx(stream).Sheets.Single();
        Assert.Equal("42", copy.Raw(new(0, 0)));
        Assert.Equal("'=A1+1", copy.Raw(new(0, 1)));
    }

    [Fact]
    public void Copy_MillionRowSheet_RejectsUnboundedRangeBeforeCollectingCells()
    {
        var sheet = new Worksheet("Sparse", 1000000, 100);
        sheet.ProtectColumn(99);
        Assert.False(sheet.CanEdit(new(999999, 99)));
        Assert.Throws<InvalidOperationException>(() => sheet.Copy(new(new(0, 0), new(999999, 0))));
        Assert.Throws<InvalidOperationException>(() => sheet.Fill(new(0, 0), new(999999, 0)));
        Assert.Empty(sheet.Used);
    }
}
