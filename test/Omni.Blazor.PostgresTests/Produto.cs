namespace Omni.Blazor.PostgresTests;

internal sealed record Produto(int Id, string Categoria, decimal Preco, bool Ativo, DateOnly Data);
