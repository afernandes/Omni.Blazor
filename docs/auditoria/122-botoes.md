# Lote 122 · Botões no Playground

Todos os oito componentes da categoria Buttons têm prévia direta. O [relatório do editor](evidencias/evolucao/playground-122.json) reúne 154 prévias em 219 componentes, 2.341 membros e 1.530 controles automáticos. Há 123 exemplos compiláveis. As 65 demonstrações sob demanda estão agrupadas por categoria no [resumo](evidencias/evolucao/resumo-122.json).

## Roteiro de regressão

| Componente | Experimento | Resultado esperado |
| --- | --- | --- |
| Fab | Altere o texto e a posição com largura de 320 px. Use Enter, desabilite e restaure. | O botão permanece na prévia, registra o clique e volta ao estado inicial. |
| FabMenu | Abra pelo teclado, desmarque CloseOnItemClick e selecione Pedidos. Pressione Escape. | A seleção entra no histórico. O menu permanece aberto até Escape e o controle Open acompanha a mudança. |
| FabMenuItem | Altere o rótulo, desabilite o item, reabilite e selecione com Enter. | O menu permanece aberto durante a edição. A seleção registra o clique e fecha o menu. |
| ScrollToTopButton | Role até o fim com ShowAfterPx em 10000. Defina ShowAfterPercent como 0,5 e role novamente. | A fração prevalece. O botão aparece e retorna ao início da lista local. |
| SocialButton | Escolha GitHub, clique, ative Compact e defina o nome acessível. | A simulação registra o provedor, preserva a página e não abre uma janela de autenticação. |
| SplitButton | Use Salvar, abra Mais ações com Enter, selecione Atualizar e ative Loading. | A ação principal e a secundária têm resultados distintos. O carregamento bloqueia os dois controles. |

O seletor de rolagem é somente leitura para manter a demonstração restrita à lista de pedidos. O menu que hospeda o item isolado ignora cliques externos para permitir a edição de propriedades. O editor de FabMenu permite experimentar o fechamento externo no próprio menu.

## Regressão em WebAssembly

Na publicação com trimming, o JavaScript recebia um objeto vazio ao abrir o menu. As opções CloseOnOutsideClick e CloseOnEsc voltavam aos padrões. A dependência explícita das propriedades públicas de FabMenuPayload preserva a serialização. Após a correção, a prévia de item isolado enviou `closeOnOutsideClick=false` e `closeOnEsc=true`. Os testes exercitam a edição sem fechamento externo e a seleção depois de pressionar Escape com o fechamento por teclado desabilitado.

## Evidências

O [PR #127](https://github.com/afernandes/Omni.Blazor/pull/127) integrou o lote 121 na revisão `e3d7aaf`. O lote 122 foi desenvolvido em paralelo.

A auditoria do Playground verificou 154 prévias e 25 estados. As [208 medições de zoom](evidencias/evolucao/zoom-122.json) a 200% e 400% ficaram sem estouro horizontal. A varredura axe não registrou violações nas 134 rotas nem nas 21 rotas com toque emulado. A revisão de layout cobriu 44 rotas. As 21 rotas de [homologação assistiva humana](95-homologacao-assistiva.md) continuam pendentes.

Passaram 119 testes por configuração (Server com Chromium e WebAssembly com Chromium, Firefox e WebKit), totalizando 476 execuções de navegador sem falha na versão corrigida. Os 36 testes de scripts e os 2.705 testes da biblioteca passaram. Uma execução inicial teve timeout em OmniHtmlEditorStateTests antes da verificação da asserção. Os quatro testes da classe e a suíte completa passaram nas repetições sem alterar limites de tempo. A formatação passou com aviso de carregamento do workspace.
