# Foco, rolagem e digitação rápida

## Seletores

O catálogo desta versão oferece `OmniSelect` para a escolha única em um menu e `OmniAutoComplete` para o combobox editável. A seleção múltipla usa `OmniMultiSelect` com uma lista interna. O Playground permanece pausado.

No Firefox com Blazor Server, em janela de 360 × 800 px, quatro dos nove casos de teclado falharam antes da correção.

| Caso | Antes | Depois |
| --- | --- | --- |
| `OmniListBox` e `OmniMultiListBox` | Depois de `End`, rolar ao início e repetir `End` deixava o item ativo oculto. Em Mesas, a posição interna ficava em 0 de 152 px. | A lista revela o item mesmo quando o identificador ativo permanece igual. O teste exige visibilidade de 98%, foco na lista e variação externa de até 1 px nos dois extremos. |
| `OmniSelect` | O painel só interceptava as setas depois de aberto. Ao abrir com seta para baixo, o topo do campo Ano passou de 454,05 para 403,05 px. | O botão cancela a rolagem nativa na própria tecla de abertura. O foco permanece no botão e o deslocamento fica dentro de 1 px com as duas setas. |
| `OmniMultiSelect` | O teste cobria abertura, seleção e retorno ao botão. | A regressão também exige navegação até o fim e o início, com e sem busca e com provedor remoto. |
| `OmniAutoComplete` e painel de `OmniSelect` | A regressão já verificava a última opção com recorte no ancestral. | Também verifica a visibilidade da primeira opção após `Home` e a permanência do foco antes de `Escape`. |

O teste centraliza cada lista instantaneamente antes de medir. A tolerância continua em 1 px. Em dez navegações adicionais no Firefox local, os 40 comandos de limite em Mesa e Mesas mantiveram essa tolerância. A falha anterior no CI Linux ocorreu na medição da posição externa. O cenário de rolagem manual reproduz um defeito independente e a causa exata daquela execução remota permanece inconclusiva.

## Campos de entrada

No Server, uma sequência de eventos `input` com os textos `1`, `12` e `123` no mesmo turno do navegador, seguida do posicionamento do cursor após o primeiro caractere, expôs o eco das renderizações. Antes, o cursor acabava na posição 3 em seis casos. Depois, ficou em 1 com texto `123` e foco preservado.

- `OmniTextBox` imediato e diferido, `OmniPassword`, `OmniDatePicker`, `OmniAutoComplete` e `OmniTagInput` passaram a usar `@bind:get`, `@bind:set` e `@bind:event="oninput"`. Assim o Blazor reconhece o valor já informado pelo navegador. Os componentes continuam usando seus contratos de publicação e validação.
- `OmniTextArea` já usa esse vínculo. `OmniMaskedTextBox` aplica a máscara em JavaScript e `OmniNumeric` tem confirmação condicional própria. Esses fluxos não receberam a troca genérica.
- O teste aguarda a renderização de uma ação posterior no mesmo circuito, sem pausa fixa. O teste de integração do Scheduler localiza novamente o campo final após a renderização provocada pela edição do início e verifica as duas datas no modelo e na agenda.

O ensaio mede a posição do cursor e o texto final com eventos controlados. Não cobre todos os teclados virtuais, composição IME real ou transformações assíncronas feitas pelo aplicativo consumidor.

## Reprodução

Execute os hosts compilados em Release, variando `OMNI_BROWSER_HOST` entre `server` e `wasm` e `OMNI_BROWSER_ENGINE` entre `chromium`, `firefox` e `webkit`.

```powershell
dotnet test test/Omni.Blazor.BrowserTests -c Release --filter "FullyQualifiedName~ChoiceKeyboardBrowserTests|FullyQualifiedName~OptionPanelBrowserTests|FullyQualifiedName~InputTimingBrowserTests"
dotnet test test/Omni.Blazor.Tests -c Release
```

## Validação local em Release

- Builds Server e WebAssembly sem avisos e sem erros. Passaram 2.920 testes da biblioteca, 66 do gerador, 36 dos scripts e 6 de contratos. Os controles de segurança assíncrona, tokens e localização passaram. A verificação de formatação do C# alterado concluiu com código zero e aviso de carregamento do workspace.
- Passaram 17 casos por combinação de Chromium, Firefox e WebKit com Server e WebAssembly. Na primeira execução do Firefox WebAssembly, 16 passaram e um expirou à espera do foco inicial da navegação, antes da seta. A repetição isolada dos 17 passou sem mudar o limite de 15 segundos.
