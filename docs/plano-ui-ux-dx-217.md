# Plano de correção e revisão dos 217 componentes

**Situação em 26/11/2026 — proposto para aprovação.** A referência é o [relatório dos sete achados](revisao-tecnica-ui-ux-dx-2026-11-26.md) e a unidade de revisão é cada entrada do [inventário](inventario-componentes-2026-11-26.md). A execução usará um build novo do workspace. As 139 rotas medidas anteriormente servem para localizar exemplos. Os dois componentes propostos terão linhas adicionais caso entrem no catálogo.

## 1. Sequência e dependências

```mermaid
flowchart TD
 A[Aprovação] --> B[Registrar revisão, SDK, manifesto e build do showcase]
 B --> C[Mapear componente, papel, cenário e sinal de prontidão]
 B --> D[Reproduzir os sete achados]
 D --> E[Corrigir por família e testar antes e depois]
 C --> F[Piloto com input, overlay, gráfico, filho e validador]
 F --> G[Revisar as dez categorias]
 E --> G
 G --> H[Corrigir divergências e repetir cenários afetados]
 C --> I[Gerar exemplos e papéis no catálogo e MCP]
 E --> J[Validar novos componentes em dois consumidores cada]
 H --> K[Conferir matriz, compatibilidade e distribuição]
 I --> K
 J --> K
```

Cada lote entrega um diff revisável, os testes do comportamento alterado e evidências identificadas pela revisão. Registrar alterações locais preexistentes antes do primeiro lote. Fazer o piloto antes de multiplicar imagens para verificar que o teste espera o conteúdo correto, abre portais e detecta um defeito conhecido.

## 2. Sete correções e respectivos aceites

| Item | Mudança planejada | Prova de aceite |
|---|---|---|
| 1. HtmlEditor | Preservar as assinaturas públicas. Sincronizar as teclas da instância JS quando o registro mudar, inclusive durante a inicialização. Encerrar sincronizações no descarte. | Registrar após montar, substituir handler, remover e remontar. No navegador a tecla registrada chama exatamente o handler atual e a removida recupera o comportamento nativo. Duas instâncias mantêm atalhos independentes. |
| 2. DocumentViewer | Derivar a barra de ações do estado do documento. Oferecer zoom no conteúdo pronto que o suporta. Preservar o template existente e prever contexto tipado aditivo para adaptadores que consomem zoom. | Matriz vazio/carregando/erro/pronto; texto, imagem, PDF e template. Conferir efeito no conteúdo, limites, acessibilidade das ações e recuperação após retry. |
| 3. Chart — identidade | Identificar cada ocorrência de ponto dentro da série na tabela de leitura. | Renderizar duas ocorrências da mesma instância e duas séries com categorias iguais, atualizar e reordenar. Conferir quantidade, ordem e ausência de erro de chave. |
| 4. Chart — leitura dos dados | Capturar séries e pontos uma vez por atualização e usar os mesmos dados para eixos, SVG, totais e tabela. Manter o contrato de atualização existente. | Usar enumerável que só permite uma passagem. Conferir igualdade dos valores entre tabela e gráfico. Medir tempo de render e bytes alocados com 100, 1.000 e 10.000 pontos antes e depois. Definir orçamento a partir das medições no mesmo ambiente. |
| 5. Chart — teclado | Manter tabela semântica com cabeçalhos. Tirar linhas puramente informativas da ordem de Tab e preservar foco na abertura, leitura e saída. | Série com 500 pontos. Tab e Shift+Tab entram e saem com número de passos independente da série. Verificar navegação de células com leitor de tela. |
| 6. Tema | Mapear referências CSS e seus escopos. Migrar usos divergentes para tokens canônicos de texto, superfície, borda, espaçamento e raio quando houver equivalência. Preservar aliases públicos existentes. | Comparar claro, escuro, três densidades e forced-colors em host com herança distinta. Medir contraste pela cor computada e pelo fundo efetivo. Testar o verificador com token inexistente, variável local, fallback e override do consumidor. |
| 7. DiffViewer | Distinguir cabeçalhos de número e conteúdo nas duas versões, localizá-los e manter a associação semântica entre coluna e célula. | Verificar substituição, inserção e remoção, inline e lado a lado, em pt-BR e en-US. Conferir nomes acessíveis e leitura em viewport estreita. |

```mermaid
stateDiagram-v2
 [*] --> Vazio
 Vazio --> Carregando: selecionar fonte
 Carregando --> Pronto: resultado da seleção atual
 Carregando --> Falha: falha da seleção atual
 Falha --> Carregando: tentar novamente
 Pronto --> Carregando: trocar fonte
 Pronto --> Vazio: limpar
```

No viewer, cada troca invalida a resposta anterior. Em Pronto, o renderizador declara as ações disponíveis. No gráfico, o fluxo é atualização de parâmetros → captura dos dados → cálculo da geometria e da tabela → render → nova captura somente na atualização seguinte.

## 3. Revisão individual de UI, UX e DX

