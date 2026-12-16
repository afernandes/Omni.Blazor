# Lote 174 — auditoria visual e funcional de componentes fundamentais

## Escopo e método

A amostra inclui as rotas do Showcase select, split-toggle-button, textbox, numeric, datepicker, buttons e checkbox-switch-radio. O catálogo não declara OmniDropDown. A auditoria cobre a lista de opções do OmniSelect e o menu de ações do OmniSplitButton. O Playground permaneceu pausado.

No Chromium local, as 42 áreas de demonstração das sete páginas couberam nas larguras de 360 px no tema escuro e 1.280 px no tema claro, antes e depois. A verificação compara a largura rolável com a largura disponível. Também foram inspecionados os primeiros exemplos e as sobreposições de seleção, calendário e ações em tela estreita.

## Achados confirmados

| Área | Antes | Correção e verificação |
| --- | --- | --- |
| Select | A categoria era anunciada como “Selecione...” e a descrição indicava um select nativo | Nome estável “Categoria” após selecionar Bebidas. A lista remota tem nome próprio |
| SplitButton | Salvar, Exportar e Excluir usavam o mesmo nome “Mais opções” | Cada comando recebeu um nome contextual. Enter abre e Escape retorna ao acionador |
| TextBox | Os oito exemplos de texto, tamanho e limpeza dependiam do placeholder | Rótulos visíveis ligados por for e InputId permanecem disponíveis durante a edição |
| DatePicker | O Chromium anunciava o formato de data em campos com rótulo visual. Escape a partir da grade deixava o foco no body. ArrowDown não reabria o calendário | Treze campos receberam rótulos associados. Escape retorna ao campo e permite reabrir por seta ou clique |
| Button e SplitButton | O texto de perigo ficou abaixo de 4,5 em três dos quatro estados medidos | A classe compartilhada usa o token de texto de perigo. O teste mede as duas apresentações |
| Numeric | Nenhuma falha no cenário exercitado | O incremento levou 1 para 2 e ArrowDown retornou a 1 |
| CheckBox | Nenhuma falha no cenário exercitado | Espaço alternou a opção habilitada. A opção bloqueada permaneceu marcada e desabilitada |
| Descarte do layout | Seis erros de circuito no servidor durante as trocas de rota. O teste isolado reproduziu JSDisconnectedException ao cancelar a observação da largura | ViewportListener passou a tolerar a desconexão durante o descarte. A referência é liberada uma vez. A repetição da navegação registrou zero erros |

## Contraste do texto de perigo

As medições de Danger e Excluir foram iguais. A composição usa as cores calculadas pelo navegador, da raiz até o controle, incluindo a camada translúcida de hover. As razões estão arredondadas para três casas. A asserção usa o valor sem arredondamento.

| Tema | Estado | Antes | Depois |
| --- | --- | ---: | ---: |
| Claro | Repouso | 4,753 | 6,990 |
| Claro | Ponteiro sobre o botão | 4,090 | 6,015 |
| Escuro | Repouso | 3,744 | 8,764 |
| Escuro | Ponteiro sobre o botão | 3,483 | 8,153 |

## Regressões

- [FundamentalControlsBrowserTests](../../test/Omni.Blazor.BrowserTests/FundamentalControlsBrowserTests.cs) cobre dimensões, interação, nomes, foco, bloqueio durante carregamento e contraste.
- [ViewportLifetimeTests](../../test/Omni.Blazor.Tests/Components/Layout/ViewportLifetimeTests.cs) inclui a desconexão no descarte. Antes do ajuste, o novo teste falhou e os 13 anteriores passaram.
- Compilação Release da Forneria sem avisos nem erros. Passaram 2.851 testes da biblioteca, 66 do manifesto e 76 testes direcionados em Chromium, incluindo as suítes PopupAccessibility, ReviewAccessibility, InputTiming, InclusiveInteraction e ShowcaseAccessibility.

Os resultados se limitam a esses exemplos, temas e estados. A árvore de acessibilidade do Chromium foi inspecionada sem uso de leitor de tela físico. A medição de contraste pressupõe as superfícies sólidas dos exemplos e não cobre imagens, gradientes nem paletas personalizadas.
