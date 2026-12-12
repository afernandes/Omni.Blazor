# 04 · Qualidade da implementação

## Onde a complexidade se concentra

A soma de markup e parcial homônimo chega a 3.588 linhas em OmniDataGrid, 1.964 em OmniDataGridForm, 1.790 em OmniDataForm, 1.118 em OmniGantt e 1.095 em OmniChart. A contagem inclui comentários e ignora parciais de outros nomes. Serve para selecionar revisões, sem equivalência com complexidade ciclomática.

O exemplo mais relevante é `Components/Data/OmniDataGrid.razor.cs`, linhas 232–258 e 415–443. A leitura revalida a chave e o modo controlado após aguardar. A escrita captura o estado, aguarda código externo e só então atribui sequência. A12 reproduz a inversão. Extrair somente a coordenação da persistência, mantendo composição das colunas e renderização no componente, reduz o custo de testar reentrância.

## Referências internas

- `Services/NotificationService.cs` publica snapshots e invoca observadores fora do bloqueio. Preservar o isolamento da coleção e o cancelamento da expiração. O snapshot protege a lista, sem garantir imutabilidade profunda das mensagens.
- `Components/Inputs/OmniAutoComplete.razor.cs`, linhas 311–370, coordena cancelamento e duas modalidades de descarte. O caminho assíncrono libera a referência mesmo se a liberação do handle falhar. Usar como modelo em A10.
- `Services/DialogService.cs`, linhas 20–76 e 196–208, usa continuações assíncronas no TCS. A coleção e o contador dependem de serialização pelo chamador. Documentar afinidade com dispatcher. O host remove a inscrição no descarte, sem contrato explícito sobre tarefas ainda pendentes. Testar remontagem do host com diálogo aberto antes de decidir se o serviço deve cancelar.

## Manutenção

As duas políticas de HTML, JS e C#, atendem contextos distintos. Compartilhar casos de teste é mais seguro que exigir implementação idêntica. Evitar abstração universal para filas, formulários e overlays. O padrão de concorrência comum é descartar resultados antigos, mas há diferenças entre leitura, gravação e eventos canceláveis.

O [diagnóstico de formato](evidencias/formato.txt) separa 21 ocorrências de espaço e quatro de importação. Não houve formatação automática. Tratar em alteração isolada, sem misturar correções funcionais. O scanner não prova ausência de código morto, boxing ou exceções em outros caminhos.
