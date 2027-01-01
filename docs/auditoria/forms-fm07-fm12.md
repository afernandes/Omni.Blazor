# Formulários complexos · FM07 a FM12

Referência de comparação em FM06 (`0a7d4de5`). Em Release no .NET 10, o mesmo executável de testes foi usado em duas pastas de saída com troca exclusiva de `Omni.Blazor.dll`. Dos 21 cenários novos, 2 passaram na referência e 21 na versão final. Os casos que já passavam eram a submissão após uma sequência de edições e o descarte dos componentes. O Playground permaneceu pausado.

## Comportamento verificado

| Lote | Reprodução em FM06 | Resultado em FM12 |
| --- | --- | --- |
| FM07 | A cadeia circular país → estado → cidade → país apagava o país recém-editado. A comparação exibia erro de outra regra e mantinha a assinatura no contexto antigo. | País preservado, dependências limpas uma vez. Cada validador exibe apenas seu erro e libera as mensagens e assinaturas anteriores. |
| FM08 | Uma regra que escrevia antes do primeiro await deixava o resultado parcial visível durante a espera pela próxima edição. | A edição cancela a operação e limpa o resultado parcial. A resposta atrasada é descartada. Uma sequência de 100 edições seguida de envio mantém uma chamada da regra e uma submissão. |
| FM09 | Renderizar a coleção durante a consulta podia invalidar o enumerador. Remover ou reordenar contatos deixava erros com índices antigos. | Uma renderização sem mudança preserva as duas consultas de item. Uma remoção durante a primeira descarta o retorno e evita iniciar a segunda. Os erros locais acompanham os índices e o resultado remoto obsoleto é removido, inclusive por botão. |
| FM10 | A troca do proprietário de uma propriedade aninhada podia manter erros antigos ou associar a resposta ao novo objeto. | A validação explícita e a do formulário descartam resultados antigos. A troca também limpa a mensagem anterior de campo obrigatório. |
| FM11 | O resumo oferecia um botão para campo desabilitado e o foco podia mudar depois de o erro desaparecer ou o campo ficar indisponível. | Mensagens sem destino habilitado continuam legíveis sem botão. O foco é conferido após a rolagem. O resumo solicita anúncio integral e o teste de navegador cobre Enter e clique. |

As regras remotas usam tarefas controladas, incluindo respostas que ignoram o cancelamento. A comparação exercita a orquestração local do formulário. Nenhum serviço de validação externo foi chamado.

## FM12 · Medições de coleção e descarte

Cada rodada montou cinco vezes um formulário com 12 subformulários no mesmo EditContext. Cada montagem recebeu 40 renderizações, com inversão da lista a cada dez. Os cinco pares de rodadas alternaram a ordem das versões. São 25 amostras, 1.000 renderizações e 100 inversões por versão. As medições ocorreram sem a matriz local de navegadores em execução.

| Medida | FM06 | FM12 |
| --- | ---: | ---: |
| Mediana de tempo por 40 renderizações | 108,28 ms | 99,86 ms |
| Intervalo observado | 86,32 a 147,34 ms | 85,31 a 119,01 ms |
| Mediana de bytes alocados por 40 renderizações | 20.575.248 | 20.496.624 |
| Formulários retidos após descarte e coleta | 0 de 325 | 0 de 325 |

A mediana de tempo caiu 7,8% e a de alocações caiu 0,38%. Os intervalos se sobrepõem e uma das cinco rodadas teve mediana de tempo maior em FM12. Os valores incluem bUnit e medem a thread do dispatcher com `GC.GetAllocatedBytesForCurrentThread()`. O teste de retenção usa referências fracas, descarte e coleta explícita mantendo o EditContext vivo. Ele cobre os componentes gerenciados nesse cenário, sem medir o heap JavaScript ou a estabilidade durante horas em produção.

## Validação final

- 3.722 testes .NET aprovados, zero falhas e zero ignorados.
- 47 testes por combinação em Server com Chromium, WebKit e Firefox, e em WebAssembly com Chromium e Firefox. Todas as 235 execuções da versão final passaram.
- axe-core 4.10.3 e Chromium 160.0.8195.19 em form-validation, data-form, data-form-wizard, formfield e stepper. Resultados idênticos nas duas versões, sem violações ou itens pendentes de revisão. A verificação da marcação e do teclado não mede o anúncio efetivo por leitores de tela.
- ApiCompat passou contra FM06. O formatador terminou com código zero e aviso de carregamento do workspace. As verificações de segurança assíncrona, tokens de componentes e literais de localização passaram.

## Reprodução

1. Compilar `test/Omni.Blazor.Tests` em Release. Duplicar a saída e substituir a biblioteca na pasta de controle pela de FM06.
2. Rodar `dotnet vstest Omni.Blazor.Tests.dll "--TestCaseFilter:FullyQualifiedName~ComplexForm" "--Logger:console;verbosity=detailed"` em cada pasta. Para as medições, restringir o filtro a `FullyQualifiedName~ComplexFormLifetimeTests`, alternar as versões em cinco pares e coletar as linhas `Complex cycle`.
3. Repetir o filtro de navegador e o comando `measure_editing_validation.py --forms` descritos no [relatório de FM06](forms-fm01-fm06.md#reprodução) com os artefatos das duas versões para o axe e a versão final para a matriz de navegadores.
