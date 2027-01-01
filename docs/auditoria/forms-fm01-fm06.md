# Formulários · FM01 a FM06

A referência é ED24 (`5e8c6563`). A comparação usa .NET 10 em Release, o mesmo executável de testes e a troca exclusiva de `Omni.Blazor.dll`. O Playground permaneceu pausado.

## FM01 e FM02 · Distribuição das notificações

O teste de distribuição monta linhas com 32 tipos de editor no mesmo EditContext. Cada amostra envia 20 notificações externas sem mudança nas mensagens. Em todos os tamanhos e nas duas versões o observador recebeu os 20 eventos e os editores fizeram zero renderizações adicionais. FM02 reutiliza a ação enviada ao dispatcher por componente e só instala observação adicional para tarefas que ainda precisam dela.

Medianas de cinco pares alternando a ordem das versões por par. A série isolada executa só os três tamanhos. A série conjunta inclui também a validação repetida e o teste de descarte com coleta explícita no mesmo processo. As medianas de bytes coincidiram nas duas séries.

| Campos | Bytes ED24 | Bytes FM06 | Tempo isolado ED24 → FM06 | Tempo conjunto ED24 → FM06 |
| ---: | ---: | ---: | ---: | ---: |
| 32 | 180.800 | 52.800 | 0,33 → 0,26 ms | 0,28 → 0,33 ms |
| 512 | 2.892.800 | 844.824 | 12,01 → 7,87 ms | 4,59 → 7,56 ms |
| 1.024 | 5.785.624 | 1.689.600 | 19,22 → 8,64 ms | 25,68 → 9,29 ms |

A redução de aproximadamente 71% vale para as alocações medidas na thread do dispatcher com `GC.GetAllocatedBytesForCurrentThread()` durante as 20 notificações. A montagem e a alocação inicial da ação ficam fora da janela. Os tempos incluem bUnit e variam com aquecimento, ordem e coleta. Com 32 e 512 campos houve alta na série conjunta e queda na isolada. Só com 1.024 campos houve queda de tempo nas duas séries. Esses dados não medem a latência do navegador.

O teste de mensagens chama a regra sete vezes. ED24 emitia sete notificações próprias. FM02 emite quatro, incluindo reordenação, substituição e limpeza. A comparação usa somente as mensagens do próprio campo e mantém os avisos dos validadores externos.

## FM03 a FM05 · Regressões funcionais

| Cenário | ED24 | FM06 |
| --- | --- | --- |
| Exceção do validador síncrono | Uma mensagem parcial além da externa | Só a externa e nova submissão bem-sucedida |
| Submissão concorrente, cancelamento e nova tentativa | Um callback | Um callback |
| Validação direta de campo inicialmente oculto | Uma execução indevida | Zero execuções, valor e mensagens externas preservados, campo sem alteração |
| Campo ocultado durante ou após validação | Dois casos já passavam | Ambos continuam passando |
| Conclusão do assistente | Duas chamadas da regra atual | Uma chamada |
| Regra pendente durante edição, troca de contexto ou esquema, desativação ou descarte | Cinco falhas | Cinco cancelamentos sem mensagem tardia |
| Erro em contexto substituído ou etapa ocultada | Mensagem residual | Somente mensagens próprias removidas |
| Destino ocultado pelo callback de índice | Acesso a etapa removida | Transição obsoleta descartada |
| Regra anterior recuperada | Conclusão bloqueada pelo resultado antigo | Conclusão permitida após revalidação |

A combinação dos 19 novos casos com o teste existente de descarte passou em 7 de 20 na referência e 20 de 20 em FM06. O teste de descarte manteve o EditContext vivo. Nas cinco repetições conjuntas de cada versão nenhuma das 32 referências fracas aos editores continuou viva após descarte e coleta. A verificação não cobre o heap JavaScript.

## FM06 · Integração

- 3.701 testes .NET aprovados, sem falhas ou exclusões. ApiCompat passou contra ED24. O formatador retornou sucesso com aviso de carga do workspace. As verificações de segurança assíncrona, tokens de componentes e literais de localização passaram.
- 47 testes por combinação em Server com Chromium, Firefox e WebKit e em WebAssembly com Chromium e Firefox. As 235 execuções passaram. A seleção inclui DataForm, DataGridForm, assistente, controles fundamentais, confiabilidade dos inputs e regressões de edição.
- O axe-core 4.10.3 no Chromium 160.0.8195.19 produziu JSON idêntico nas duas versões. Zero violações e zero itens para revisão nas rotas de showcase form-validation, data-form, data-form-wizard, formfield e stepper. A auditoria automatizada representa os estados inspecionados e não comprova conformidade integral com leitores de tela.

## Reprodução

1. Compilar os testes em Release e duplicar o diretório de saída. Substituir apenas a DLL da biblioteca na cópia de controle pela de ED24.
2. Alternar a ordem das pastas em cinco pares com `dotnet vstest Omni.Blazor.Tests.dll "--TestCaseFilter:FullyQualifiedName~FormDistributionTests.NotifyValidationStateChanged" "--Logger:console;verbosity=detailed"`. Coletar as linhas Distribution. Para a série conjunta usar o filtro `FullyQualifiedName~FormDistributionTests|FullyQualifiedName~Dispose_AllEditorTypesWithLiveContext`. A referência falha no teste de mensagens repetidas. Para a comparação funcional acrescentar FormFlowTests, DataFormFlowTests e WizardFlowTests.
3. Executar os testes de navegador com o filtro `FullyQualifiedName~DataFormBrowserTests|FullyQualifiedName~DataGridFormBrowserTests|FullyQualifiedName~InputReliabilityBrowserTests|FullyQualifiedName~EditingRegressionBrowserTests|FullyQualifiedName~FundamentalControlsBrowserTests|FullyQualifiedName~DataFormWizard` nos hosts e motores acima.
4. Preparar cada publicação WebAssembly com `scripts/prepare_github_pages.py` em `/Omni.Blazor`. Com Playwright e Chromium instalados, executar `python scripts/measure_editing_validation.py <wwwroot> <resultado.json> <axe.min.js> --forms`.
