# Auditoria visual e funcional dos componentes avançados

## 183 — DataGrid

A inspeção do catálogo em Chromium a 360 e 1.280 px reproduziu falhas na grade redimensionável, nas grades por teclado e nas hierárquicas. A navegação no Playground permaneceu fora desta auditoria.

| Cenário | Antes | Depois |
| --- | --- | --- |
| Cabeçalho clicável | As 17 grades de exemplo não tinham nenhum botão de ordenação. | Os cabeçalhos ordenáveis com título ou nome de propriedade recebem botão nativo. A coluna primária indica a direção com `aria-sort`. As colunas de ação sem título não recebem botões vazios. |
| Grade plana | A leitura anunciava 6 linhas numa tabela de 7. | A contagem inclui o cabeçalho e os 6 registros. Também considera filtros, agrupamento de cabeçalho, rodapé, detalhes expandidos e mensagem de lista vazia quando aplicáveis. |
| Hierarquia | 10 linhas anunciadas para 11 linhas lógicas. | 11 linhas, sem contar espaçadores de virtualização. |
| Redimensionamento em 360 px | A coluna Cliente ocupava 220 px. Status e Total ficavam reduzidos a fragmentos. | As colunas automáticas têm 128 px cada no exemplo. A coluna auxiliar deixou de ocupar 128 px vazios no fim da rolagem. A grade de 476 px rola dentro dos 292 px disponíveis. Em 1.280 px a grade continua com 900 px, sem rolagem adicional. |
| Interrupção do arraste | A perda de foco deixava a coluna com 270 px sem confirmar a mudança. | O cancelamento restaura os 220 px anteriores. |

O piso de largura aplica-se ao layout fixo redimensionável com larguras em pixels e colunas automáticas. A janela de virtualização horizontal e os layouts com unidades relativas explícitas mantêm as regras anteriores.

Os cinco cenários de [GridHeaderBrowserTests](../../test/Omni.Blazor.BrowserTests/GridHeaderBrowserTests.cs) falharam na versão anterior. A suíte também cobre o foco visível, a ordenação por Enter e Espaço, a prioridade com Shift e os temas claro e escuro. Os testes de unidade conferem a ausência de botões em colunas não ordenáveis, a grade vazia e o retorno ao layout explícito após redimensionar a última coluna automática.

## 184 — Seleção e entradas especializadas

- Em 360 px, Enter em Bairros mantinha `aria-expanded=false`. O MultiSelect passou a abrir com Enter, Espaço ou seta para baixo. O foco segue para a busca ou a lista e retorna ao campo com Escape. A referência ao diálogo existe só enquanto está aberto.
- As listas Mesa e Mesas tinham 350 px de conteúdo em 198 px visíveis. Home e End agora revelam a opção correspondente dentro da lista, sem deslocar a página.
- ListBox, MultiListBox, MultiSelect e MaskedTextBox refletem os erros do EditContext no elemento interativo. MaskedTextBox também encaminha Style. EntityPicker informa a obrigatoriedade no seletor.

[ChoiceKeyboardBrowserTests](../../test/Omni.Blazor.BrowserTests/ChoiceKeyboardBrowserTests.cs) exercita uma lista simples, uma múltipla e três seletores, inclusive a consulta remota. Os testes em [Inputs](../../test/Omni.Blazor.Tests/Components/Inputs) verificam os contratos de validação e de apresentação.

## 185 — Verificação cruzada

A primeira repetição em Firefox mostrou que o clique gerado pelo botão podia perder o modificador Shift. A grade preserva o modificador para o cabeçalho acionado e o descarta no clique ou na saída do foco. O teste unitário simula as duas sequências.

No WebKit, a última opção de Mesa e Mesas tinha apenas 97,44% da área visível. O ajuste de rolagem considera a borda, o preenchimento e as coordenadas fracionárias do navegador.

O axe apontou um cabeçalho de detalhes vazio, um salto de H1 para H4 na comparação de seletores e 15 regiões de navegação sem nome próprio. Os cabeçalhos auxiliares agora contêm texto para leitores de tela, os títulos da comparação passam a H2 e cada menu lateral recebe o nome da categoria. [AdvancedControlAccessibilityBrowserTests](../../test/Omni.Blazor.BrowserTests/AdvancedControlAccessibilityBrowserTests.cs) verifica as páginas de DataGrid, seleção, campo mascarado e seletor de entidades em claro e escuro.

## Evidências de regressão

As duas compilações Release do Forneria (Server e WebAssembly) terminaram sem erros ou avisos. Passaram 2.864 testes da biblioteca, 66 do gerador de manifesto, 36 de scripts e 3 da suíte visual em Python.

| Hospedagem | Navegador | Execuções aprovadas |
| --- | --- | ---: |
| Server | Chromium | 36 |
| Server | Firefox | 14 |
| Server | WebKit | 14 |
| WebAssembly | Chromium | 14 |

Os 14 casos das três novas classes foram repetidos nas quatro combinações. No Chromium Server foram incluídos mais 22 testes existentes de grades, formulários, entradas e temporização. As 78 execuções incluem repetições dos mesmos cenários entre ambientes.

Uma rodada complementar no Chromium Server aprovou mais 79 testes de seletores, formulários, sobreposições, acessibilidade, geometria, módulos JavaScript e temas. Ao todo, foram 157 execuções em navegador.

Para repetir a medição com o Forneria em execução, substitua a origem pela URL local e execute na raiz do repositório.

```powershell
python scripts/audit_component_states.py http://127.0.0.1:53984 artifacts/contraste.json --routes /showcase/datagrid /showcase/masked /showcase/entity-picker /showcase/selection-extras
```

Nas quatro páginas, o Chromium registrou 16.068 medições em 32 combinações de página, estado e tema, 16 exclusões e nenhuma superfície complexa. A execução sem o argumento `--routes` percorreu 134 rotas e registrou 132.925 medições, 696 exclusões e 532 amostras com superfícies complexas. Nenhuma medição gerou alerta. Os totais incluem amostras repetidas entre estados e temas. Elementos desabilitados ou ocultos para tecnologias assistivas podem ser excluídos pelo script. Superfícies complexas exigem avaliação manual.

## Limites

A auditoria cobre as demonstrações e os fluxos descritos. Os provedores remotos usam os dados da demonstração. A análise automática não substitui leitura com tecnologias assistivas, avaliação em dispositivos físicos nem homologação de todas as combinações de parâmetros do catálogo.
