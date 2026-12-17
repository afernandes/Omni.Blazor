# Recuperação de rascunhos e gravações interrompidas

Um rascunho contém alterações ainda não confirmadas. Um recibo identifica uma gravação enviada cujo resultado precisa ser consultado. Restaurar um rascunho apenas reabre a edição. Restaurar um recibo bloqueia uma nova gravação até a aplicação reconciliar a anterior.

## Como experimentar

Em **Showcase → DataGrid Form → Recuperação de rascunho**, escolha **Experimentar recuperação**, clique em **Editar**, altere o nome de Ana e clique em **Recriar formulário**. Ao editar novamente, o campo mostra o texto guardado. Para excluir a cópia, recrie o formulário e escolha **Descartar alterações**. A linha original permanece intacta até a confirmação do salvamento.

O exemplo usa um editor inline e uma cópia por instância da página. A troca da chave recria a grade sem reutilizar seu estado interno. A página perde a cópia se for encerrada. Consulte o [exemplo executável](../src/Forneria.Demo/Forneria.Demo.Pages/Pages/Showcase/Data/DataGridFormPage.razor.cs).

## Escolha do mecanismo

| Contexto | Comportamento |
| --- | --- |
| Mesmo circuito Server, interrupção temporária | A edição pode continuar no próprio componente após reconexão. |
| Nova instância, com o mesmo objeto de recuperação | A grade anterior deposita uma cópia ao ser descartada. |
| Processo encerrado antes do descarte | A aplicação depende de uma cópia já armazenada fora do processo. O último texto digitado pode ainda não ter chegado ao servidor. |
| Resultado de gravação desconhecido | Consulte o serviço pelo identificador da operação antes de liberar o formulário. |

### OmniDataGridForm

1. Crie uma instância de `DataGridFormRecovery<TItem, TKey>` por usuário, organização, tela, fonte e edição independente. Use um vínculo exclusivo por formulário ativo. Recrie a árvore com `@key` ao mudar de contexto.
2. Forneça uma função de cópia que crie um novo objeto com os campos permitidos, a chave e os tokens necessários para salvar. Copie também objetos mutáveis aninhados. Evite senhas, credenciais e informações alheias à edição. Em atualizações parciais, combine os campos autorizados com a linha atual no serviço para preservar os valores omitidos.
3. Atribua o objeto a `Recovery`. Para receber uma cópia durante a edição, configure `CheckpointChanged`. O argumento é uma cópia independente ou `null` para remover o registro. O callback é síncrono e deve ser rápido. Uma aplicação com armazenamento assíncrono pode encaminhá-lo para uma fila limitada e ordenada por edição. Observe erros e preserve a ordem das exclusões. Não use `async void`.
4. Para reabrir após reinício, obtenha a última cópia autorizada no serviço e chame `TryImport` em um objeto vazio antes de montar a grade. A aplicação deve verificar a procedência, o titular, a fonte e a validade da sessão. O método preserva a data de captura e rejeita cópias comuns expiradas. Recibos pendentes exigem conferência mesmo após o prazo. Remova os dados do usuário no logout e mantenha o histórico das operações no serviço conforme a política da aplicação.
5. Busque a linha atual autorizada para alteração e chame `RestoreDraftAsync(linha)`, ou permita que o usuário clique em **Editar**. Para inclusão, use `RestoreDraftAsync()`. Uma chave divergente ou acesso revogado impede a reabertura. A cópia não concede permissões.

A biblioteca não escolhe banco, armazenamento do navegador nem credenciais. O callback não confirma durabilidade. Se a aplicação encerrar antes da gravação da cópia, essa versão pode se perder. Use o provedor rastreado para manter o histórico confiável das gravações.

### OmniDataForm independente

O modelo pertence à aplicação. Use `FieldChanged` para copiar apenas os campos permitidos e passe o modelo reconstruído ao formulário após o usuário decidir retomar. Um formulário pode ser válido mesmo quando a persistência ainda não foi confirmada. Limpe o rascunho apenas depois da confirmação ou do descarte explícito.

Ative `GuardNavigationWithUnsavedChanges` para pedir confirmação ao trocar de rota, fechar ou recarregar. O padrão no DataForm independente é desligado. Na grade, o padrão é ligado. Ao restaurar um modelo independente, marque os campos recuperados como modificados no `EditContext` com `NotifyFieldChanged` se quiser proteção imediata. Após salvar com sucesso, use `MarkAsUnmodified()` e atualize a renderização. Ao sair do navegador a mensagem é controlada pelo próprio navegador.

## Versão e retorno da gravação

- Configure `VersionSelector` para retornar uma versão estável e não vazia do registro, por exemplo um ETag. A grade conserva a versão original durante a edição e na cópia. Se a versão da linha mudar, a alteração ou exclusão é bloqueada e a aplicação recebe `Conflict`. O rascunho continua disponível para comparação. O serviço ainda precisa verificar a versão de forma atômica na gravação.
- Implemente `IDataGridFormTrackedProvider` para receber o identificador da operação. O serviço deve associá-lo à escrita e permitir consulta autorizada. Uma resposta interrompida ou incompatível não justifica uma segunda tentativa automática.
- Em `PendingMutationTemplate`, ofereça a consulta do resultado. Se confirmado, use `ResolveMutationAsync(id, true, registro)` para inclusão e edição ou `ResolveMutationAsync(id, true)` para exclusão. Se o serviço confirmar que a operação não ocorreu, use `ResolveMutationAsync(id, false)`. Se ainda houver dúvida, mantenha a operação pendente.
- Depois de uma gravação confirmada com erro ao recarregar a grade, o botão **Atualizar** repete somente a leitura. O evento `OperationFailed` mantém a exceção para diagnóstico. Um template de erro personalizado pode chamar `RefreshAsync` para recarregar.
