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

A recuperação de rascunhos permanece opcional e desligada em `--http`. O modo `--recovery` compara as duas configurações. A API de ensaio guarda uma linha sintética e um recibo em memória por execução. A deduplicação e a verificação de versão são responsabilidades do servidor. Cada aplicação precisa validar seu próprio armazenamento, autenticação, concorrência entre instâncias e comportamento após reinício.

## Resultados locais em Chromium e Blazor Server

O modo HTTP registrou dois circuitos, quatro POSTs, uma atualização, uma consulta de recibo, dois conflitos e três validações, com um cancelamento. Para separar a validação de submissão daquela disparada pela edição, o formulário do ensaio usa ValidationDelay de 60 segundos. O envio explícito ignora esse atraso.

Na investigação de uma falha intermitente, o campo já continha “AnaAna Maria” antes do corte da conexão. O ensaio agora aguarda o valor inicial, foca o campo e verifica o conteúdo antes do corte e depois da reconexão. Há uma verificação separada das contagens de circuitos e conexões. A observação não demonstra perda de rascunho durante a reconexão.

Em duas execuções finais de recuperação, o mesmo circuito preservou “Ana Maria” nas duas configurações. Após a expiração, o novo circuito mostrou “Ana” com a recuperação desligada e “Ana Maria” com ela ligada. Passaram também os 109 testes direcionados de OmniDataGridForm, OmniDataForm e OmniExitPrompt.
