# 02 · Inventário e limites

Referência em 11/12/2026, commit `3a9499bd3f5e87e1d29accb0f43514201cc6b9f7`. Cópia Git local limpa de main, sem quatro imagens não rastreadas do diretório de uploads. O escopo reproduz o código versionado. Não inclui binários de builds anteriores nem conteúdo local de usuários.

## Onde consultar

- [Mapa de arquivos](evidencias/arquivos.csv) com 1.384 caminhos, 1.330 classificados por texto e os demais por metadados. [Projetos](evidencias/projetos.csv) traz SDK e arestas de referência. [Serviços e infraestrutura](evidencias/servicos.csv) classifica 162 arquivos C# fora de Components nas bibliotecas, inclusive modelos, utilitários, localização, consumo de recursos e indícios de controle de vida útil.
- [Matriz](20-matriz-de-componentes.md) e [dependências e testes](evidencias/interacoes.csv) cruzam as 216 entradas. São 166 classificadas como componente, 36 como entrada, oito validadores, cinco hosts e uma configuração. Role do catálogo e herança têm funções distintas. Há 31 derivados diretos reportados de FormComponent, 102 de OmniComponent, 73 com filhos, sete de ComponentBase e três de OmniPivotFieldBase.
- [Contratos](evidencias/contratos.csv) contém 2.487 parâmetros, 272 eventos e 212 slots, contando herdados por componente. [Manifesto](../components.json) inclui 73 APIs de configuração, enums e descrições. [Índice do código](evidencias/declaracoes.csv) contém 5.751 linhas candidatas, incluindo tipos internos, membros públicos e ferramentas. A extração por linha pode omitir assinaturas multilinha e membros gerados. Não constitui comparação binária.
- [Dependências resolvidas](evidencias/pacotes.csv), [candidatas a atualização](evidencias/atualizacoes.csv) e [conteúdo dos pacotes](evidencias/distribuicao.csv). Os CSV usam ponto e vírgula.

## Responsabilidades dos 22 projetos

Grupo | Projetos e avaliação
---|---
Produto | Omni.Blazor concentra RCL, tema, DI e interop. Omni.Blazor.Ai integra clientes de IA sem impor o SDK ao núcleo. A distribuição separa 215 componentes de um adaptador.
Idiomas | Omni.Localization fornece as abstrações comuns. Omni.Localization.Json e Omni.Localization.Po implementam formatos em projetos irmãos. A referência unidirecional permite escolher o formato no host.
Demonstração | Forneria.Demo.Pages compartilha páginas e catálogo entre Forneria.Demo (Server, cultura e upload) e Forneria.Demo.Wasm (cliente). Diferenças de arquivos, relógio e persistência exigem execução por host.
Consumo | FoodService.Pages e FoodService exercitam composição de venda. Omni.Templates e Omni.Templates.Host separam exemplos reutilizáveis da aplicação executável. Passaram pelo build. Sem homologação de jornadas comerciais.
Ferramentas | Omni.Blazor.ManifestGen referencia as duas RCL e gera contratos por reflexão. Omni.Blazor.Mcp embute o catálogo sem referência de projeto. Independência de runtime exige sincronia no empacotamento.
Qualidade | Omni.Blazor.Tests, Omni.Localization.Tests, Omni.Blazor.ManifestGen.Tests e Omni.Blazor.Mcp.Tests exercitam produto e ferramentas. Omni.Blazor.BrowserTests inicia hosts externamente. Omni.Blazor.AotSmoke e Omni.Localization.AotSmoke delimitam compatibilidade de publicação. Omni.Blazor.Benchmarks mede caminhos isolados de produto e geração.

## Distribuição funcional

Display 41, Data 39, Inputs 36, Layout 34, Overlay 18, Navigation 15, Forms 14, Buttons 8, Ai 7 e Marketing 4. As 216 entradas usam 131 rotas distintas. Isso explica por que contagem de páginas não mede a superfície. O projeto principal contém 212 Razor, 222 C#, 13 JS, cinco SCSS, sete CSS e dois RESX versionados. Há componentes definidos somente em C# e Razor auxiliares. Não contar extensões como componentes.

## Superfície compilada

O [índice de metadados](evidencias/api.csv) foi extraído por Mono.Cecil das cinco DLLs de Release. Há 680 definições marcadas como públicas ou aninhadas públicas, 10.472 métodos e campos públicos e 438 protegidos ou protegidos internos. Propriedades e eventos aparecem como métodos de acesso. Inclui membros sintetizados, e a visibilidade da classe externa pode reduzir o acesso efetivo a aninhados. Para comparar versões verificar também constraints, atributos, defaults, nulabilidade e compatibilidade de código-fonte.
