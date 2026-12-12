# 27 · Resultado do segundo lote

Base 33fc5ac · Windows · .NET 10 · [Plano aprovado](26-plano-implementacao-lote-2.md) · [Roadmap](19-roadmap.md)

## Regressões

Execute os filtros abaixo na base com os testes novos e depois com a implementação. Antes da correção, quatro casos bUnit e três de navegador falharam. A matriz final inclui verificações adicionais de avaliação e rótulos externos.

ID | Reprodução anterior | Resultado e teste
---|---|---
A03 | Múltiplas paradas de Tab, painéis ausentes e seta direita sem efeito | OmniTabsTests cobre remoção, IDs, montagem sob demanda e callback único. ShowcaseAccessibilityBrowserTests verifica foco, setas com retorno circular, Home, End, Enter, espaço e saída para o painel. Há um painel por aba. Automações devem selecionar o painel visível ou usar aria-controls.
A04 | Imagem com atributos de slider e separador decimal inadequado em pt-BR | OmniRatingTests cobre pt-BR, en-US, troca de modo e nome explícito. ShowcaseAccessibilityBrowserTests verifica a imagem com axe e a resposta do slider a Home e seta direita.
A05 | Indicadores sem nome acessível | Os exemplos identificam cada operação. OmniProgressCircularTests cobre AriaLabel e aria-labelledby nos dois modos. ShowcaseAccessibilityBrowserTests confere os nomes computados e os seis blocos de código. O consumidor continua responsável por informar a operação.
A08 | A área rolável não oferecia uma parada explícita identificada | ShowcaseAccessibilityBrowserTests verifica a região nomeada a 360 px, rolagem até o fim com setas, saída com Tab e remoção da parada a 1600 px. O elemento da demo desconecta o ResizeObserver ao sair do DOM.

## Comparação visual

Cenário | Claro | Escuro
---|---|---
Seta direita em Detalhes, antes da ativação de Histórico | [Antes](evidencias/lote2/antes-tabs-light.png) · [Depois](evidencias/lote2/depois-tabs-light.png) | [Antes](evidencias/lote2/antes-tabs-dark.png) · [Depois](evidencias/lote2/depois-tabs-dark.png)
Tabela da API a 360 px, posição inicial e coluna Descrição após rolagem com teclado | [Antes](evidencias/lote2/antes-progress-circular-light.png) · [Depois](evidencias/lote2/depois-progress-circular-light.png) | [Antes](evidencias/lote2/antes-progress-circular-dark.png) · [Depois](evidencias/lote2/depois-progress-circular-dark.png)

## Reprodução local

```powershell
dotnet build -c Release
dotnet test test/Omni.Blazor.Tests -c Release --no-build --filter "FullyQualifiedName~OmniTabsTests|FullyQualifiedName~OmniRatingTests|FullyQualifiedName~OmniProgressCircularTests"
dotnet test test/Omni.Blazor.BrowserTests -c Release --no-build --filter "FullyQualifiedName~ShowcaseAccessibilityBrowserTests"
dotnet test -c Release --no-build --filter "FullyQualifiedName!~PublishedRouteSweepBrowserTests"
```

Para alternar o navegador, usar OMNI_BROWSER_ENGINE com chromium, firefox ou webkit. OMNI_BROWSER_HOST seleciona server ou wasm. Os motores do Playwright precisam estar instalados.

A compilação em cópia isolada teve zero erros e 12 avisos de metadados Git e Source Link. Os 59 casos dirigidos de componente passaram. A geração do manifesto manteve os 216 componentes e 73 APIs de configuração sem diferenças nos artefatos. As verificações de templates, segurança assíncrona, tokens e localização passaram.

A suíte ampliada teve 2.791 aprovações, zero falhas e um caso ignorado. Foram 2.590 testes da biblioteca, 33 do MCP, 40 de localização, 60 do gerador e 68 de navegador. Os quatro testes de navegador do lote passaram em Server com Chromium, Firefox e WebKit e em WASM com Chromium. As repetições da matriz não entram no total.

O caso ignorado depende do site preparado para GitHub Pages. A varredura PublishedRouteSweepBrowserTests ficou fora desta execução. A alteração na matriz da CI ainda não foi executada no GitHub. Não houve homologação com leitor de tela ou dispositivo físico.

## Verificação complementar do site preparado · 12/12/2026

Na mesma cópia do lote 2, a publicação local Release do Forneria.Demo.Wasm foi preparada em /Omni.Blazor/ com llms.txt, llms-full.txt e docs/components.json. O script prepare_github_pages.py pré-renderizou 168 das 169 rotas descobertas. O SDK informou que a carga wasm-tools estava ausente, portanto a publicação não usou as otimizações dessa carga.

Com OMNI_BROWSER_HOST=wasm, OMNI_BROWSER_PATH_BASE=/Omni.Blazor e OMNI_BROWSER_STATIC_ROOT apontando para a pasta wwwroot preparada, o filtro abaixo passou em Chromium com 14 aprovações, zero falhas e zero casos ignorados em 8 min 50 s.

```powershell
dotnet test test/Omni.Blazor.BrowserTests -c Release --no-build --filter "FullyQualifiedName~GitHubPagesBrowserTests|FullyQualifiedName~PublishedRouteSweepBrowserTests|FullyQualifiedName~ShowcaseAccessibilityBrowserTests"
```

A execução cobre o catálogo do agente, a navegação e a carga direta com recarga das rotas. Ela complementa o teste ignorado e a varredura excluída da suíte anterior. Os totais não são somados pois há casos repetidos. O teste foi local, sem implantação.
