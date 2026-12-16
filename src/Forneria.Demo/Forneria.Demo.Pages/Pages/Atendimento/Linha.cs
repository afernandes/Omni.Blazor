namespace Forneria.Demo.Pages.Pages.Atendimento;

internal sealed record Linha(int Qty, string Name, decimal Price,
                    string StatusText, string StatusCls, Mod[] Mods);
