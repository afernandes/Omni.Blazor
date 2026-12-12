# 22 · Evidências e cobertura efetiva

## Ambiente e reprodutibilidade

Windows x64, SDK 10.0.405, Python 3.14.3, Node 26.13.0. Cópia local do commit do [inventário](02-inventario.md). A demonstração foi servida em loopback, ambiente Development. As sondas web bloquearam requisições para outras origens. A execução por Start-Process foi bloqueada pela política do ambiente. O host rodou em sessão dedicada e foi encerrado. Não houve publicação.

Verificação | Resultado | Como repetir na raiz da cópia
---|---|---
Build | 0 erros e 35 avisos. 23 CS1668 ligados à variável LIB local, 12 de origem Git e Source Link do clone local | `dotnet build -c Release`
Suíte padrão | 2.571 núcleo, 40 localização, 60 gerador, 33 MCP e 58 navegador aprovados, 1 omitido | `dotnet test -c Release --no-build --logger trx`
Cobertura | 7 assemblies passaram, núcleo 26.525/32.387 | Repetir etapas de cobertura em [.github/workflows/ci.yml](../../.github/workflows/ci.yml) linhas 68–84. [Saída](evidencias/gate.txt) e [recorte individual](evidencias/cobertura.csv).
Guards | check_template_code, check_async_safety, check_localization_literals e check_component_tokens com saída 0. Sete testes Python passaram | `python scripts/check_async_safety.py` e demais scripts nomeados. `python -m unittest discover -s scripts -p "test_*.py"`
Manifesto | 216 componentes, 73 APIs, sem diferença de conteúdo em git diff. Git avisou sobre normalização CRLF | `dotnet run --project tools/Omni.Blazor.ManifestGen -c Release --no-build` em cópia descartável
Formato | 25 diagnósticos em [formato.txt](evidencias/formato.txt), além de aviso de carregamento do workspace | `dotnet format --no-restore --verify-no-changes`. Repetir com diagnóstico detalhado se necessário.
NuGet | 22 projetos consultados, zero registros de vulnerabilidade retornados | `dotnet list package --vulnerable --include-transitive --format json` e variante --outdated
Pacotes | Seis pacotes locais, smoke aprovado para os sete contextos listados em [14](14-dependencias-e-distribuicao.md) | `dotnet pack <projeto> -c Release --no-build -o packs` em cada biblioteca e MCP, depois `python scripts/smoke_packages.py ./packs`
AOT | Omni.Localization.AotSmoke e Omni.Blazor.AotSmoke publicados e executados com saída 0. O segundo inclui sanitização HTML e persistência tipada de workflow | `dotnet publish test/<projeto> -c Release -r win-x64 -o native/<projeto>`. Executar o exe correspondente. LIB inválida removida apenas no subprocesso.
Desempenho | Oito casos, nenhuma extrapolação para tempo de tela | [Método e ressalvas](11-desempenho.md) e [resultados](evidencias/benchmark.md)

## Execuções de navegador

[Resultados derivados dos TRX](evidencias/testes.csv) incluem nome sem argumentos, estado e duração. results é a execução completa no Server com Chromium. Nela passaram também a navegação SPA e a carga direta com reload de PublishedRouteSweepBrowserTests. O caso Agent_catalog_ships_with_the_prepared_site exige o site preparado de Pages e foi omitido em execuções sem esse artefato.

A matriz adicional seguiu os filtros da CI, sem somá-la aos totais da execução completa. serverresults e wasmresults tiveram cada um 56 aprovações e uma omissão no Chromium. firefoxok e webkitok tiveram 11 aprovações cada em AuditEvolutionBrowserTests no Server. Na primeira tentativa faltaram as revisões exigidas dos motores, com 11 falhas de inicialização em cada suíte. A instalação do Playwright da solução em diretório temporário resolveu o problema. Para reproduzir usar playwright.ps1 install, definir OMNI_BROWSER_ENGINE e OMNI_BROWSER_HOST e executar dotnet test no projeto BrowserTests com o filtro da matriz.

## Auditoria adicional

- [Sondas A01, A11 e A12 e teclado](evidencias/experimentos.md). Os dois testes bUnit foram incluídos apenas na cópia, fora do conjunto que determina a baseline. A11 foi executado em Node com storage simulado. A12 inspecionou o envio ao interop, sem afirmar leitura real de outro circuito.
- [Procedimento reproduzível de navegador](evidencias/reproducao-web.md). [Resumo das 600 leituras](evidencias/rotas.csv), [rodada inicial](evidencias/rotas.jsonl) e [contraprova](evidencias/cruzamento.jsonl). Todas as leituras com HTTP 200. As esperas de 600 e 180 ms não garantem estabilização de todo dado assíncrono. O axe foi limitado a main, com tags WCAG A/AA. Não cobre diálogos fechados, navegação externa ao escopo ou estados não criados.
- 20 imagens JPEG. Dez de entrada e dez após rolagem dirigida. Exemplos selecionados em [07](07-ui-ux.md). Marcadores gerados pelo Blazor nos seletores podem mudar entre execuções. Buscar rota, classe e regra para reproduzir.
- A matriz liga 214 componentes a 130 das 150 rotas varridas. OmniPaneToolbar e OmniSplitAsideLabel apontam a /cadastros/categorias, aberta em sondagem distinta, sem axe. Presença na rota não comprova que cada componente ou estado foi montado.

## Limites

A inspeção automatizada cobre o inventário versionado. A revisão manual foi orientada por risco e pelas falhas reproduzidas. Não foi feita revisão humana linha a linha de todos os arquivos, nem inspeção visual de todos os estados de cada componente. Sem validação assistiva física, carga multiusuário, publicação remota, comparação com binário anterior ou piloto Hybrid. [Pendências e reprodução](23-progresso.md).
