# 30 · Lotes 3 a 6 — resultados da auditoria

Execução local de 12/12/2026, Windows e SDK .NET 10.0.405. [Plano](28-plano-lotes-3-a-6.md) · [Roadmap](19-roadmap.md) · [Migração](29-contratos-e-migracao.md)

## Lote 3 · A10 e A09

**A10** — Os cinco testes iniciais falharam na versão anterior. Cada tentativa de inscrição agora tem identificador, callback e referência próprios. A liberação de uma tentativa antiga não remove a nova. A troca para consulta vazia desliga a escuta. A indisponibilidade do JS só permite nova tentativa em render posterior. A notificação do consumidor fica fora da captura de erros de conexão.

OmniMediaQueryTests cobre consultas A → vazio e A → B, descarte antes da resposta, resposta atrasada, evento da inscrição anterior, renderização condicional, seis breakpoints, callbacks, repetição e descarte sem módulo. A coleta dirigida registrou execução de 48/48 linhas instrumentadas de OmniMediaQuery.cs e 27/27 de MediaQuerySubscription.cs. AuditLifecycleBrowserTests mede o saldo de listeners de uma consulta identificada no navegador, que vai de um para zero.

**A09** — O relógio e o fuso de exibição são configuráveis. Às 01h UTC de 2 de janeiro, o mesmo instante corresponde às 22h de 1º de janeiro em UTC−03. A página de regressão mostra uma divisão de dia antes da troca para UTC e duas depois. O marcador passa de 44 px para 50 px. O teste também verifica o salto de 01h30 para 03h30 em Nova York em 8 de março de 2026. OmniChatTests e OmniGanttTests cobrem envio, preservação da data civil, agrupamento, cabeçalho e marcador. Os testes de navegador repetem o roteiro em Server e WASM.

**Revisão de arquitetura da etapa 7** — A inscrição JS ganhou um objeto com ciclo de vida próprio. O registro de campos continua em FormComponent, onde a troca de EditContext e a posse das mensagens já são conhecidas. A ordem das intenções de persistência permanece no grid e a falha de armazenamento no adaptador tipado. Unificar esses mecanismos exigiria misturar a identidade do campo, a sequência do grid e a duração do listener. FormBindingTests, DataGridPersistenceOrderTests e OmniMediaQueryTests verificam os limites separadamente.

## Lote 4 · A06, A14 e A16

**A06** — O catálogo tinha 24 componentes sem resumo. Em 23 havia comentário depois de uma diretiva genérica e em OmniStat faltava a descrição. O gerador ignora os ângulos das diretivas e mantém a precedência do XML. RazorScanTests, ManifestBuilderTests e a busca real por “character counter” no catálogo embutido do MCP cobrem extração, precedência e descoberta de OmniTextBox. As duas gerações produziram os mesmos hashes de docs/components.json, llms.txt e llms-full.txt. Os 216 resumos estão preenchidos.

**A14** — A navegação indica exemplos e a referência gerada conta tipos de componente. A página de Slider e Rating exercita duas APIs na mesma entrada. As capturas abaixo usam a mesma área da barra lateral em tela de 1366 × 900.

Idioma | Tema claro | Tema escuro
---|---|---
Português | [Antes](evidencias/lote4/antes-pt-BR-light.png) · [Depois](evidencias/lote4/depois-pt-BR-light.png) | [Antes](evidencias/lote4/antes-pt-BR-dark.png) · [Depois](evidencias/lote4/depois-pt-BR-dark.png)
Inglês | [Antes](evidencias/lote4/antes-en-US-light.png) · [Depois](evidencias/lote4/depois-en-US-light.png) | [Antes](evidencias/lote4/antes-en-US-dark.png) · [Depois](evidencias/lote4/depois-en-US-dark.png)

**A16** — A verificação reproduziu 21 diagnósticos de espaços e quatro de imports. O commit local 36ac837 corrige apenas os seis arquivos indicados. A CI compara a base do PR com HEAD no Linux, inclui arquivos C# adicionados, modificados ou renomeados e ignora exclusões. A verificação integral local retornou zero, com aviso de carregamento do workspace.

## Lote 5 · A15

