# Gravação e validação por HTTP

Na raiz do repositório, com o Chromium do Playwright instalado, execute cada modo em um processo separado.

```powershell
dotnet run --project benchmarks/Omni.Blazor.Interactions -c Release --no-launch-profile -- --http
dotnet run --project benchmarks/Omni.Blazor.Interactions -c Release --no-launch-profile -- --recovery
```

## Critérios de regressão

- Duas abas do mesmo contexto abrem a versão 1 em circuitos Blazor Server distintos. O provedor usa HttpClient para acessar o Kestrel local em uma porta dinâmica.
- Na primeira gravação, o servidor atualiza a linha e registra o recibo sob o mesmo bloqueio, depois interrompe a conexão. A grade deve mostrar o identificador pendente. Consultar o recibo deve atualizar a linha sem repetir o POST.
- A segunda aba tenta salvar a versão 1 com outro identificador. O servidor deve devolver 409 e a grade deve manter o texto digitado no editor.
- O ensaio envia mais dois POSTs diretamente à API. Repetir o pedido original deve devolver a versão 2. Alterar o conteúdo mantendo o identificador deve produzir 409. O estado final deve continuar na versão 2.
- A validação remota rejeita um nome. Na tentativa seguinte o ensaio aguarda a chegada do pedido ao servidor antes de desmontar o formulário. O servidor precisa observar o cancelamento. Após remontar, uma entrada válida deve produzir uma única submissão aceita.

## Limites

A recuperação de rascunhos permanece opcional e desligada em `--http`. O modo `--recovery` compara as duas configurações. A API de ensaio guarda uma linha sintética e o recibo em SQLite temporário. Cada operação abre uma conexão física nova, com pooling desativado. A alteração condicional por versão e a inserção do recibo usam a mesma transação. O arquivo é removido ao encerrar o ensaio. A deduplicação e a verificação de versão são responsabilidades do servidor. Cada aplicação precisa validar seu próprio armazenamento, autenticação, concorrência entre instâncias e comportamento após reinício.

## Primeira rodada em Chromium e Blazor Server (antes do SQLite)

O modo HTTP registrou dois circuitos, quatro POSTs, uma atualização, uma consulta de recibo, dois conflitos e três validações, com um cancelamento. Para separar a validação de submissão daquela disparada pela edição, o formulário do ensaio usa ValidationDelay de 60 segundos. O envio explícito ignora esse atraso.

Na investigação de uma falha intermitente, o campo já continha “AnaAna Maria” antes do corte da conexão. O ensaio agora aguarda o valor inicial, foca o campo e verifica o conteúdo antes do corte e depois da reconexão. Há uma verificação separada das contagens de circuitos e conexões. A observação não demonstra perda de rascunho durante a reconexão.

Em duas execuções finais de recuperação, o mesmo circuito preservou “Ana Maria” nas duas configurações. Após a expiração, o novo circuito mostrou “Ana” com a recuperação desligada e “Ana Maria” com ela ligada. Passaram também os 109 testes direcionados de OmniDataGridForm, OmniDataForm e OmniExitPrompt.

## Matriz com SQLite, navegação e validação remota

```powershell
$projeto = 'benchmarks/Omni.Blazor.Interactions'
dotnet build $projeto -c Release
foreach ($motor in 'chromium', 'firefox', 'webkit') {
    foreach ($modo in '--http', '--navigation') {
        dotnet "$projeto/bin/Release/net10.0/Omni.Blazor.Interactions.dll" $modo $motor
        if ($LASTEXITCODE) { throw "Falha em $modo com $motor" }
    }
}
```

O ensaio de HTTP verifica cinco consultas de validação por motor. Um nome inválido e uma resposta 503 devem impedir o envio. A terceira requisição é cancelada ao desmontar o formulário. A quarta ignora o cancelamento por substituição e fica retida no servidor até a quinta produzir uma submissão válida. A resposta antiga retorna inválida e deve ser descartada sem repor a mensagem nem duplicar a submissão. O tratamento do 503 pertence ao validador de ensaio.

No WebKit, uma rodada inicial expirou antes de o servidor observar o pedido pendente. O ensaio agora aguarda a confirmação da edição pelo circuito antes de enviar. A concorrência usa validação explícita seguida de submissão, porque um segundo clique no mesmo OmniButton em execução é bloqueado por projeto.

O banco SQLite pertence apenas ao host de testes. Os pedidos das duas abas usam cópias da mesma versão e chegam em ordem controlada. A leitura do recibo ocorre em outra conexão. Não houve reinício de processo, corrida simultânea entre servidores nem integração com banco externo.

Consulte também a [medição de sessões e descarte](sessoes-isoladas.md).

## Acessibilidade dos fluxos críticos

Na execução local, os modos HTTP e navegação passaram em Chromium, Firefox e WebKit com Blazor Server. No modo HTTP, cada motor confirmou dois circuitos, quatro POSTs, uma atualização, uma leitura do recibo, dois conflitos e cinco consultas de validação. Passaram os 261 testes direcionados de grade, formulários e proteção de saída. Após integrar a correção do Scheduler, passaram os 3.046 testes da biblioteca. Em Blazor Server, as classes DataFormBrowserTests, AdvancedControlAccessibilityBrowserTests e NavigationFocusBrowserTests passaram em 33 casos por motor, totalizando 99 execuções.

O CI reproduziu contraste insuficiente no dia de fim de semana em tema escuro. A verificação local com axe mediu 3,74 para 1 no texto de 11 px (#d73337 sobre #1b1715). Usando o token `--omni-danger-text`, a cor #ff9a9a sobre o mesmo fundo tem contraste calculado de 8,76 para 1. O teste SchedulerForm_WeekendHeader_MeetsContrastInBothThemes abre a semana inteira para exercitar sábado e domingo inclusive em dias úteis. Antes da correção falhava nos dois cabeçalhos. Depois, passou nos três motores.

O Playwright localiza o recibo em um alerta pelo identificador e o botão pelo nome acessível. O teste coloca o foco no botão e envia Enter. Verifica também o conflito como alerta, o resumo dos erros, a caixa de texto pelo nome acessível, o estado inválido e sua remoção após a resposta válida. O foco por código não testa toda a ordem de tabulação.

### Verificação humana pendente

Seguir o [roteiro assistivo](95-homologacao-assistiva.md) e registrar versão do leitor, sistema, navegador, dispositivo, texto anunciado e posição do foco. Nos fluxos abaixo, comparar NVDA no Windows e VoiceOver em dispositivo Apple. Fazer também a rodada por toque em dispositivo físico.

| Fluxo | Ação | Sinal esperado |
| --- | --- | --- |
| `/showcase/data-form` | Enviar dados inválidos, localizar o campo com erro e corrigi-lo | O leitor identifica o campo e o erro. A mensagem antiga deixa de ser anunciada após a correção. |
| `/showcase/data-grid-form` | Abrir a edição pelo teclado e cancelar | O leitor identifica o editor. A navegação fica no modal e o foco retorna à ação de origem ao fechar. |
| Aplicação de teste com gravação inconclusiva | Interromper a resposta depois da gravação e consultar o recibo com Tab e Enter | A pendência é anunciada, o botão é alcançável e a confirmação ocorre uma vez. |
| Aplicação de teste com duas abas | Salvar uma versão desatualizada e voltar ao editor | O conflito é anunciado e o texto digitado continua disponível. |
