# 14 · Dependências e distribuição

A solução usa .NET 10 e versões centralizadas. Em [pacotes](evidencias/pacotes.csv), 554 associações projeto/pacote correspondem a 123 combinações de nome e versão. A classificação direta usa PackageReference explícito no csproj. Imports comuns e implícitos ficam junto das transitivas. Para atualizações, preferir a classificação avaliada pelo CLI em [atualizações](evidencias/atualizacoes.csv).

- A consulta NuGet com transitivas retornou 22 projetos e nenhum registro de vulnerabilidade. O resultado é temporal e restrito às fontes consultadas.
- Há 85 combinações distintas de pacote, versão e candidata, 14 de nível superior. Entre elas, bibliotecas Microsoft 10 → 11, MinVer 7 → 8 e xUnit v3 3.2.2 → 4.0.4. Não misturar mudança de framework, runner e versionador. Verificar correções compatíveis dentro da linha suportada primeiro.
- Metadados nuspec indicam MIT em 98 combinações, Apache-2.0 em 15, BSD-3-Clause em seis, ISC em uma e MPL-2.0 em uma, Deque.AxeCore.Commons em testes. CommandLineParser e Microsoft.DotNet.PlatformAbstractions remetem a arquivos de licença nos benchmarks. Inventariar avisos do que realmente é redistribuído. O levantamento não é parecer jurídico nem verificação de abandono de cada mantenedor.

Omni.Blazor.csproj 60–65 mantém AngleSharp para análise HTML, Components.Authorization e Web para integração, SassCompiler privado para build. Preservar o parser. A dependência de IA permanece fora do núcleo. Medir custo efetivo no consumidor recortado antes de mover dependências para outros pacotes. O uso de abstrações de IA reduz vínculo direto com um provedor, sem homologar serviços externos.

## Empacotamento

O pack local gerou `AndersonN.Omni.Blazor.0.12.1-alpha.0.11.nupkg` de 1.476.056 bytes e snupkg de 1.093.867 bytes. DLL principal de 3.369.984 bytes. [Inventário por entrada](evidencias/distribuicao.csv) permite conferir XML, PDB, CSS e JS. Essa versão vem do MinVer local, sem publicação. Directory.Build.props habilita determinismo e Source Link. A origem local do clone impediu verificar a navegação até fontes remotas. Não assumir reprodutibilidade bit a bit a partir da propriedade.

## Compatibilidade

Comparar o próximo pacote com a última versão estável obtida da fonte oficial. Executar ApiCompat nos assemblies de referência e um app mínimo compilado contra a versão anterior. Separar relatório de assinatura, defaults de parâmetros, enums, evento disparado, CSS, Static Web Assets e ordem de foco. [Guia .NET de compatibilidade](https://learn.microsoft.com/en-us/dotnet/standard/library-guidance/breaking-changes). O smoke de consumo dos seis pacotes passou para localização independente, Server, WASM, IA, JSON, PO e MCP. Os dois projetos de smoke Native AOT foram publicados e executados em win-x64 com saída 0. A matriz Linux da CI não foi repetida. Não declarar compatibilidade binária ou Hybrid a partir de um build da solução.
