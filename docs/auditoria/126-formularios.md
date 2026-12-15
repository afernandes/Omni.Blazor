# 126 · Confiabilidade dos formulários e das validações assíncronas

A revisão cobre [OmniForm](../../src/Omni.Blazor/Components/Forms/OmniForm.razor.cs) e [OmniDataForm](../../src/Omni.Blazor/Components/Forms/OmniDataForm.razor.cs). Os contratos públicos permanecem iguais. A expansão do Playground continua pausada.

## Comportamentos verificados

| Cenário | Resultado |
| --- | --- |
| A validação terminou depois de uma troca de modelo, edição, limpeza, cancelamento, descarte ou nova validação | A tentativa antiga não dispara `OnValidSubmit` nem `OnInvalidSubmit`. O contexto anterior não conserva erros retornados tardiamente. |
| Uma validação ficou obsoleta e a atual terminou sem erros | A chamada antiga de `ValidateAsync` retorna `false`. A atual retorna `true`. |
| Cliques ou chamadas programáticas repetidos | A segunda tentativa no mesmo contexto é ignorada enquanto a primeira valida ou executa o callback. A proteção é liberada ao terminar, inclusive após exceções. |
| A validação antiga ignora o cancelamento | Uma nova tentativa pode prosseguir após edição, troca de contexto ou cancelamento, sem esperar a tarefa antiga terminar. |
| O validador lança uma exceção | O erro original chega ao chamador. As mensagens parciais são limpas e a tentativa seguinte pode prosseguir. |
| O modelo muda após `Snapshot()` | `ResetAsync` não restaura dados de outro registro. Há cobertura para a cópia de propriedades e para a fábrica tipada. |
| Edição ou validação completa durante `ValidateFieldAsync` | A validação de campo anterior retorna `Superseded`. Uma mensagem antiga não volta ao formulário. |
| Validação explícita de um campo | O evento do `EditContext` continua disponível para Data Annotations e assinantes. A notificação não dispara uma segunda validação completa. |

## Limites

O cancelamento impede que o formulário aceite um resultado obsoleto. Um validador que ignora o token pode continuar executando. A proteção contra duplicidade vale na instância do formulário e no contexto ativo. Depois que um callback de gravação começou, o componente não desfaz seus efeitos. Aplicações com efeitos externos precisam tratar a idempotência no serviço responsável pela gravação.

## Testes

Os [testes de OmniForm](../../test/Omni.Blazor.Tests/Components/Forms/OmniFormTests.cs) e os [testes de OmniDataForm](../../test/Omni.Blazor.Tests/Components/Forms/OmniDataFormTests.cs) acrescentam 20 cenários. Tarefas controladas permitem concluir as validações em ordens diferentes sem depender de latência. Treze casos falharam na primeira reprodução. Dois outros mostraram que a proteção inicial contra duplicidade bloqueava reenvios legítimos.

- `dotnet test test/Omni.Blazor.Tests -c Release --no-restore --filter "FullyQualifiedName~OmniFormTests|FullyQualifiedName~OmniDataFormTests"` passou em 87 casos.
- `dotnet test test/Omni.Blazor.Tests -c Release --no-build` passou em 2.739 testes, incluindo os 87 acima.
- O build Release do Server terminou sem erros nem avisos. A verificação de formatação dos arquivos C# alterados passou com aviso de carregamento do workspace.

### Testes de navegador

O filtro `FullyQualifiedName~Form|FullyQualifiedName~Validat` abrange formulários, validadores e fluxos associados. O Server em Release passou em 34 cenários com Chromium. No WebAssembly publicado localmente em `/Omni.Blazor/`, Chromium e WebKit passaram em 32 cenários cada. Os dois testes de upload exclusivos do host ASP.NET Core foram ignorados em cada navegador WebAssembly e passaram no Server.

O Firefox padrão passou em 20 cenários do WebAssembly com o filtro `FullyQualifiedName~DataFormBrowserTests|FullyQualifiedName~DataFormWizard|FullyQualifiedName~ValidatorPreview|FullyQualifiedName~Submit_EmptyThenCorrectedName`. Essa seleção não inclui o cenário de DataGridForm registrado no [lote 125](125-datagrid.md). A publicação local não usou as otimizações opcionais de `wasm-tools`.