Os identificadores das raízes ocupam a primeira faixa e os das folhas começam após a última raiz. A validação ocorre no setup, fora da medição. A opção --validate-hierarchy executa os dois tamanhos e injeta uma colisão que precisa ser recusada. Foram materializadas 100 e 1.000 linhas na expansão e na reconstrução. Consulte o [ensaio de controle](28-plano-lotes-3-a-6.md) e a [nova medição das oito combinações](../../benchmarks/README.md#datagrid-hierarchy). Tempos em processo servem para exploração. Um orçamento de latência exige nova coleta em agente dedicado.

## Lote 6 · A17

O script scripts/check_contracts.py compara a tag e o pacote publicados da versão 0.12.0 com o candidato, verifica APIs binárias e executa o consumidor antigo sem recompilação. A remoção intencional de Text em pacote descartável gerou CP0002. Os testes de scripts verificam remoção, mudança de default, evento, valor e remoção de token, além de edição apenas documental. A CI e o workflow de release foram configurados para preservar relatórios. O [guia de migração](29-contratos-e-migracao.md) descreve reprodução, política de revisão e exceções.

## Comandos principais

```powershell
dotnet build Omni.Blazor.slnx -c Release
dotnet test -c Release --no-build --filter "FullyQualifiedName!~PublishedRouteSweepBrowserTests"
dotnet format Omni.Blazor.slnx --no-restore --verify-no-changes
dotnet run --project tools/Omni.Blazor.ManifestGen -c Release --no-build
dotnet run --project benchmarks/Omni.Blazor.Benchmarks -c Release --no-build -- --validate-hierarchy
dotnet run --project benchmarks/Omni.Blazor.Benchmarks -c Release --no-build -- --filter "*DataGridHierarchy*" --job Short --inProcess
python -m unittest discover -s scripts/tests -p "test_*.py"
```

## Revisão do conjunto

- A01. FormBindingTests verifica em um único EditContext a sequência First → vazio → Second, duas notificações e a ausência das duas chaves após descarte.
- A02. Um ensaio adicional em Chromium mostrou perda de foco após Enter. O botão agora mantém a mesma identidade enquanto muda de ação e rótulo. AuditLifecycleBrowserTests cobre recolher com Enter e expandir com espaço no painel anterior horizontal e no seguinte vertical. A verificação de Home e End atingiu os extremos 0 e 100 no primeiro exemplo horizontal e 40 e 85 no vertical.
- A04. O teste adicional verifica o slider desabilitado em 4.5, fora da ordem de tabulação, e ignora a seta direita.
- As demais regressões de vínculo, acessibilidade, estado e exemplos constam dos [resultados do primeiro lote](25-resultado-lote-1.md) e do [segundo lote](27-resultado-lote-2.md).

## Evidências locais do candidato

A solução foi compilada em cópia isolada sobre 36ac837 com os arquivos locais de implementação e testes. O campo revision do relatório identifica a base Git dessa cópia. O SHA-256 identifica o pacote gerado com as alterações ainda sem commit. A conferência de hashes entre a área de trabalho e a cópia não encontrou diferenças nos arquivos de código e testes transferidos.

- Build Release com zero erros e 12 avisos de metadados Git e Source Link da cópia local. A formatação da solução saiu de 25 diagnósticos para zero. Os scripts de templates, segurança assíncrona, tokens e localização passaram. CLDR e recursos foram regenerados sem diferenças.
- Suíte principal com 2.821 aprovações, zero falhas e uma omissão por depender do artefato do Pages. São 2.609 testes da biblioteca, 34 do MCP, 64 do gerador, 40 de localização e 74 de navegador. A varredura PublishedRouteSweepBrowserTests foi separada. As repetições da matriz e as execuções de cobertura não entram nessa soma.
- Os 18 testes Python passaram, incluindo cinco de comparação de contratos. O [relatório de compatibilidade](evidencias/lotes3-6/contracts-0.12.0-to-0.12.1-alpha.0.13.json) do pacote local 0.12.1-alpha.0.13 tem 114 adições, nenhuma remoção nem alteração nos contratos comparados. As adições incluem nomes de componentes, seus membros e tokens. O ApiCompat retornou zero diagnósticos para o pacote candidato. Os identificadores de módulo do consumidor demonstram a troca da DLL.
- Foram verificados os seis pacotes locais pelos smokes de localização independente, Server, WASM, IA, JSON, PO e ferramenta MCP. A validação de IA é de consumo do pacote, sem chamada a provedor externo.
- [Contagens do benchmark](evidencias/lotes3-6/cardinalidade.txt) · [Cobertura por assembly](evidencias/lotes3-6/cobertura.txt).

Nenhum pacote foi enviado a um registro. A validação local não certifica o ambiente remoto de CI, a implantação, leitores de tela ou dispositivos físicos. A publicação local do WASM foi feita sem a carga opcional wasm-tools. A integração posterior ao PR #110 permanece local.

### Confirmações complementares

As 169 rotas de Pages e Wasm incluem a raiz `/`, já servida por `index.html`. O gerador escreve os outros 168 arquivos HTML. A conferência de `discover_routes` encontrou somente a raiz entre as exclusões de `write_route_pages`.

- A13. Em Development com ativação explícita e servidor em loopback, um PDF sintético retornou HTTP 200 após o envio e HTTP 404 na mesma URL após 605 segundos, com o mesmo processo ativo. [Resultado da expiração real](evidencias/lotes3-6/expiracao-upload.txt).
- Os sete assemblies passaram no mínimo de 80% de cobertura de linha. Omni.Blazor alcançou 82,42% (26.794 de 32.508).
- Dez casos de AuditLifecycleBrowserTests e ShowcaseAccessibilityBrowserTests passaram em cada execução adicional (Firefox e WebKit no Server, Chromium em WASM). O Server em Chromium integra a suíte principal.
- O candidato WASM preparado em /Omni.Blazor/ passou em 18 testes sem omissões, abrangendo GitHubPagesBrowserTests e os dois grupos acima. A publicação pré-renderizou 168 das 169 rotas descobertas. O teste de catálogo que dependia desse ambiente foi aprovado.
- Na cópia anterior ao ajuste final de foco do OmniSplitter, os 18 testes do site passaram em 12 min 9 s, incluindo navegação, acesso direto e recarga em PublishedRouteSweepBrowserTests. A execução de 18 testes no candidato final substituiu a varredura completa pelos dois novos casos de foco com teclado. As duas execuções têm casos em comum.
