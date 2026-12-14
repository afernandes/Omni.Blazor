# Lotes 89 a 97 · Validação, coleções e testes prolongados

## Escopo

O [PR 121](https://github.com/afernandes/Omni.Blazor/pull/121) cobre os lotes 80 a 88. Os lotes seguintes usam essa revisão como base. A [matriz do Playground](evidencias/evolucao/playground-97.json) passou de 98 para 110 prévias diretas entre 219 componentes. Outros 109 continuam disponíveis por demonstração sob demanda. São 79 exemplos compilados, 1.752 membros exploráveis e 1.118 controles automáticos.

| Lote | Entrega | Regressão |
| --- | --- | --- |
| 89 | Integração dos lotes 80 a 88 | Builds, navegadores, AOT, comparação visual e verificação do site |
| 90 | RequiredValidator, EmailValidator e LengthValidator | Rejeitar um valor inválido e aceitar a correção no mesmo formulário |
| 91 | DataGridColumn, DescriptionItem e TimelineItem | Atualizar o valor visível e o trecho Razor durante a edição |
| 92 | TabItem, AccordionItem, MenuBarItem, AppBar, Footer e CommandPalette | Editar títulos e conteúdo, manter as barras na prévia e executar uma ação local |
| 93 | Listas de cidades e comandos | Remover duplicatas, rejeitar elementos vazios e manter a última lista válida |
| 94 | Concorrência e descarte | Aguardar a ativação do painel antes de desconectar, liberar somente o bloqueio adquirido e ignorar eventos tardios da grade |
| 95 | [Roteiro de homologação](95-homologacao-assistiva.md) | Conferir cada uma das 21 rotas com NVDA, VoiceOver e toque físico |
| 96 | [Medições prolongadas](evidencias/evolucao/desempenho-96.json) | Alternar temas, abrir e fechar diálogos e navegar entre DataGrid e abas |
| 97 | Preparação da versão | Atualizar referências de cobertura e verificar contratos e pacotes |

## Limites da prévia

A coluna da grade é recriada quando o trecho de configuração muda para refletir o cabeçalho atualizado. A paleta da demonstração usa comandos locais, com histórico e atalho global desativados para evitar conflito com a paleta do Showcase. As listas aceitam de 1 a 12 entradas de até 40 caracteres, separadas por ponto e vírgula. Alterar um parâmetro no gerador de código pode afetar apenas o trecho gerado quando a prévia restringe esse comportamento.

## Evidências

O [resumo](evidencias/evolucao/resumo-97.json) passou na comparação com o lote 88 antes da atualização das referências. O axe 4.10.3 não identificou violações nas 134 rotas, nas 110 prévias e nos 22 estados dinâmicos. Entraram na varredura o formulário obrigatório sem valor e a grade com cidades editadas. As 70 amostras de contraste foram verificadas nos temas claro e escuro. As 44 rotas de layout e os [120 testes de zoom](evidencias/evolucao/zoom-97.json) a 200% e 400% passaram. As 12 comparações visuais ficaram sem diferenças.

A avaliação humana das 21 rotas continua pendente. A emulação de toque e de cores forçadas não permite concluir como os leitores anunciam as interações nem como os controles respondem em hardware físico.

## Regressão e desempenho

Passaram 2.699 testes da biblioteca, 26 testes dos scripts e dois testes dos comparadores visuais. Os 64 cenários do Playground passaram no Server com Chromium e no WebAssembly com Chromium, Firefox e WebKit. A verificação de formatação dos arquivos C# alterados terminou com código zero e avisos de carregamento do workspace.

| Cenário em Chromium | Ciclos | Percentil 95 | Variação de nós | Variação de ouvintes |
| --- | ---: | --- | ---: | ---: |
| Alternar tema | 1.000 | 242,25 ms | 0 | 0 |
| Abrir e fechar diálogo | 5.000 | 120,19 ms | +35 | 0 |
| Navegar entre grade e abas | 1.000 | 340,00 ms na grade e 106,89 ms nas abas | 0 | 0 |

A variação compara as medianas das cinco primeiras e das cinco últimas medições após o aquecimento. Nos diálogos, o navegador registrou 3.065 nós no aquecimento e no último ciclo, com pico de 3.100. A diferença de medianas merece acompanhamento. Na navegação, a memória JavaScript variou em 2.808.784 bytes e a gerenciada em 8.107.176 bytes. Os sete limites de navegação foram atendidos. Os perfis locais foram executados em paralelo a outros testes e não comprovam ausência de vazamentos em sessões mais longas.

## Ensaio de versão

O [ensaio de empacotamento](https://github.com/afernandes/Omni.Blazor/actions/runs/49198782548) passou com `dry_run=true` na revisão `46e5021`. A candidata `0.12.1-alpha.0.39` gerou oito pacotes e oito arquivos de símbolos. A integridade dos arquivos e as somas SHA-256 disponíveis no relatório foram verificadas. A execução ignorou a publicação nos repositórios de pacotes e a criação de release. A numeração experimental identifica apenas esse ensaio.

A comparação com `v0.12.0` apontou 166 adições acumuladas, nenhuma remoção e uma alteração no token `--omni-fg-soft`. Os lotes 90 a 97 não alteraram o manifesto da biblioteca. Os testes de compatibilidade binária e do consumidor passaram. Antes da versão estável, avaliar o contraste em temas personalizados e concluir a homologação assistiva. O ensaio não publica uma versão estável.