| Onda | Componentes no catálogo atual | Ênfase |
|---|---:|---|
| Inputs, Forms, Buttons | 36 + 14 + 8 = 58 | Rótulo, instrução, erro, edição, validação e estado desabilitado |
| Navigation, Overlay | 15 + 18 = 33 | Teclado, abertura por ponteiro, posicionamento, Escape e retorno de foco |
| Data, Ai | 39 + 7 = 46 | Seleção, paginação, dados longos, streaming, falha, repetição e cancelamento |
| Display, Layout, Marketing | 42 + 34 + 4 = 80 | Hierarquia, legibilidade, contraste, densidade, reflow e composição |

Para cada linha, registrar nome, papel, consumidor, rota, seletor, preparação, sinal de prontidão específico, estados aplicáveis, evidências e resultado. Um filho composto será exercitado dentro do pai. Para um validador ou configuração sem DOM próprio, mostrar o efeito no formulário ou componente consumidor. Investigar os 13 itens sem tag direta e os 52 sem splat textual, documentando o comportamento efetivo. Verificar Class, Style, atributos acessíveis e identidade apenas nas superfícies onde façam parte do contrato.

```mermaid
flowchart LR
 A[Selecionar entrada] --> B[Carregar cenário e aguardar estado observável]
 B --> C[Capturar e inspecionar]
 C --> D[Interagir e conferir resultado e foco]
 D --> E{Divergência?}
 E -->|Sim| F[Registrar evidência, corrigir e repetir]
 F --> B
 E -->|Não| G[Fechar linha com evidências]
```

**Matriz mínima.** Para cada superfície visual, revisar capturas estáveis em 390 e 1280 px nos temas claro e escuro. Usar fontes e dados determinísticos. Examinar também recortes internos, sobreposição, texto truncado e conteúdo de portais. Para estados aplicáveis exercitar foco, hover, seleção, desabilitado, erro, vazio e carregamento. Avaliar densidades, textos longos, RTL, zoom de 200%, alto contraste e redução de movimento por família, ampliando aos componentes com comportamento próprio ou desvio detectado. Verificar nomes, papéis e estados pela árvore de acessibilidade e o fluxo crítico com leitor de tela. Registrar ambiente, navegador e tecnologia assistiva. Medida de largura e árvore acessível isoladamente não aprovam a aparência nem a experiência assistiva.

Executar a matriz principal em Chromium. Verificar interações sensíveis a eventos, hidratação e posicionamento em Server/WASM, Firefox e WebKit. Registrar separadamente a simulação de viewport e um teste em dispositivo físico quando disponível. A falta de infraestrutura gera item identificado como não verificado. Uma linha com cenário obrigatório pendente impede declarar 217/217 concluídos. Reutilizar uma captura composta somente quando cada componente estiver identificado e seu comportamento for observado.

## 4. Contratos para consumidores e novas features

- **Catálogo e showcase.** Acrescentar papel e exemplo executável pelo gerador, com vínculo ao pai quando apropriado. Consumir a mesma informação no MCP e nos índices gerados. Validar resolução das rotas, correspondência com a versão do pacote e ausência de entradas órfãs.
- **Organização do fonte.** Separar markup, lógica e estilo nos componentes trabalhados. Priorizar extração de código inline com estado ou interop. Registrar dívida restante por componente. Evitar misturar uma reorganização ampla com uma correção funcional no mesmo diff.
- **OmniAsyncRegion.** Experimentar em DocumentViewer e NotificationCenter. O consumidor controla a operação e seus dados; a região apresenta estado, mensagem e ação de recuperação. Validar cancelamento, anúncio sem repetição e preservação de conteúdo durante atualização quando apropriado.
- **OmniBulkActionBar.** Experimentar em dois fluxos selecionáveis, por exemplo DataGrid e FileManager, após confirmar seus contratos. Seleção vazia → seleção ativa → executar ação autorizada → atualizar seleção a partir do resultado. Falha conserva a seleção para recuperação. Validar foco, nomes acessíveis, ações indisponíveis e diferença entre seleção da página e do conjunto.
- Para ambas as APIs, documentar o resultado dos dois usos concretos antes de incorporá-las à superfície pública. Se a composição existente atender aos dois casos, entregar o exemplo reutilizável e documentar a decisão. Se incorporadas, entregar implementação, localização, showcase, testes e matriz visual adicional.

## 5. Entrega e encerramento

Entregar matriz com reconciliação por categoria, capturas antes/depois indexadas por componente, achados por severidade, regressões automatizadas, guia das mudanças observáveis e diff das APIs e parâmetros. Validar geração determinística do catálogo e localização, formatação, build Release, suítes de componentes/ferramentas, cobertura, testes de navegador no site preparado, consumo dos pacotes e smoke AOT. Arquivar imagens das alterações para revisão de release. Distinguir resultado local de execução do CI remoto.

**Aceite final.** Cada um dos sete achados tem regressão verificada. Cada uma das 217 linhas tem resultado individual e evidência condizente com seu papel. Divergências identificadas têm correção e reteste ou decisão expressa de adiamento. Cada API nova tem justificativa de uso real, documentação e validação própria. O relatório final discrimina qualquer limitação de plataforma ou teste pendente.
