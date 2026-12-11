# Evolução do OmniNotificationCenter

Plano aprovado e implementado. O objetivo é permitir que uma pessoa identifique o evento, avalie sua importância e tome uma ação na própria central ou no destino indicado.

## 1. Contrato e compatibilidade

- Manter a lista cronológica como padrão, com o contrato atual de `ItemsProvider`, `MarkRead`, `PageSize`, `ReloadAsync` e `OperationFailed`. O provider entrega os eventos mais recentes primeiro, com desempate estável por ID entre páginas.
- Preservar o construtor posicional e a desconstrução de `NotificationItem`. Acrescentar propriedades opcionais para ícone, severidade e ações. Um item criado pela API atual continua utilizável.
- Cada ação tem ID estável, rótulo localizado e destino de navegação ou comando. O componente sanitiza links pelo mecanismo existente. O aplicativo executa comandos por callback assíncrono cancelável e decide quais ações o usuário pode executar.
- No modo agrupado, o aplicativo fornece um resumo ordenado das categorias (ID estável, título e quantidade global de não lidas) e uma consulta paginada por ID de grupo. O consumidor pode configurar apenas o provider correspondente ao modo escolhido. Validar a configuração ao inicializar e ao mudar de modo.

## 2. Consulta, leitura e grupos

```mermaid
flowchart TD
    A[Abrir central] --> B{Modo}
    B -->|Cronológico| C[Consultar página global]
    B -->|Agrupado| D[Consultar resumos de grupos]
    D --> E[Expandir grupo selecionado ou primeiro disponível]
    E --> F[Consultar página do grupo]
    C --> G[Exibir itens]
    F --> G
    G --> H[Confirmar leitura no provider]
    H --> I[Atualizar itens e contagens aplicáveis]
```

Uma categoria fica expandida por vez. Abrir o grupo preserva o estado de leitura. Manter a seleção ao atualizar e permitir que o aplicativo a restaure ao reabrir o painel. Se o grupo desaparecer, selecionar o primeiro disponível. Ao alternar de grupo, cancelar a consulta anterior e descartar respostas atrasadas. Preservar o foco no cabeçalho acionado.

Marcar um item ou a página usa IDs explícitos. Oferecer “Marcar grupo como lido” somente quando houver operação por ID de grupo no backend. A contagem inclui todas as páginas e é atualizada após confirmação. Se a página deixar de existir após uma atualização, voltar à última página válida.

## 3. Apresentação e ações

- Usar título, descrição opcional, horário e uma ação principal. Colocar ações secundárias em menu acessível. Reutilizar controles Omni e tokens do tema para ícones, botões, indicadores e expansão.
- Diferenciar leitura, assunto e severidade. O grupo comunica o assunto. Peso do título e indicação acessível comunicam leitura. Texto e ícone comunicam severidade, com cor semântica complementar e faixa lateral opcional. Uma falha continua identificada após a leitura. Itens comuns podem permanecer neutros.
- Durante um comando, indicar andamento no item e impedir acionamento duplicado. Confirmar o resultado antes de atualizar os dados. Em falha, preservar a lista, indicar o erro junto ao item e permitir repetir a ação quando a aplicação indicar que é seguro. Uma falha ao carregar a página oferece nova consulta. O callback de diagnóstico continua disponível.
- Manter nomes acessíveis para botões de ícone, expansão por teclado, foco visível, anúncio do resultado do comando e acesso às ações por toque. Validar textos longos, temas claro e escuro e largura de celular.

## 4. Showcase em /showcase/notification-center

| Exemplo interativo | O que o visitante pode experimentar |
| --- | --- |
| Lista cronológica | Ver eventos de tipos diferentes em ordem temporal, abrir um pedido, marcar um item como lido e repetir uma sincronização com erro simulado. |
| Central agrupada | Abrir Aprovações, Menções e Integrações, paginar dentro de um grupo e marcar o grupo inteiro como lido. Mostrar uma categoria com itens em duas páginas e uma falha que permanece visível após a leitura. |

Usar dados locais determinísticos e exemplos independentes, com comandos que produzam resultado observável. Incluir descrição, quando usar cada modo, quando preferir um aviso transitório, código Razor e C# dos dois providers, referência de parâmetros e exemplos de estados vazio e de erro. Explicar o alcance das ações de leitura e a responsabilidade do backend pela persistência.

## 5. Validação e entrega

1. Cobrir em bUnit o consumidor legado, os dois modos, os contadores entre páginas e a troca de grupo durante uma consulta. Verificar descarte do componente com operações em andamento.
2. Exercitar navegação segura, duplo acionamento, falha e recuperação de um comando, leitura sem perda da severidade e atualização do resumo após mutação.
3. Validar os dois exemplos no navegador em desktop e celular, incluindo teclado, retorno do foco, menus, estados vazios e feedback após ações.
4. Atualizar localização e manifesto pelo gerador do projeto, formatar, compilar e executar a suíte de testes. Registrar os resultados e eventuais limitações da validação.

### Resultado

Os 2.549 testes de Omni.Blazor.Tests passaram. No showcase local, os fluxos de leitura, paginação por categoria, comando com falha e recuperação, caixa vazia e nova consulta passaram em 1366 px no tema claro e 390 px no tema escuro. A interação por teclado preservou o foco na categoria selecionada e devolveu o foco ao gatilho após fechar o menu com Escape. A demonstração usa providers em memória. A validação de acessibilidade cobriu teclado e foco, sem sessão com leitor de tela.
