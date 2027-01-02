namespace Omni.Blazor.Tests.Components.Forms;

public sealed class ComplexFormModel
{
    public int Pais { get; set; } = 1;
    public int Estado { get; set; } = 2;
    public int Cidade { get; set; } = 3;
    public FormFlowModel Cliente { get; set; } = new();
    public List<FormFlowModel> Contatos { get; set; } = [];
}
