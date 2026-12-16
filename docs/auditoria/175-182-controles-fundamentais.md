# Lotes 175 a 182 — Controles fundamentais

Esta etapa continua a [auditoria do lote 174](174-componentes-fundamentais.md). O Playground permaneceu pausado. As medições usam as páginas de demonstração dos componentes.

## O que mudou e como conferir

| Lote | Evidência e correção | Regressão |
| --- | --- | --- |
| 175 | Texto e placeholders perdiam contraste no tema escuro, em superfícies coloridas e ao passar o ponteiro. O título do cartão de sucesso com contorno ainda media 3,423 na primeira correção. Agora combina a cor semântica com a do texto do tema. O descarte do carrossel também tolera desconexão durante a navegação. | [Varredura de estados](../../scripts/audit_component_states.py), [amostras de controle](../../scripts/visual_tests/test_component_states.py) e DisplayLifetimeTests |
| 176 | Os botões empilhados mantinham o Numeric em 50 px nas três densidades. Lado a lado, com 28 px de largura e pelo menos 24 px de altura, permitem que o campo acompanhe TextBox, Select, AutoComplete e DatePicker em 32, 42 e 51 px no Chromium. | [ControlGeometryBrowserTests](../../test/Omni.Blazor.BrowserTests/ControlGeometryBrowserTests.cs) |
| 177 | Select e AutoComplete podiam ter a lista cortada pelo contêiner. O painel usa a camada superior do navegador quando disponível, acompanha o campo e mostra a opção ativa. Ao fechar, retira a referência à opção e libera observadores, inclusive se a importação terminar tarde. | [OptionPanelBrowserTests](../../test/Omni.Blazor.BrowserTests/OptionPanelBrowserTests.cs) e ElementRegistrationTests |
| 178 | O calendário aplicava a decisão da tecla anterior ao Tab. Agora trata a tecla atual, usa uma parada de Tab e identifica datas completas, seleção e dia atual. Ao tabular de um DatePicker para outro, o anterior fecha. Escolher uma data ou cancelar um intervalo devolve o foco ao controle. O TimePicker expõe o período selecionado. | [CalendarInteractionBrowserTests](../../test/Omni.Blazor.BrowserTests/CalendarInteractionBrowserTests.cs) e OmniTimePickerTests |
| 179 | O estado inválido ficava no contêiner dos campos compostos. TextBox, Password, TextArea, Numeric, Select, AutoComplete, DatePicker, CheckBox e Switch expõem obrigatoriedade e erros no elemento interativo. O EditContext continua responsável pelas mensagens. | [InputValidationStateTests](../../test/Omni.Blazor.Tests/Components/Inputs/InputValidationStateTests.cs) e DataFormBrowserTests |
| 180 | O Popover declarava modalidade sem bloquear o restante da tela. Agora recebe nome pelo acionador, trata Escape durante a abertura e restaura o foco. O Drawer temporário fechado fica inerte. O Tooltip usa coordenadas da janela e limita sua posição após rolagem. O teste de Dialog confirma fechamento e retorno de foco. | [OverlayInteractionBrowserTests](../../test/Omni.Blazor.BrowserTests/OverlayInteractionBrowserTests.cs), InclusiveInteractionBrowserTests, OmniPopoverTests, OmniDrawerTests e OmniTooltipHostTests |
| 181 | O formulário de cliente foi verificado em Classic, Oceano, Âmbar, Grafite, Farol, Jade e Metronic, em claro e escuro, com três densidades e larguras de 360 e 1.280 px. As 84 combinações verificam largura do formulário, altura progressiva do campo Nome e contraste do texto do campo e do botão Salvar. | [ThemeMatrixBrowserTests](../../test/Omni.Blazor.BrowserTests/ThemeMatrixBrowserTests.cs) |
| 182 | A matriz de navegadores inclui as novas regressões. O trabalho de Chromium Server também produz o relatório de contraste e falha se houver ocorrências ou se o CSS da biblioteca estiver ausente. | [CI](../../.github/workflows/ci.yml) e [regressão visual](../../.github/workflows/visual.yml) |

