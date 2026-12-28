# Seleção e pesquisa — SL01 a SL06

Base funcional de comparação `2169577`. A revisão `f8b1e35` apenas ordenou imports do DatePicker. Playground pausado. Não houve alteração da API pública.

## Medições funcionais

Os sete casos iniciais falharam na base. A medição de volume foi feita separadamente com 1.000 inteiros. Os mesmos cenários passam após as correções. Para repetir, executar em Release.

```powershell
dotnet test test/Omni.Blazor.Tests -c Release --filter "FullyQualifiedName~SL0"
```

| Lote | Antes | Depois |
| --- | --- | --- |
| SL01 | Com valor b, a primeira opção ativa era a. O valor nulo marcava uma opção como selecionada. | Ativa b pelo identificador projetado e acompanha a remoção do primeiro item da mesma lista. Zero opções selecionadas para valor nulo. |
| SL02 | A busca por “ SAO ” retornou 0 de 2 grafias de São. Digitar a deixou B ativo. | 2 de 2, incluindo acento decomposto. A ativa Água e a reabertura reinicia o prefixo. Busca local usa a cultura de formatação. |
| SL03 | Ao reduzir o limite para 1, o token da consulta em andamento continuou ativo. | O token é cancelado. Só a nova opção é aceita, mesmo se a resposta antiga com 2 itens chegar depois. As três entradas recarregam ao mudar os limites. |
| SL04 | 1.000 opções no bUnit. A primeira tentativa de virtualização ainda renderizou 106. | Entre 1 e 38 no bUnit. No Chromium Server a 360 × 800, observei 17 na abertura, 17 no fim e 17 ao rolar até o meio. |
| SL05 | Ctrl+A mantinha 2 valores, incluindo o oculto. | 3 após selecionar e 1 ao alternar de novo. Preserva o oculto, ignora o desabilitado e publica uma vez por ação. Dois chips para três entradas com uma repetição. |
| SL06 | Enter durante composição selecionava um item na lista múltipla. | Zero alterações durante composição nas duas listas. O teste de teclado verifica foco e seleção de texto do documento antes e depois do atalho. |

## Limites e decisões

- O OmniSelect virtualiza fontes locais acima de 200 opções. O painel tem 280 px, limitado pela área disponível, com linhas de 36 px. A janela usa no máximo 32 itens mais a margem do virtualizador. A fonte local continua materializada. A contagem de elementos mede o trabalho de renderização e não quantifica bytes de heap.
- Durante a investigação de movimento reduzido, o painel vazio iniciou com altura insuficiente e a transição de altura dos espaçadores deslocou a rolagem de 35.730 para 577 px. A altura inicial estável e a exclusão dessas transições mantiveram os itens 984 a 1.000 na janela final. A rolagem manual até 18.000 px mostrou 496 a 512 sem manter referência ARIA ausente. End e Enter voltaram a selecionar 1.000.
- O provedor continua responsável pelo filtro remoto e pela paginação. Ctrl+A ou Meta+A atua sobre as opções habilitadas do resultado carregado, inclusive quando o OmniMultiSelect filtra a lista. Não solicita páginas adicionais.
- Os testes móveis usam viewport emulado. A cobertura do teclado virtual é a dos cenários de toque e edição existentes. Não houve homologação com leitor de tela ou dispositivo físico.

## Validação em Release

- 3.437 testes de unidade e componentes passaram, incluindo 13 novos casos.
- A matriz de 21 testes cobriu SelectBrowserTests, ChoiceKeyboardBrowserTests, OptionPanelBrowserTests, VirtualKeyboard_NarrowTouchScreen e Tap_SelectionAndUnicode em Server (Chromium, Firefox, WebKit) e WebAssembly (Chromium, Firefox).
- Na primeira passagem após estabilizar a virtualização, o Firefox Server selecionou texto da página em uma execução de Ctrl+A. O componente agora expõe aria-keyshortcuts quando instala o tratamento de teclas. A regressão aguarda esse sinal, mantendo a verificação da seleção do documento. Após o ajuste, passaram os 21 testes no Firefox Server e a repetição dos 6 testes de ChoiceKeyboardBrowserTests nos outros quatro ambientes. O intervalo anterior à instalação do módulo não foi homologado.
- Verificações de formatação, segurança assíncrona, literais e tokens concluídas. O formatador emitiu aviso ao carregar o workspace e retornou código 0.
