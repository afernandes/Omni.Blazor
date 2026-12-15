# 124 · Confiabilidade da busca na paleta de comandos

A revisão da biblioteca começou pela seleção de comandos durante buscas assíncronas. Base de reprodução em `main` no commit `6339f8a`. O lote 123 permanece separado. A expansão do Playground está pausada e a página sinaliza que a cobertura das prévias é parcial.

## Defeitos reproduzidos

1. Buscar “a” retorna “Arquivar”. Ao digitar “b” e pressionar Enter antes da resposta, a paleta executava “Arquivar”. Agora a mudança de consulta descarta os resultados remotos anteriores antes de recalcular a seleção. Comandos locais compatíveis continuam disponíveis.
2. Uma busca antiga falhava depois de a mais recente retornar “Buscar”. A próxima renderização perdia “Buscar”. Agora apenas a operação atual pode publicar resultados e finalizar o indicador de carregamento.

O cancelamento interrompe a espera antes da consulta e invalida respostas pendentes. O contrato público de `CommandSource` não recebe token. O provedor pode continuar trabalhando após a troca de consulta. Falhas da busca atual geram aviso no log e preservam os resultados locais.

## Regressão

Os dois cenários falharam antes da correção nos [testes da paleta](../../test/Omni.Blazor.Tests/Components/Overlay/OmniCommandPaletteTests.cs). A suíte também cobre sucesso tardio e falha da busca atual.

- `dotnet test test/Omni.Blazor.Tests -c Release --no-restore` passou nos 2.709 testes.
- `dotnet build src/Forneria.Demo/Forneria.Demo -c Release --no-restore` terminou sem erros nem avisos.
- `dotnet test test/Omni.Blazor.BrowserTests -c Release --no-restore --filter "FullyQualifiedName~Open_ConstructionNotice|FullyQualifiedName~CommandPalette"` passou em três cenários Server com Chromium. O aviso foi verificado nos temas claro e escuro. As condições de corrida foram exercitadas com bUnit.