## Contraste antes e depois

O Chromium percorreu 134 rotas do catálogo em servidor local Release. A referência foi extraída do commit `a5ee517` do lote 174. O mesmo método de amostragem mediu o resultado dos lotes seguintes. Uma ocorrência agrupa o pior resultado para a mesma rota, estado, tema e classe ou elemento. O mesmo componente pode aparecer em várias páginas.

| Estado | Combinações de rota e tema comuns | Ocorrências antes | Ocorrências depois |
| --- | ---: | ---: | ---: |
| Repouso | 268 | 159 | 0 |
| Ponteiro sobre o controle | 220 | 159 | 0 |
| Foco visível | 220 | 139 | 0 |
| Pressionado | 220 | 159 | 0 |
| **Total** | **928** | **616** | **0** |

Nas combinações comuns, houve 132.415 observações de texto antes e 132.394 depois. Na segunda execução a demonstração MediaQuery já tinha controles interativos disponíveis quando foi medida. Isso acrescentou seis combinações e elevou o total a 132.988 observações, também sem alertas. A primeira execução encontrou ocorrências em 114 rotas.

O [medidor](../../scripts/component_contrast.js) compõe fundos sólidos na ordem de pintura e compara a luminância do texto com o fundo. Os limites são 4,5 para texto comum e 3 para texto grande, antes do arredondamento. O script força estados CSS em um exemplo habilitado de cada combinação de elemento e classes. Os testes Playwright exercitam as interações reais separadamente.

A última execução marcou 532 observações em superfícies complexas e excluiu outras 708, incluindo itens desabilitados ou ocultos para tecnologias assistivas. Gradientes, filtros, transparência de contêineres, paralaxe, contraste de ícones e leitura com tecnologia assistiva requerem avaliação própria. A amostra de temas do formulário também não cobre todas as rotas com todas as paletas.

## Verificações locais

- As compilações Release do Server, do WebAssembly e do projeto de testes de navegador terminaram sem erros ou avisos.
- Passaram 2.857 testes da biblioteca, 66 do gerador de manifesto e 39 testes Python, incluindo três da suíte visual.
- Os 28 cenários direcionados passaram no Chromium Server, Firefox Server, WebKit Server e Chromium WebAssembly. São 112 execuções da mesma seleção de testes.
- Outros 46 cenários passaram no Chromium Server, incluindo paginação, Scheduler, DataForm, Dialog, Gantt e o cardápio. Quatro cenários de data e sobreposição passaram em mais três rodadas consecutivas no WebKit.
- O teste do Tab aguarda o primeiro calendário fechar e o próximo campo expandir. No WebAssembly a grade pode sair do DOM antes de uma asserção de foco. Nos testes de Escape, o foco é confirmado no elemento interno antes do envio da tecla.

## Reprodução

No primeiro terminal, mantenha o host aberto durante a medição.

```powershell
dotnet run --project src/Forneria.Demo/Forneria.Demo -c Release --no-launch-profile -- --urls http://127.0.0.1:53975 --environment Development
```

No segundo terminal, execute na raiz do repositório com o Playwright Python e Chromium instalados.

```powershell
python -m unittest discover -s scripts/visual_tests
python scripts/audit_component_states.py http://127.0.0.1:53975 artifacts/contrast.json
```

Use `--routes /showcase/card /showcase/datepicker` para uma conferência parcial. O script rejeita rotas fora do catálogo e do escopo da auditoria. Para reproduzir o resultado inicial, execute o host da revisão de referência com o medidor desta revisão.

Mantenha o CSS do build durante os testes. Ao trocar a saída comprimida pela expandida, recompilar os hosts atualiza os tamanhos registrados no manifesto de arquivos estáticos. O status HTTP 200 sozinho não comprova que o navegador aplicou os estilos.
