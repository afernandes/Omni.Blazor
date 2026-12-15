# Lote 132 · Consultas, gravações e recuperação de circuitos

Base `0ca8a22` do lote 131. Ensaios locais em Windows, SDK 10.0.405 e Release. O Playground permanece pausado.

## 132.1 · Cancelamento solicitado e timeout

O teste induz uma `TaskCanceledException` com causa `TimeoutException` enquanto a solicitação continua válida. Antes, os quatro casos de `ProviderTimeoutTests` falhavam porque a aplicação não recebia o erro. Depois, DataGrid, AutoComplete, Select e MultiSelect notificaram uma vez cada e aceitaram uma nova tentativa explícita. A seleção com os testes de concorrência passou em 82 de 82 casos.

O DataGrid consulta o token da operação. Nos seletores, o coordenador separa a substituição interna da consulta do cancelamento externo. As verificações de versão evitam que uma resposta antiga substitua o resultado atual. O ensaio usa provedores controlados.

## 132.2 · Gravação sem resposta conclusiva

Em `Save_LostResponse_BlocksDuplicateMutationUntilReconciled`, o provedor registra a chamada e lança `HttpRequestException`. O teste tenta repetir a operação e verifica o número de chamadas.

| Operação | Antes | Depois |
|---|---:|---:|
| Inclusão | 2 | 1 |
| Alteração | 2 | 1 |
| Exclusão | 2 | 1 |

O formulário mantém uma operação pendente em caso de falha de transporte, timeout, cancelamento após despacho ou resultado explícito `OutcomeUnknown`. O erro de atualização da grade após sucesso confirmado continua separado. A tentativa de executar uma ação personalizada ainda estava habilitada com um recibo pendente. O teste `RestoreDraftAsync_UnconfirmedEdit_BlocksCustomWritesUntilResolved` falhou antes da proteção e agora verifica o bloqueio de ações de linha e em massa antes e após a recuperação. A ação de linha volta após a confirmação. O bloqueio é conservador porque os delegados personalizados podem alterar dados.

### Integração do provedor

1. Para correlacionar a gravação, implemente `IDataGridFormTrackedProvider<TItem, TKey>`. O formulário envia um `DataGridFormMutation` com um `Id` novo por tentativa. O serviço deve registrar esse identificador com a alteração de forma atômica e consultar o resultado dentro do escopo autorizado. Provedores antigos continuam recebendo as chamadas CRUD usuais e precisam de uma forma própria de verificar o resultado.
2. Use `PendingMutationTemplate` para oferecer uma consulta ao serviço. O identificador aparece no aviso padrão. Uma atualização da lista ou uma resposta inconclusiva mantém o bloqueio.
3. Após confirmação positiva, chame `ResolveMutationAsync(id, true, registroPersistido)`. Inclusão e alteração exigem o registro do servidor. Na exclusão, use `ResolveMutationAsync(id, true)`. Uma confirmação com ID antigo é ignorada. Chave de edição divergente é rejeitada.
4. Somente com confirmação de que a escrita não ocorreu, chame `ResolveMutationAsync(id, false)`. O usuário decide se quer tentar novamente. Não há reenvio automático.

A proteção local evita repetição no formulário. Garantir idempotência entre abas, processos e reinícios exige persistência no serviço. O teste de provedor rastreado verifica três IDs distintos e não vazios para inclusão, edição e exclusão. As regressões também cobrem confirmação duplicada, negativa e divergente.

## 132.3 · Reconexão e expiração durante a edição

O cenário `--recovery` usa Chromium e Blazor Server em loopback com retenção de oito segundos. Após digitar “Ana Maria”, o teste confirma que o servidor processou outro evento, encerra o WebSocket, reconecta e verifica os contadores do circuito. Em seguida, mantém o navegador offline até o servidor encerrar o circuito. Recarrega a página e reabre a mesma linha em um circuito novo.

| Etapa | Padrão, sem recuperação | Com recuperação |
|---|---|---|
| Reconexão ao circuito original | Ana Maria | Ana Maria |
| Novo circuito após expiração | Ana | Ana Maria |

