# Auditoria dos componentes avançados — lotes 190 a 195

## 190 — Autocomplete e pesquisa remota

Ao falhar a segunda página do provedor, a lista exibia apenas o erro e o botão de recuperação. Mesmo assim, Enter selecionava “Ana” da página anterior. O teste reproduziu a seleção indevida. O componente agora exige uma opção ativa visível. Após repetir a consulta, Enter volta a selecionar o resultado. Uma nova abertura depois de Escape recomeça na primeira opção.

[OmniAutoCompleteTests](../../test/Omni.Blazor.Tests/Components/Inputs/OmniAutoCompleteTests.cs) também exercita cancelamento, mudanças de fonte, resultados obsoletos, limites de paginação e descarte.

## 191 — Tree e TreeGrid

O cancelamento do evento de teclado dependia da renderização anterior. Depois de uma seta, o primeiro Tab continuava dentro da árvore. O módulo de dados agora cancela a rolagem nativa no evento de navegação corrente e libera o registro ao desmontar. A barra de espaço em uma caixa de seleção também alterava o ramo anteriormente focado. A caixa agora trata a tecla sem propagar a ação à árvore.

O TreeGrid informava uma linha quando havia duas após recolher um ramo. A contagem inclui cabeçalho, linhas visíveis, estado vazio e as mensagens de erro visíveis. A suíte verifica a remoção da mensagem após nova tentativa. Duas demonstrações da árvore exigiam 320 px mesmo com menos espaço disponível. Elas agora se ajustam à largura do contêiner. A tabela hierárquica mantém a rolagem local para acessar as colunas restantes.

## 192 — Seleção e envio de arquivos

Selecionar um arquivo de 5 bytes e, depois, outro de 11 bytes com limite de 10 disparava duas notificações com a seleção anterior. Agora há apenas uma. A seleção válida permanece disponível, a mensagem identifica o arquivo rejeitado e o botão de remoção inclui o nome do arquivo.

A transferência HTTP pertence à demonstração do Forneria. Ela usa OmniProgress e OmniButton, bloqueia mudanças de seleção durante o envio e cancela a leitura e a requisição quando o usuário interrompe o lote ou sai da tela. O percentual indica os bytes escritos no fluxo do cliente. A interface só confirma sucesso depois da resposta completa do servidor. Uma interrupção não garante que o servidor tenha descartado o lote. Não há repetição automática.

[DemoUploadHostTests](../../test/Omni.Blazor.BrowserTests/DemoUploadHostTests.cs) usa um servidor local de desenvolvimento com a opção de upload habilitada para o teste. Interrompe o envio de 4 MiB, remove a seleção e verifica a confirmação de um novo PDF. Os testes do endpoint continuam verificando a restrição em produção. Nenhum serviço externo foi usado.

## 193 — Agenda, calendário e recorrência

Em 360 px, a navegação do Scheduler Form ocupava 427 px para 292 px disponíveis. Após a mudança, a largura total e a área visível medem 292 px. A primeira hora deixou de ficar 7 px acima da área de horários. O nome acessível dos compromissos segue a ordem visível de hora e título, corrigindo a divergência apontada pelo axe. A validação inclui os fluxos existentes de calendário e de prévia e importação de CRON.

## 194 — Gráficos

Na página Chart, oito rótulos ultrapassavam o SVG em cada largura avaliada. Três eram categorias do eixo horizontal e cinco eram valores monetários. O componente reserva espaço segundo o comprimento dos valores formatados, limita a posição dos rótulos extremos e ajusta a frequência das categorias à largura disponível. A tabela de dados permanece acessível pelo teclado. O nome explícito tem precedência sobre o título e, na falta de ambos, são usados os nomes das séries. Os quatro exemplos de paletas têm identificações distintas.

Em 360 e 1.280 px, as 22 visualizações passaram a ter zero rótulos fora da área horizontal. A estimativa de largura considera a fonte monoespaçada padrão. Textos arbitrariamente longos e fontes personalizadas ainda precisam de validação específica.

## 195 — Integração visual e funcional

[AdvancedControlAccessibilityBrowserTests](../../test/Omni.Blazor.BrowserTests/AdvancedControlAccessibilityBrowserTests.cs) integra as oito rotas às quatro já verificadas. No Chromium, foram capturadas as oito páginas em 360 e 1.280 px nos modos claro e escuro. Nenhuma das 32 combinações excedeu a largura da página ou da demonstração. O teste de largura aguarda o recolhimento do menu lateral em telas estreitas. No WebKit, a largura durante a transição chegava a 28 px antes de se estabilizar em 292 px.

A varredura das 134 rotas do catálogo, excluído o Playground, registrou 133.137 medições de contraste sem alertas. O verificador excluiu 708 amostras e separou 532 com superfícies complexas. A contagem inclui repetições entre temas e estados. Superfícies complexas, leitores de tela e dispositivos físicos não receberam homologação manual completa.

### Resultados locais

- Builds Release do Forneria Server e WebAssembly sem erros ou avisos. Testes aprovados da biblioteca (2.879), do gerador de manifesto (66) e dos scripts (39). Os verificadores de segurança assíncrona, tokens e literais passaram. O verificador de formatação passou com aviso de carregamento da solução.
- A rodada ampla executou 35 casos no Chromium Server e 23 em cada um dos outros ambientes. Houve duas falhas de medição durante a transição no WebKit e uma no Firefox. Os 35 casos do Chromium Server e os 23 de WebAssembly passaram.
- A rodada final dirigida incluiu os casos que falharam e o novo cenário de teclado com caixa de seleção. Foram aprovadas as 27 execuções, com nove no Chromium Server e seis em cada um dos demais ambientes (WebKit Server, Firefox Server e Chromium WebAssembly). A verificação de transferência HTTP foi executada apenas no Chromium Server.
