# Validação dos editores, janelas remotas e circuitos simultâneos

## Renderização dos formulários

Os testes contam chamadas de `OnAfterRender` do editor, separando a renderização
do próprio componente das atualizações de seus descendentes. A referência anterior
foi executada com os mesmos testes contra a DLL anterior à alteração.

| Operação | Renderizações adicionais antes | Depois |
|---|---:|---:|
| Validar cadastro estático, primeiro editor textual do OmniDataForm | 2 | 0 |
| Salvar rascunho inválido, editor do OmniDataGridForm | 1 | 0 |

O resumo recebe as notificações de validação em uma região própria. Os campos
gerados mantêm suas assinaturas do EditContext. Grupos, templates, conteúdo
customizado, regras condicionais e callbacks de estado preservam a atualização
integral. A lista de estados publicada para ValidationStateChanged utiliza os
campos já resolvidos, evitando uma busca linear por propriedade dentro do laço.

A ação de salvar na grade delega a atualização ao formulário e ao coordenador
de persistência. A regressão confere que o rascunho inválido exibe a mensagem,
mantém o registro original e permite corrigir e salvar. Os números acima
medem renderizações, não tempo de pintura nem ganho percentual no WASM.

## Rolagem de dados remotos

O ensaio de Chromium local em Release usa um provedor simulado. Em Server e WASM,
`OmniDataGrid` com `Virtualize=true`, `MaxUnpagedItems=1000` e total de 100.000
registros termina a rolagem no item 1.000. Em `OmniDataGrid.razor.cs`, a carga
sem paginação define Skip zero e Top igual ao limite. O corpo virtualizado em
`OmniDataGrid.razor` percorre a coleção local da janela já carregada.

No mesmo host, `OmniVirtualize` com `ItemsProvider` buscou as posições 50.000,
100.000 e 1. Foram observadas 21 linhas montadas em cada parada, com altura fixa
de 36 px e janela de 360 px. O provedor respeita o token da solicitação e simula
25 ou 300 ms de latência. O teste não usa uma API externa.

**Decisão de projeto.** Manter a semântica atual da grade. Uma futura modalidade
de rolagem remota contínua deve solicitar janelas por índice, invalidar operações
anteriores ao filtrar ou ordenar e preservar identidade de seleção e edição fora
da janela. Antes de habilitá-la para grupos, hierarquia ou totais, definir como
o provedor representa linhas expandidas e agregações. Aumentar MaxUnpagedItems
sozinho amplia o volume transferido na carga inicial.

## Cancelamento durante o descarte

O cancelamento de `unobserveDialogActivation` no OmniDialogHost interrompia a
limpeza dos overlays ativos. A regressão falhou com TaskCanceledException e
passou após limitar o tratamento ao descarte. Também há cobertura para descarte
durante captura de foco, cancelamento na remoção do Popover, liberação da rolagem
do Drawer temporário e remoção do gesto de arraste do BottomSheet modal.
Os testes de descarte repetido conferem uma única liberação por recurso.

## Quatro circuitos simultâneos

Quatro contextos Chromium independentes mantiveram quatro instâncias ativas
do host Server em 60 ciclos. Cada ciclo montou quatro formulários de 500 campos,
editou um valor específico por instância e conferiu 499 erros em cada formulário.
A remoção liberou as referências fracas monitoradas nos 240 casos.

| Leitura do heap gerenciado do servidor | Bytes |
|---|---:|
| Mediana após remoção, ciclos 1 a 10 | 28.412.228 |
| Mediana após remoção, ciclos 51 a 60 | 27.789.952 |
| Maior leitura com formulários montados | 41.217.672 |

A leitura agrega o processo e inclui aquecimento. Os circuitos continuam abertos
durante as coletas. O ensaio não testa o período de retenção após desconexão.

Para reproduzir, seguir a preparação em [Carga gerenciada](carga-gerenciada.md)
e executar no host correspondente, substituindo a porta se necessário.

```powershell
python benchmarks/Omni.Blazor.ManagedLoad/windows_and_circuits.py http://127.0.0.1:53975 server 60
python benchmarks/Omni.Blazor.ManagedLoad/windows_and_circuits.py http://127.0.0.1:53975 wasm
```

O fluxo manual e por versão executa dez ciclos Server por padrão e preserva os
resultados em JSONL. A versão normal do demo não inclui a rota de medição.

## Histórico de latência no CI

A [série de referência](../../scripts/interaction-history.json) registra o p95
em milissegundos por execução Chromium e host. Para teclado, foram utilizados
os TRX das execuções [50559735038](https://github.com/afernandes/Omni.Blazor/actions/runs/50559735038),
[50628630077](https://github.com/afernandes/Omni.Blazor/actions/runs/50628630077),
[50628667058](https://github.com/afernandes/Omni.Blazor/actions/runs/50628667058),
[50638608141](https://github.com/afernandes/Omni.Blazor/actions/runs/50638608141) e
[50638643087](https://github.com/afernandes/Omni.Blazor/actions/runs/50638643087).
As três últimas também contêm a série de ponteiro nos três painéis. Ensaios com
carga simulada ou formato incompatível ficaram fora do cálculo.

| Interação | Aviso Server (ms) | Aviso WASM (ms) |
|---|---:|---:|
| Teclado até o quadro | 90,2 | 65,4 |
| Ponteiro no AutoComplete | 95,8 | 63,0 |
| Ponteiro no MultiSelect | 63,8 | 29,6 |
| Ponteiro no EntityPicker | 63,4 | 30,0 |

Mantido o critério de aviso somente acima de duas vezes o maior p95 da série
correspondente. Com poucas execuções por ambiente, esses avisos servem para
investigação. A ausência de amostras obrigatórias ou dados incompatíveis
continua bloqueando a verificação. Para atualizar a referência, conferir os
TRX das execuções bem-sucedidas, preservar IDs e unidades, revisar os limites
e executar os testes Python antes de aceitar o novo histórico.