O bUnit também reproduziu a perda do rascunho antes da correção. O objeto original permaneceu com “Ana”. No teste `Dispose_PendingWrite_RequiresReconciliationAndIgnoresLateCallback`, tanto o sucesso quanto a falha tardia geravam um callback no componente descartado. Ambos passaram de uma notificação para zero. A nova instância mantém o identificador pendente.

### Limites do armazenamento

- `Recovery` é opcional. A aplicação fornece um `DataGridFormRecovery<TItem, TKey>` estável e exclusivo por usuário, tela e fonte, acessível pelo próximo circuito. Limite o número de entradas e remova-as ao encerrar a sessão. Nunca compartilhe a instância entre usuários.
- Forneça uma cópia independente, inclusive dos membros mutáveis e tokens de concorrência. O formulário captura o rascunho ao ser descartado, inclusive na navegação. A validade de um rascunho comum é conferida no acesso. Uma operação incerta continua exigindo reconciliação. O mecanismo não sobrevive por conta própria à perda do processo, nem recupera digitação que não chegou ao servidor.
- Revalide o acesso e obtenha a linha atual antes de reabrir uma edição ou chamar `RestoreDraftAsync(linha)`. Para inclusão use `RestoreDraftAsync()`. Para exclusão pendente de uma linha já removida, a aplicação pode autorizar a conferência com a cópia preservada. Não use a cópia como prova de autorização.
- Os testes cobrem chave divergente, revogação de acesso, expiração, vínculo simultâneo, descarte e confirmação de alterações recuperadas. O host de ensaio atende apenas um usuário sintético por processo.

## 132.4 · Rolagem horizontal com receptor lento

O observador limita a entrega a uma chamada em andamento. Se houver alteração durante a espera, mede a geometria atual assim que possível. Uma falha permite uma repetição automática para a mesma posição. Desanexar o observador encerra o trabalho pendente. Uma promessa que nunca se resolve nem é rejeitada ainda impede novas entregas nesse vínculo.

Cada motor executou dez séries com o módulo real e um receptor controlado. A primeira chamada fica pendente durante 30 quadros com mudanças de posição e largura. O teste exige que a entrega final corresponda a 3.000 px e 330 px. A latência vai da mudança final até a invocação do receptor, sem incluir a conclusão de uma chamada remota.

| Motor | Chamadas antes → depois | Mediana em ms antes → depois | Máximo em ms antes → depois |
|---|---:|---:|---:|
| Chromium | 310 → 20 | 16,80 → 16,65 | 17,80 → 18,20 |
| WebKit | 310 → 20 | 16,00 → 15,50 | 16,00 → 17,00 |
| Firefox | 310 → 20 | 15,00 → 14,00 | 16,00 → 16,00 |

A redução de chamadas foi de 93,5% nesse cenário. As pequenas variações de tempo e os máximos maiores em dois motores não permitem concluir que a latência melhorou. Os testes de rejeição, nova posição, falha permanente e descarte mantiveram as contagens esperadas em todos os motores.

## 132.5 · Circuitos simultâneos e retenção

Cada versão executa três contextos Chromium com reconexão, validação com atraso simulado de 25 ms e 3.600 ciclos por cliente com pausa de um segundo. A carga inclui uma grade paginada com 100 mil registros e campos de formulário. Os dois ciclos extras por cliente pertencem à reconexão e à medição inicial de interações. A cada 25 ciclos e no início, o ensaio força a coleta e acompanha referências fracas da tela, grade e campo principal. O heap gerenciado é compartilhado. As medianas inicial e final consideram as três leituras do processo em cada extremo.

| Indicador | Antes · `0ca8a22` | Depois · `444b6be` |
|---|---:|---:|
| Duração da fase de ciclos por cliente | 3.660,5 a 3.660,6 s | 3.656,2 s |
| Aberturas / conexões / encerramentos / descartes | 3 / 6 / 3 / 3 | 3 / 6 / 3 / 3 |
| Amostras / referências acompanhadas | 435 / 32.418 | 435 / 32.418 |
| Máximo de referências vivas após coleta | 0 | 0 |
| Heap inicial mediano em bytes | 14.524.760 | 14.868.784 |
| Heap final mediano em bytes | 7.165.152 | 9.714.176 |
| Maior leitura em bytes | 14.692.952 | 14.925.472 |
| Mediana dos ciclos 25 a 500 em bytes | 9.758.348 | 9.661.560 |
| Mediana dos ciclos 1.625 a 2.100 em bytes | 9.523.396 | 9.587.836 |
| Mediana dos ciclos 3.125 a 3.600 em bytes | 7.466.876 | 9.520.760 |

