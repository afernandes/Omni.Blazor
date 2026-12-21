using Omni.Blazor.Spreadsheet;

namespace Omni.Blazor.Tests.Components.Data;

public sealed class SpreadsheetEvolutionTests
{
    [Fact]
    public void Apply_SparseCapacity_RejectsOverflowAndReleasesErasedCells()
    {
        var sheet = new Worksheet("Large", 1000000);
        for (int offset = 0; offset < Worksheet.MaxStoredCells; offset += Worksheet.MaxBatchCells)
            sheet.Apply(Enumerable.Range(offset, Worksheet.MaxBatchCells).Select(i => (new CellAddress(i, 0), "1")));
        Assert.Throws<ArgumentOutOfRangeException>(() => sheet.Set("B1", "overflow"));
        sheet.Apply([(new(0, 0), ""), (new(999999, 1), "last")]);
        Assert.Equal(Worksheet.MaxStoredCells, sheet.Used.Count());
        sheet.Undo();
        Assert.Equal("1", sheet.Raw(new(0, 0)));
        Assert.Empty(sheet.Raw(new(999999, 1)));
        sheet.Redo();
        Assert.Equal("last", sheet.Raw(new(999999, 1)));
        Assert.Throws<ArgumentOutOfRangeException>(() => sheet.Apply(
            Enumerable.Range(0, 10001).Select(i => (new CellAddress(i, 0), ""))));
    }

    [Fact]
    public void Value_ExternalReferences_TracksRangesBranchesAndCycles()
    {
        var book = new Workbook();
        var totals = book.Add("Totals");
        totals.Set("A1", "=IFERROR(SUM('D''Água 1'!A1:A2),-1)");
        Assert.Equal(-1m, totals.Value(new(0, 0)));
        var data = book.Add("D'Água 1");
        data.Set("A1", "2");
        data.Set("A2", "5");
        var summary = book.Add("Summary");
        summary.Set("A1", "=totals!A1*2");
        Assert.Equal(14m, summary.Value(new(0, 0)));
        data.Set("A1", "3");
        Assert.Equal(16m, summary.Value(new(0, 0)));
        data.Undo();
        Assert.Equal(14m, summary.Value(new(0, 0)));
        data.Set("A2", "=Summary!A1");
        Assert.Equal("#CYCLE!", totals.Value(new(0, 0)));
        data.Set("A2", "8");
        Assert.Equal(20m, summary.Value(new(0, 0)));
    }

    [Fact]
    public void Value_SwitchingBranches_TracksOnlyCurrentSources()
    {
        var sheet = new Worksheet("Branches");
        sheet.Set("A1", "1");
        sheet.Set("B1", "2");
        sheet.Set("C1", "=IF(A1=1,B1,D1)");
        Assert.Equal(2m, sheet.Value(new(0, 2)));
        sheet.Set("A1", "0");
        sheet.Set("D1", "7");
        Assert.Equal(7m, sheet.Value(new(0, 2)));
        sheet.Set("B1", "=C1");
        Assert.Equal(7m, sheet.Value(new(0, 1)));
        sheet.Set("D1", "10");
        Assert.Equal(10m, sheet.Value(new(0, 1)));
    }

    [Fact]
    public void PasteInto_CrossSheetCut_ValidatesBothSidesAndCoordinatesHistory()
    {
        var book = new Workbook();
        var source = book.Add("A");
        var target = book.Add("B");
        source.Set("A1", "10");
        var cut = source.Copy(new(new(0, 0), new(0, 0)), true);
        target.ProtectRow(0);
        Assert.Throws<InvalidOperationException>(() => cut.PasteInto(target, new(0, 1)));
        Assert.Equal("10", source.Raw(new(0, 0)));
        target.ProtectRow(0, false);
        cut.PasteInto(target, new(0, 1));
        Assert.Empty(source.Raw(new(0, 0)));
        Assert.Equal("10", target.Raw(new(0, 1)));
        target.Set("A1", "independent");
        Assert.False(source.CanUndo);
        target.Undo();
        source.Undo();
        Assert.Equal("10", source.Raw(new(0, 0)));
        Assert.Empty(target.Raw(new(0, 1)));
        target.Redo();
        Assert.Equal("10", target.Raw(new(0, 1)));
        source.ProtectRow(0);
        Assert.False(target.CanUndo);
    }

    [Fact]
    public void PasteInto_QualifiedCopy_PreservesSheetNamesAndAbsoluteReferences()
    {
        var book = new Workbook();
        var source = book.Add("A1");
        var target = book.Add("B");
        source.Set("A1", "=A1!B1+'A1'!$B$1");
        source.Set("B1", "2");
        source.Set("B2", "3");
        var copy = source.Copy(new(new(0, 0), new(0, 0)));
        copy.PasteInto(target, new(1, 0));
        Assert.Equal("=A1!B2+'A1'!$B$1", target.Raw(new(1, 0)));
        Assert.Equal(5m, target.Value(new(1, 0)));
        Assert.Throws<InvalidOperationException>(() => copy.PasteInto(new Worksheet("Other"), new(1, 0)));
    }

    [Theory]
    [InlineData(false, true, "6")]
    [InlineData(true, false, "6")]
    [InlineData(true, true, "=Data!A1*2")]
    public void ReadXlsx_FormulaExchange_RequiresBothOptIns(bool write, bool read, string expected)
    {
        var book = new Workbook();
        book.Add("Data").Set("A1", "3");
        var sheet = book.Add("Report");
        sheet.Set("A1", "=Data!A1*2");
        sheet.Set("A2", "=IF(TRUE,7,WEBSERVICE(\"url\"))");
        sheet.Set("A3", "=IF(TRUE,8,'[file]Other'!A1)");
        using var stream = new MemoryStream();
        WorkbookExchange.WriteXlsx(book, stream, write);
        stream.Position = 0;
        var copy = WorkbookExchange.ReadXlsx(stream, read);
        Assert.Equal(expected, copy.Sheets[1].Raw(new(0, 0)));
        Assert.Equal("7", copy.Sheets[1].Raw(new(1, 0)));
        Assert.Equal("8", copy.Sheets[1].Raw(new(2, 0)));
        copy.Sheets[0].Set("A1", "4");
        Assert.Equal(write && read ? 8m : 6m, copy.Sheets[1].Value(new(0, 0)));
    }

    [Fact]
    public void WriteXlsx_DatesAndNumberStyles_PreservesTypedValuesAndDisplay()
    {
        var book = new Workbook();
        var sheet = book.Add("Dates");
        sheet.Set("A1", "2024-02-29");
        sheet.Set("B1", "=YEAR(A1)");
        Assert.Equal("#VALUE!", sheet.Value(new(0, 1)));
        sheet.Format(new(0, 0), "D");
        Assert.Equal(2024m, sheet.Value(new(0, 1)));
        foreach (var (index, format) in new[] { (2, "P0"), (3, "N0"), (4, "F2") })
        {
            sheet.Set(CellAddress.Letter(index) + "1", "0.125");
            sheet.Format(new(0, index), format);
        }
        using var data = new MemoryStream();
        WorkbookExchange.WriteXlsx(book, data, true);
        data.Position = 0;
        var restored = WorkbookExchange.ReadXlsx(data, true).Sheets.Single();
        Assert.Equal(new DateOnly(2024, 2, 29), restored.Value(new(0, 0)));
        for (int column = 0; column < 5; column++)
            Assert.Equal(sheet.Display(new(0, column)), restored.Display(new(0, column)));
    }
}
