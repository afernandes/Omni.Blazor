# OmniNumeric — edição rápida após perda de foco

Investigação de 16/12/2026 no Windows sobre a base do PR #148. Playground pausado.

## Reprodução e causa

O Chromium Server do PR #147 leu `0,12` em vez de `1,23` após a sequência `١٢٣`. O caso era intermitente quando os comandos de automação chegavam separados.

No exemplo `/showcase/numeric`, a instrumentação local registrou as atribuições à propriedade `value` do campo de duas casas. Ao confirmar `0,12`, devolver o foco ao campo e iniciar outra edição antes da resposta, o filtro de entrada transformava os dígitos em `1,23`. No Chromium e no Firefox, uma chamada tardia de `setInputValue` escrevia `0,12` e o renderizador do Blazor repetia a escrita ao atualizar o atributo `value`. No WebKit, a primeira sondagem manteve o valor digitado.

A regressão coloca a confirmação e a nova edição no mesmo turno do navegador. Em seguida, usa uma interação em outro campo para observar uma resposta posterior sem deslocar o foco. As duas variantes iniciais, com `123` e `١٢٣`, falharam em Chromium Server antes da correção. Os eventos controlados complementam o teste existente com digitação pelo Playwright.

## Correção

- A edição local publica o valor por `SetValueAsync`. O retorno do mesmo valor pelo vínculo não altera o atributo de renderização. Atualizações externas e comandos de incremento ou decremento continuam podendo substituir o texto.
- Uma revisão por instância invalida a continuação de uma confirmação anterior quando chegam outra confirmação, uma entrada imediata, um valor externo, um comando de teclado correspondente ou o descarte.
- Se o texto já estiver formatado, a confirmação dispensa a escrita. Caso contrário, `numericCommit` compara o texto atual com o original e só aplica o resultado se os dois ainda coincidirem. A comparação e a atribuição ocorrem no mesmo turno do navegador. A regra vale também para rejeição de entrada e aplicação dos limites.
- Nenhum parâmetro público, regra de conversão, cultura ou escala decimal foi alterado.

## Evidências

A repetição instrumentada preservou `1,23` nos três motores. A sequência de escritas observada no Chromium e no Firefox passou de `١٢٣ → 1,23 → 0,12 → 0,12` para `١٢٣ → 1,23`. Uma sondagem complementar no Server executou 40 ciclos por motor, alternando escalas de duas, três e quatro casas e um campo decimal comum. Nos 120 ciclos, texto, foco e cursor permaneceram corretos.

Os testes de componente exercitam a confirmação sem escrita, o retorno de valores pelo vínculo, a restauração do valor original pelo pai e uma confirmação suspensa durante outra confirmação, entrada imediata, atualização do pai ou descarte. Os testes de navegador cobrem dígitos ASCII e arábico-indianos, edição decimal comum, limites, Enter, rejeição, formatação na perda de foco, setas e botões.

Para repetir os casos de navegador, compile os hosts e os testes em Release. Use `OMNI_BROWSER_ENGINE` com `chromium`, `firefox` ou `webkit` e `OMNI_BROWSER_HOST` com `server` ou `wasm`.

```powershell
dotnet test test/Omni.Blazor.Tests -c Release --filter "FullyQualifiedName~OmniNumericTests|FullyQualifiedName~InputTimingTests"
dotnet test test/Omni.Blazor.BrowserTests -c Release --no-build --filter "FullyQualifiedName~AdvancedDataEntryBrowserTests.Numeric|FullyQualifiedName~Numeric_StepperAndKeyboard|FullyQualifiedName~Numeric_ImmediateBinding"
```

## Validação local em Release

- Compilação dos hosts Server e WebAssembly sem erros ou avisos. Passaram 2.919 testes da biblioteca, 66 do gerador e 39 dos scripts. Os controles de segurança assíncrona, tokens e localização passaram. O formatador retornou zero nos arquivos C# alterados com aviso de carregamento do workspace.
- Oito casos do filtro de navegador acima passaram nas seis combinações de host e motor, incluindo entrada imediata e diferida.
- No Server, passaram 17 casos em cada navegador com os filtros `AdvancedDataEntryBrowserTests`, `InputTimingBrowserTests`, `Numeric_StepperAndKeyboard`, `DataGridFormBrowserTests` e `Loading_AllDensities`. Há sobreposição com a matriz principal.

A instrumentação e os ciclos rápidos usam dados controlados. O resultado cobre os eventos testados no Windows. Não houve ensaio com teclado físico de dispositivo móvel.
