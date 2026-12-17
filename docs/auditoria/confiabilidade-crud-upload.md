# Confiabilidade de CRUD, upload, seleção e entrada de dados

Auditoria de 17/12/2026. O Playground permaneceu pausado. O ponto de partida foi o conteúdo dos seis commits do PR #153.

## 1. OmniDataGridForm

Duas regressões substituem o objeto de uma lista por outro com a mesma chave depois de abrir a edição ou a confirmação de exclusão. Antes, as operações atingiam o novo registro. Agora o formulário exige a instância original na mutação local e informa Conflict com o registro atual. O rascunho de edição permanece disponível.

A verificação é optativa no coordenador interno e foi ativada pelo OmniDataGridForm. Uma alteração em propriedades do mesmo objeto não troca a referência. O provedor remoto continua responsável por verificar a versão persistida. A suíte cobre também os casos de conflito remoto, resposta perdida, reconciliação, descarte e nova tentativa explícita.

## 2. Upload

- O OmniFileUpload ignora eventos originados em um seletor anterior, uma seleção vazia e eventos posteriores ao descarte. Evita ainda limpar o seletor ativo depois de uma remoção assíncrona. A lista aceita preserva os inputs de origem necessários à leitura.
- A biblioteca entrega IBrowserFile ao consumidor. O envio HTTP é responsabilidade da aplicação. No showcase, UploadFileContent agora verifica a quantidade de bytes lidos antes de aceitar o fim do stream ou escrever um bloco excedente. Antes, a cópia de dois bytes terminava normalmente quando o tamanho declarado era um ou três.
- Os testes usam o código do showcase vinculado ao projeto de testes. Cobrem truncamento, excesso, cancelamento durante a transferência, liberação da origem e preservação do destino. Os testes do servidor de demonstração usam arquivos controlados.

## 3. DataGrid após atualização remota

Uma linha previamente selecionada que deixou de ser elegível ainda recebia tabindex zero. A sincronização agora procura uma linha elegível sem modificar a seleção controlada pelo consumidor. Outro teste confirmou que a substituição por objeto diferente de valores iguais encerra a edição da instância anterior.

## 4. Datas e culturas

- O calendário usa posições vazias nos dias anteriores a 01/01/0001 ou posteriores a 31/12/9999. Os botões de navegação, as teclas de deslocamento e a escolha de anos respeitam os extremos. O intervalo abre com dois meses distintos mesmo em dezembro de 9999.
- No DatePicker de DateOnly, 13:45 não escolhe mais a data atual. Os testes de pt-BR e en-US verificam 03/04/2026 como 3 de abril e 4 de março, respectivamente, e a representação do intervalo.
- Um horário sem deslocamento conserva o tipo do DateTime vinculado. Um instante com deslocamento explícito é convertido antes de testar o dia. Por exemplo, 2026-04-03T23:30:00-03:00 resulta em 2026-04-04T02:30:00Z com vínculo UTC. A conversão local usa o ambiente de execução. Não foi criada uma API de seleção de fuso.

## 5. Numeric e MaskedTextBox

- A entrada 2147483648 em um int e o incremento no limite do int podiam publicar zero. Incrementar decimal.MaxValue lançava exceção. O valor anterior é preservado nesses casos.
- O teste de cultura confirma o valor decimal 9007199254740993,01 em duas convenções de separadores. O navegador faz uma verificação preliminar da colagem e a conversão tipada permanece no .NET.
- O Numeric valida o texto resultante da substituição parcial e usa os separadores do componente. Ao editar 1234,56 com duas casas automáticas, o cursor na posição 2 era deslocado para 7. A posição ficou em 2 após o ajuste.
- A regressão de máscara verificou a substituição do trecho central de 123.456.789-01 por 987 com espaços na colagem. O sufixo foi preservado com a implementação existente.

## 6. Serviços por escopo

O teste de injeção de dependências confirma serviços de diálogo e atalhos distintos em dois escopos. O serviço de atalhos publica registros após a chamada JS e remove todos os handlers do dicionário antes de começar a aguardar o desligamento. A remoção de um registro concluído após descarte ocorre uma vez. O componente usa uma revisão para descartar registros que perderam a validade durante uma troca de atalho.

## 7. Medições de desempenho

Medições locais em Release com bUnit no cenário em que nenhuma linha é elegível. As contagens incluem o ciclo de renderização inicial do componente.

| Medição | Antes | Depois |
| --- | ---: | ---: |
| Avaliações de RowSelectable com 100 linhas | 20.700 | 700 |
| Avaliações de RowSelectable com 300 linhas | 182.100 | 2.100 |
| Bytes alocados em 1.000 recálculos de estilos sem colunas fixas | 256.000 | 0 |

O índice de teclado já sincronizado elimina uma busca por linha quando não há opção elegível. O recálculo de estilos percorre as colunas diretamente e evita criar uma lista temporária. A medição de bytes usa GC.GetAllocatedBytesForCurrentThread após 100 chamadas de aquecimento, isolando o método de recálculo. Não mede o custo da página inteira. Os testes também verificam remoção de estilos ao descongelar colunas, redimensionamento e virtualização horizontal.

## Validação local

Os builds Release de Server e WebAssembly terminaram sem avisos ou erros. Foram aprovados 2.992 testes da biblioteca, 66 do gerador de manifesto e 42 dos scripts. A verificação de formatação dos arquivos C# passou com um aviso ao carregar a solução. A análise de segurança assíncrona e a de literais de localização passaram.

| Host | Chromium | Firefox | WebKit |
| --- | ---: | ---: | ---: |
| Server | 28 | 28 | 28 |
| WebAssembly | 25 | 25 | 25 |

As 159 execuções focadas usam os filtros DataGridFormBrowserTests, CalendarInteractionBrowserTests, MaskedInputBrowserTests, Numeric_, HotkeysBrowserTests, Upload_DefaultHost e Edit_F2AndEnter. Server inclui também DemoUploadHostTests. Os três casos exclusivos do servidor exigem o host ASP.NET Core e a transferência de arquivos controlados. A cobertura de navegador não comprova concorrência em banco de dados real ou integração com um armazenamento de produção.

Após o ajuste final de conversão de instantes UTC, os cinco cenários de calendário foram repetidos nas seis combinações, com 30 aprovações. Essas repetições não foram somadas às 159 execuções da matriz.
