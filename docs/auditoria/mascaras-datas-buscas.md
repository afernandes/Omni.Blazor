# Máscaras, datas, consultas remotas e foco na inicialização

A auditoria usou o showcase da Forneria e provedores controlados. O Playground permaneceu pausado. Os contratos públicos dos componentes foram preservados.

## Máscaras

Antes, cada evento de entrada aguardava uma chamada JS que lia o valor então presente no DOM. Duas edições no mesmo turno podiam ler o mesmo texto. O teste no Chromium com Server falhava ao rejeitar a letra em `1x23.456`. O cursor ficava na posição 2, embora houvesse um único dígito antes dele. A segunda regressão demonstrou que a colagem de um CNPJ com espaços adicionais não era interceptada antes do limite nativo de caracteres.

O módulo agora formata localmente antes de o evento chegar ao Blazor. O cursor é calculado pelo tamanho do prefixo já formatado. Colagens que excederiam o limite nativo passam pelo mesmo tratamento de entrada. O teste exige `123.456` ainda no primeiro evento, cursor na posição 1 no segundo e `123456` no modelo. Com `KeepMask`, os 14 dígitos do outro caso chegam como `12.345.678/0001-90`. O evento de colagem usa um `DataTransfer` sintético. Não acessa a área de transferência do sistema.

O bUnit também verifica a máscara mista, ambos os modos de publicação, troca de máscara e substituição externa do valor. A inscrição dos eventos pertence ao componente e é liberada no descarte. Não há mais uma resposta assíncrona de formatação por tecla.

## Datas e horários

Onze regressões falharam antes das correções. Os mesmos casos passaram após as alterações.

| Componente | Defeito | Comportamento verificado |
| --- | --- | --- |
| `OmniDatePicker` | Digitar contornava as restrições do calendário. | Limites, fins de semana, predicado e bloqueio de `DateRender` impedem publicação. Sair do campo restaura o último valor válido. |
| `OmniDatePicker<TimeOnly?>` | O formato personalizado `HH'h'mm` não reconhecia `17h42`. | O formato configurado é tentado primeiro, com o parser cultural como alternativa. |
| `OmniDateRangePicker` | Um atalho podia publicar extremos bloqueados ou invertidos. | O diálogo continua aberto, exibe um alerta localizado e preserva o intervalo anterior. As restrições valem para as duas pontas. Um intervalo de sexta até segunda continua válido quando o fim de semana não pode ser selecionado. |
| `OmniTimePicker` | Alternar AM e PM descartava frações de segundo. | A troca entre meia-noite e meio-dia preserva minutos, segundos e os 789 ms do teste. A edição de horas, minutos e segundos usa a mesma composição. |

O intervalo é escolhido em um botão com calendário. Os campos de horário internos usam `OmniNumeric`. O ensaio de digitação e perda de foco usa campos editáveis de data e hora em `/showcase/datepicker`.

## Concorrência das consultas

| Cenário controlado | Antes | Depois |
| --- | --- | --- |
| Digitar `ab` no AutoComplete enquanto a abertura iniciada por `a` aguarda o navegador | Duas buscas por `ab` | Uma busca |
| Substituir o provedor do Select durante a abertura | Duas chamadas ao novo provedor | Uma chamada |
| Solicitação previamente cancelada no coordenador compartilhado | Uma chamada indevida e substituição da operação ativa | Nenhuma chamada e operação ativa preservada |

Cada abertura possui uma chave própria para o clique externo. A conclusão atrasada de uma inscrição anterior não descarta a inscrição nova. As regressões de fechamento e reabertura verificam as duas liberações e uma única consulta. No MultiSelect, um provedor que ignora o cancelamento e termina com erro após a nova busca não substitui os resultados nem emite erro ao consumidor.

## Firefox e WebAssembly

No primeiro ensaio local com perfil novo, o evento de carregamento da página ocorreu em 539 ms e o foco no título em 3.303 ms. Na recarga, as marcas foram 145 e 2.461 ms. O carregamento do documento por si só é insuficiente para iniciar o teste de teclado.

O novo teste exige foco no título antes de abrir o seletor e permanência do foco no botão após a seta, tanto na navegação inicial quanto na recarga. O limite de 15 segundos permanece. Em uma expiração, o diagnóstico inclui estado do documento, presença do título, tipo do elemento ativo, registro do foco e tempo desde o início da navegação, sem valores dos campos.

O caso histórico de expiração no Firefox permanece sem causa conclusiva. A matriz de CI proposta inclui Firefox WebAssembly com o recorte de inicialização, seletor, máscara e perda de foco. A validação remota dessa configuração depende da publicação desta branch.

## Validação local em Release

Os dois hosts compilaram sem avisos ou erros. Passaram 2.940 testes da biblioteca, 66 do gerador, 36 dos scripts e 6 de contratos. Repeti cinco vezes o recorte de seis testes de concorrência, com 30 aprovações. Os controles de segurança assíncrona, tokens e localização passaram. A verificação de formatação do C# alterado concluiu com código zero e aviso de carregamento do workspace.

A tabela registra um ensaio por host e navegador na matriz final. Tempos em milissegundos desde a origem de cada navegação. As medições são amostras locais e não limites de desempenho.

| Host | Motor | Foco inicial | Foco na recarga | Casos aprovados |
| --- | --- | ---: | ---: | ---: |
| Server | Chromium | 499 | 259 | 25/25 |
| Server | Firefox | 567 | 376 | 25/25 |
| Server | WebKit | 716 | 468 | 25/25 |
| WebAssembly | Chromium | 2.153 | 1.665 | 25/25 |
| WebAssembly | Firefox | 2.761 | 2.461 | 25/25 |
| WebAssembly | WebKit | 3.129 | 1.715 | 25/25 |

Para reproduzir, compile os hosts da Forneria em Release e varie `OMNI_BROWSER_HOST` e `OMNI_BROWSER_ENGINE` em cada execução.

```powershell
dotnet test test/Omni.Blazor.Tests -c Release
dotnet test test/Omni.Blazor.BrowserTests -c Release --logger "console;verbosity=detailed" --filter "FullyQualifiedName~MaskedInputBrowserTests|FullyQualifiedName~CalendarInteractionBrowserTests|FullyQualifiedName~NavigationFocusBrowserTests|FullyQualifiedName~OptionPanelBrowserTests|FullyQualifiedName~ChoiceKeyboardBrowserTests|FullyQualifiedName~InputTimingBrowserTests"
```
