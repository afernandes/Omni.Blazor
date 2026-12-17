# Confiabilidade de diálogos, notificações e menus de contexto

Auditoria de 17/12/2026. O ponto de partida foi o conteúdo dos sete commits do PR #154. As alterações desta rodada foram desenvolvidas em uma branch separada. O Playground permaneceu pausado.

## Diálogos e confirmações

| Cenário reproduzido | Antes | Com a correção |
| --- | --- | --- |
| Modal aberto sobre painel lateral | Escape fechava o painel | Fecha o modal mais recente e preserva o painel |
| Escape desabilitado | O callback fechava o diálogo e o JavaScript podia acionar o botão Cancelar | O host e o módulo de overlay conferem a configuração |
| Clique na camada anterior ou segundo Escape da mesma origem | O fechamento podia atingir o próximo diálogo | O host exige a identidade do diálogo ativo |
| Troca de painel durante OnChange | Um painel intermediário ficava sem conclusão | A substituição é publicada antes da notificação |
| Montagem com três diálogos já abertos | Nenhuma camada aparecia | DOM e instalação do foco seguem a ordem de abertura |
| Nova abertura durante a ativação JavaScript | A renderização anterior desmontava a camada mais recente | Uma única ativação percorre as camadas ainda abertas |
| Botão OK ou Cancelar de um prompt anterior | A quantidade de diálogos caía de dois para um | O prompt só responde pelo próprio diálogo |
| Encerramento do escopo DI | Tarefas de abertura continuavam pendentes | O serviço libera chamadores com resultado nulo e rejeita novas aberturas |

Os testes de [OmniDialogHost](../../test/Omni.Blazor.Tests/Components/Overlay/OmniDialogHostTests.cs) exercitam a ordem e a reentrância. [DialogServiceTests](../../test/Omni.Blazor.Tests/Services/DialogServiceTests.cs) cobre o encerramento do escopo real de DI. Desmontar o host por si só preserva o estado do serviço para remontagem. A API programática DialogService.Close continua atuando sobre o diálogo mais recente. A proteção dos botões internos não controla chamadas arbitrárias de componentes externos.

## Central de notificações

Dois grupos reutilizam o mesmo ID de item. O teste inicia a marcação no primeiro, muda para o segundo e então libera a resposta. O sucesso anterior provocava três consultas em vez de duas. A falha anterior emitia um erro no grupo novo. Agora ambos os casos terminam com duas consultas e nenhum erro atribuído ao grupo novo. A troca de grupo invalida o retorno para a interface. Ela não desfaz uma gravação já enviada ao provedor.

Regressões em [OmniNotificationCenterTests](../../test/Omni.Blazor.Tests/Components/Display/OmniNotificationCenterTests.cs).

## Menu de contexto

Um callback capturado antes de fechar ou reabrir o menu executava o comando antigo uma vez, inclusive ao reutilizar o mesmo objeto. Agora executa zero vezes. Um clique válido no menu atual continua executando uma vez. A revisão da abertura acompanha Escape, Tab e clique externo. O host descartado ignora retornos tardios.

[OmniContextMenuHostTests](../../test/Omni.Blazor.Tests/Components/Overlay/OmniContextMenuHostTests.cs) cobre as ações e a restauração de foco solicitada. [OverlayInteractionBrowserTests](../../test/Omni.Blazor.BrowserTests/OverlayInteractionBrowserTests.cs) verifica os argumentos enviados pelo módulo real com um receptor controlado, inclusive no caminho de compatibilidade sem revisão. Os fluxos do DataGridForm exercitam a integração com o menu no showcase.

## Verificação local

- Builds Release do Server, WebAssembly e projeto de navegador sem erros ou avisos.
- 3.011 testes da biblioteca aprovados, incluindo 19 casos novos. Cinco repetições de 48 testes focados também passaram. As 240 execuções adicionais não entram no total da suíte.
- 66 testes do gerador de manifesto e 28 dos scripts passaram. Regenerar o catálogo manteve os três arquivos sem diferenças.
- Passaram as verificações de segurança assíncrona, localização e tokens. O dotnet format nos arquivos C# alterados passou após normalizar os finais de linha, com aviso de carregamento do workspace.

A primeira rodada exploratória com o WebAssembly coincidiu com a edição do módulo JavaScript depois do build. A requisição sem compressão devolveu 62.421 bytes e a requisição com negociação de compressão devolveu zero. Após reconstruir os hosts, a resposta gzip descomprimida e o módulo local apresentaram o mesmo SHA-256. A matriz abaixo usa os hosts reconstruídos.

Os filtros da matriz são OverlayInteractionBrowserTests, Dialog_KeyboardDismissal, EntityPicker_selects, notification-center, context-menu e DataGridFormBrowserTests. Foram exercitados os navegadores instalados pelo Playwright, com dados do showcase.

| Host | Chromium | Firefox | WebKit |
| --- | ---: | ---: | ---: |
| Server | 20/20 | 20/20 | 20/20 |
| WebAssembly | 20/20 | 20/20 | 19/20 na primeira execução |

### Intermitência observada

No WebKit com WebAssembly, DataGridForm_showcase_has_no_axe_violations falhou na asserção de foco do primeiro item após reabrir o menu de ações. O erro ocorreu antes da análise axe do menu. Vinte e cinco ciclos instrumentados de abertura, navegação e fechamento e cinco execuções isoladas do teste completo passaram. A asserção e o limite de tempo foram preservados. A repetição de todo o conjunto no WebKit com WebAssembly passou em 20/20. A causa permanece indeterminada. Se houver reincidência, registrar document.activeElement, a revisão do menu e os eventos de foco no instante da falha, junto com o trace do Playwright.
