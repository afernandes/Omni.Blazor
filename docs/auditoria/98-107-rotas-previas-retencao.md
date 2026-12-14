# Lotes 98 a 107 · Rotas, prévias e retenção de memória

## Publicação e escopo

O [PR 122](https://github.com/afernandes/Omni.Blazor/pull/122) integrou os lotes 90 a 97. O [deploy](https://github.com/afernandes/Omni.Blazor/actions/runs/49273043387) publicou essa revisão no Showcase. Os resultados das funcionalidades seguintes correspondem ao site de teste local.

A [matriz de cobertura](evidencias/evolucao/playground-107.json) tem 122 prévias diretas, 97 demonstrações sob demanda, 91 exemplos compilados, 1.940 membros exploráveis e 1.248 controles automáticos. A contagem de controles inclui o editor do trecho Razor. Nem todo parâmetro altera a demonstração em execução.

| Lote | Mudança | Regressão |
| --- | --- | --- |
| 99 | O gerador do GitHub Pages escreve também um índice para cada diretório de rota estática | Conferir abertura e recarga com e sem barra final, consulta e fragmento. Preservar arquivos existentes e ignorar rotas parametrizadas |
| 100 | SecurityCode, MentionInput e PickList | Mascarar o código, mantê-lo fora do trecho Razor, limpar o valor na troca de prévia e selecionar uma menção com Enter |
| 101 | DataFilter com pedidos locais e TreeGridColumn com hierarquia | Alterar títulos e rótulos e conferir a prévia e o código |
| 102 | Message, Citation e PromptInput | Conferir a referência numérica com texto vazio e o envio local sem provedor de IA |
| 103 | Col, Masonry, SplitView e SplitAsideLabel | Editar conteúdo em 390 px sem transbordamento do documento |
| 104 | Coleções, destaques e histórico de eventos | Codificar rótulos, conservar o último valor válido e abrir os exemplos depois da troca de componente |
| 105 | Perfis de retenção de diálogos e painéis | Medir referências fracas às raízes fechadas e comparar contadores após coleta |
| 106 | [Roteiro assistivo](95-homologacao-assistiva.md) e [evidências por rota](evidencias/evolucao/revisao-106.json) | Verificar a existência de roteiro para cada rota inconclusiva |
| 107 | [Resumo de cobertura](evidencias/evolucao/resumo-107.json), desempenho e empacotamento | Comparar a cobertura com o lote 97 e verificar os contratos anteriores |

## Defeitos reproduzidos

- A posição absoluta do SplitView fazia a área principal interceptar cliques no exemplo compilado. A prévia agora delimita a área de posicionamento e pintura.
- O texto do botão de adicionar condição do DataFilter tinha contraste insuficiente. O tema passou a usar os tokens de primeiro plano apropriados no repouso e ao passar o ponteiro.
- O descarte do OmniDiagramCanvas durante a importação do JavaScript invalidava a referência .NET antes da serialização e encerrava o circuito Server. A inicialização e a liberação agora são serializadas. O teste de descarte verifica o tempo de vida da referência. A reprodução com CPU limitada a um quarto da velocidade passou após a correção em 96 trocas de prévia.

## Retenção de memória

O [perfil do Chromium](evidencias/evolucao/retencao-105.json) usa páginas independentes, uma abertura de aquecimento, referências fracas e coleta explícita antes de cada medição. Após 125 e 250 ciclos por componente, nenhum elemento raiz fechado continuava alcançável. A variação final de nós foi zero para o diálogo e seis para o painel. Os ouvintes passaram de 27 a 40 e de 28 a 41, respectivamente, até a metade da execução. Permaneceram nesses valores ao final. A memória JavaScript aumentou cerca de 1,5 MB por cenário. Os dados não determinam a causa da variação dos ouvintes ou do heap e não excluem retenção de outros objetos.

Para repetir, execute `python scripts/overlay_retention.py artifacts/site/wwwroot artifacts/visual/overlay-retention.json --cycles 250` depois da preparação do site e da criação do diretório de saída. A execução prolongada da regressão visual também inclui esse passo.

## Validação e preparação de versão

Passaram 2.700 testes da biblioteca, 30 testes dos scripts, dois dos comparadores visuais e 15 dos scripts de publicação. O axe não encontrou violações nas 134 rotas, nas 122 prévias e nos 25 estados dinâmicos. Passaram as 12 comparações visuais, as 44 rotas de layout, as 70 amostras nos dois temas e os [144 cenários de zoom](evidencias/evolucao/zoom-107.json). A avaliação humana das 21 rotas continua aberta para NVDA, VoiceOver e toque físico.

Os [perfis locais](evidencias/evolucao/desempenho-107.json) cobriram 15 ciclos de navegação e 30 do Playground. Os sete limites de navegação foram atendidos. O percentil 95 foi de 513,04 ms na grade e 151,04 ms nas abas. Outras suítes rodavam na mesma máquina.

O [ensaio de release](https://github.com/afernandes/Omni.Blazor/actions/runs/49273428662) da revisão `09f41ef` gerou a candidata `0.12.1-alpha.0.30` com publicação desativada. Os oito pacotes e oito arquivos de símbolos passaram na conferência de integridade. As verificações de compatibilidade binária e do consumidor passaram. A comparação acumulada com `v0.12.0` registrou 166 adições, nenhuma remoção e a alteração já conhecida em `--omni-fg-soft`. A numeração de ensaio depende do histórico Git. Não foi criada tag de versão estável.

## Navegadores

Passaram 75 cenários do Playground e dois de acesso direto pelo GitHub Pages em cada configuração testada (Server com Chromium e WebAssembly com Chromium, Firefox e WebKit), totalizando 308 execuções. No Firefox, o cenário de documento e árvore excedeu o tempo na primeira rodada e passou isoladamente e na repetição completa com o mesmo limite. Os testes de acesso direto passaram a aguardar o foco de navegação e a aceitar HTTP 304 na recarga condicional. Eles continuam exigindo HTTP 200 no primeiro acesso e verificando a URL e o conteúdo visível. Os dois testes foram repetidos nas quatro configurações após o ajuste.

A verificação de formatação do C# alterado terminou com aviso de carregamento do workspace antes dos últimos ajustes nos testes de recarga. As mudanças posteriores ao ensaio de release abrangem testes, automação e documentação. O código em `src` permanece igual ao da revisão ensaiada.