A leitura final mediana ficou 2.549.024 bytes acima da base. As três janelas de 20 coletas por cliente mostram queda na base e valores próximos entre si no lote 132. Não houve sobreviventes entre os objetos rastreados. Esses dados não demonstram economia de memória nem descartam retenção em outros objetos. Para investigar a diferença, repetir em processos sequenciais isolados e comparar os tipos retidos se ela persistir.

Os ensaios ocorreram em processos distintos com sobreposição parcial na mesma máquina. Cada circuito durou cerca de 61 minutos, sem extrapolação para uma sessão individual de várias horas. A carga paginada não exercita a virtualização horizontal nem o formulário CRUD. A proteção adicional de ações personalizadas em `6638d03` foi testada separadamente e não integra o binário desse ensaio.

O verificador exige a sequência de amostras, a duração mínima, os contadores de conexão e descarte, três referências novas por montagem e ausência de sobreviventes de coletas anteriores ou na última coleta. Antes, o ensaio apenas imprimia as amostras de memória. Agora o verificador encerra com erro diante de divergências. Cinco testes exercitam sobrevivência transitória, retenção persistente e final, perda de referência e ausência de coleta.

## Reprodução

```powershell
$h = 'benchmarks/Omni.Blazor.Interactions'
$b = 'test/Omni.Blazor.BrowserTests'
dotnet test test/Omni.Blazor.Tests -c Release
dotnet build $h -c Release
pwsh "$h/bin/Release/net10.0/playwright.ps1" install chromium firefox webkit
dotnet run --project $h -c Release --no-build -- --recovery
python -B "$h/test_verify_retention.py"
$log = Join-Path $env:TEMP 'omni-132.log'
dotnet run --project $h -c Release --no-build -- 3600 1000 3 true 25 > $log
python -B "$h/verify_retention.py" $log
dotnet build src/Forneria.Demo/Forneria.Demo -c Release
dotnet build $b -c Release
$env:OMNI_BROWSER_HOST = 'server'
foreach ($engine in 'chromium','firefox','webkit') {
    $env:OMNI_BROWSER_ENGINE = $engine
    dotnet test $b -c Release --no-build --filter 'FullyQualifiedName~GridViewportDeliveryTests|FullyQualifiedName~GridWindowBrowserTests' --logger 'console;verbosity=detailed'
}
```

Para o comparativo de memória, execute o mesmo comando de 3.600 ciclos em cada revisão e use o verificador do lote 132 nos dois arquivos. Para reproduzir a rolagem anterior, use o teste novo com o módulo JS da base. A asserção de duas entregas por série deve falhar.

Para WebAssembly, publique o host e repita o laço de motores acima após preparar a raiz estática.

```powershell
$root = Join-Path $env:TEMP 'omni-132-wasm'
dotnet publish src/Forneria.Demo/Forneria.Demo.Wasm -c Release -o $root
python scripts/prepare_github_pages.py "$root/wwwroot" "/Omni.Blazor" --routes-from src/Forneria.Demo/Forneria.Demo.Pages --routes-from src/Forneria.Demo/Forneria.Demo.Wasm
$env:OMNI_BROWSER_STATIC_ROOT = "$root/wwwroot"
$env:OMNI_BROWSER_PATH_BASE = "/Omni.Blazor"
$env:OMNI_BROWSER_HOST = 'wasm'
```

A suíte principal passou com 2.813 testes e a do gerador de manifesto com 64. Os oito casos selecionados da grade passaram nas seis combinações de host e motor, totalizando 48 execuções. A matriz da grade foi executada antes da proteção adicional de ações personalizadas. A publicação WebAssembly local ocorreu sem a carga opcional wasm-tools. A recuperação foi exercitada separadamente em Blazor Server. Não houve validação com serviço externo de produção.
