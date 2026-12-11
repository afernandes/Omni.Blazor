using Omni.Blazor.Models;

namespace Omni.Blazor.Tests.Utilities;

public sealed class CsvSafetyTests
{
    [Theory]
    [InlineData("=1+1")]
    [InlineData("+SUM(1)")]
    [InlineData("-cmd")]
    [InlineData(" @SUM(1)")]
    [InlineData("\tconteudo")]
    public void Prepare_TextoInterpretavelPorPlanilha_NeutralizaSemPerderConteudo(string value)
        => Assert.Equal("'" + value, CsvSafety.Prepare(value, CsvTextPolicy.SpreadsheetSafe));

    [Fact]
    public void Prepare_NumeroNegativo_PreservaTipoNumerico()
        => Assert.Equal("-12", CsvSafety.Prepare("-12", CsvTextPolicy.SpreadsheetSafe, numeric: true));

    [Fact]
    public void Prepare_PoliticaTextoExato_PreservaFormula()
        => Assert.Equal("=1+1", CsvSafety.Prepare("=1+1", CsvTextPolicy.PreserveText));
}
