# Theme Studio, Wireframes, Layout Builder e Prebuilts

## Decisão

Metronic é uma família de aparência selecionável em [Theme Studio](../../src/Forneria.Demo/Forneria.Demo.Pages/Pages/Showcase/Foundations/ThemeStudio.razor), inspirada na Demo 1 Tailwind 9.6.0. O seletor geral também oferece essa família. A preferência acompanha modo, cor e densidade no serviço de temas e no bootstrap. A aplicação pode alterar a cor de destaque depois de escolher a família.

O [Layout Builder](../../src/Forneria.Demo/Forneria.Demo.Pages/Pages/Showcase/Foundations/LayoutBuilder.razor) herda os tokens da aplicação. A classe interna `omni-atlas` permanece por compatibilidade como escopo de regras de layout. O CSS do construtor não redefine tokens da paleta. O código gerado em **AppLayout.razor** não fixa família, modo nem cor. O arquivo contém a estrutura, o ponto de inserção `@Body` e navegação de exemplo. Requer Omni.Blazor com interatividade, AddOmniComponents e OmniTheme.

A proposta de edição é separada da preferência global. **Editar paleta Metronic 9.6** inicia uma cópia das cores principais no modo atual. Ela representa os campos editáveis do contrato ThemeDefinition. O JSON da proposta não representa toda a família SCSS (por exemplo, os raios de cartão e controle independentes). Para usar a família completa no aplicativo, configure `<OmniTheme Preset="ThemePreset.Metronic" />`. A preferência persistida no navegador tem precedência sobre esse valor inicial.

## Divisão de responsabilidades

| Recurso | Pergunta | Resultado |
|---|---|---|
| Theme Studio | Como deve parecer? | Tema global ou proposta local exportável |
| Wireframes | Como distribuir as regiões? | Exemplo estrutural executável e código de composição |
| Layout Builder | Que regiões usar e como se comportam? | Shell parametrizado e exportação de layout Razor |
| Prebuilts | Que tarefa o usuário vai realizar? | Template de uma tela ou exemplo de fluxo, com seu próprio contrato de dados |

O [catálogo oficial](https://keenthemes.com/metronic) distingue demos de layout dos aplicativos e conceitos. A referência adotada aqui é o pacote local 9.6.0. Foram encontrados dez demos HTML e sete áreas funcionais em `metronic-tailwind-react-concepts/typescript/vite/src` (IA, calendário, CRM, correio, imobiliário, estoque e tarefas). São referências de organização. O Omni não inclui os arquivos do pacote comercial.

### Matriz de Wireframes

| Exemplo existente | Relação com o Builder |
|---|---|
| 01 · Só cabeçalho | Ponto de partida `?wireframe=top`, sem lateral, ações ou rodapé |
| 02 · Lateral persistente | Futuro modo persistente, sem botão para recolher |
| 03 · Lateral responsiva | Futuro modo overlay, com regras de breakpoint, foco e Escape |
| 04 · Cabeçalho e ações | Ponto de partida `?wireframe=toolbar`, sem menu lateral |
| 05 · Duas laterais | Futuro painel contextual independente no lado oposto |
| 06 · Variantes de menu | Ponto de partida `?wireframe=mini`, variante Mini recolhida |
| 07 · Barras superior e inferior | Futuro slot de comandos inferior, separado do rodapé |
| 08 · Marketing | Estrutura pública com conteúdo editorial próprio |
| 09 · Quiosque | Estrutura dedicada, sem navegação administrativa |
| 10 · Híbrido | Candidato a combinar navegação global e barra contextual |
| 11 · Estação de PDV | Estrutura de operação especializada, adequada a um Prebuilt de venda |

Os três links na [galeria](../../src/Forneria.Demo/Forneria.Demo.Pages/Pages/Showcase/Navigation/WireframesPage.razor) carregam configurações estruturais equivalentes. Não importam o markup inteiro. Mantenha direção, presença do menu, estado inicial, largura, cabeçalho fixo, largura do conteúdo, ações e rodapé. Só habilite controles de menu quando ele estiver presente. Priorize lateral responsiva, painel auxiliar e posição das ações antes de novos ajustes cosméticos.

### Prebuilts

O construtor dá acesso a quatro exemplos da Forneria com layout próprio. Eles não entram automaticamente no arquivo exportado.

| Exemplo | Rota | Layout |
|---|---|---|
| Painel | /dashboard | AppShell |
| Clientes | /cadastros/clientes | CadastrosLayout |
| Venda | /pdv | AppShellPdv |
| Cardápio | /cardapio | AppShellPublic |

O projeto [Omni.Templates](../../src/Omni.Templates/Omni.Templates/Pages/Templates) já reúne 26 páginas roteáveis. São nove de autenticação, seis de administração, quatro de erro, duas de shell, duas diversas, uma de perfil, uma de painel e uma de marketing. Seu roteador e host são independentes. Não há garantia de que as rotas /templates funcionem no host da Forneria.

O próximo passo recomendado é um catálogo único de metadados com origem, rota, tipo, layouts compatíveis, dependências, dados de exemplo e disponibilidade de código. Começar por painel, tabela de usuários e perfil. Extrair o conteúdo reutilizável da página antes de oferecer “Usar neste layout”. Tratar os exemplos de PDV e quiosque como experiências completas. Diferenciar as ações apenas ilustrativas das operações implementadas.

## Referência de movimento da versão 9.6

Em Chromium headless a 1440 × 940, a Demo 1 local alternou entre 280 e 80 px com cabeçalho de 70 px. A transição de largura durou 300 ms. As três medições entre eventos de início e fim foram de 300 a 320 ms. O botão usa transições de 150 ms. O Builder adota as larguras de 280/80 px e oferece ainda 224/64 px para estruturas compactas. A duração das ações segue o tema. A preferência de movimento reduzido continua soberana. Esses números descrevem o ensaio local e não estabelecem orçamento de desempenho.

## Paleta assistida e contraste

O Omni combina superfícies e estados semânticos em OKLCH com acentos e presets em sRGB. Os formatos têm papéis diferentes. A proposta guarda cores hexadecimais para preservar o contrato de importação e a interoperabilidade com o seletor nativo. A [conversão](../../src/Omni.Blazor/Models/OklchHue.cs) usa a direção do matiz em Oklab, escolhe luminosidade e croma em OKLCH e reduz o croma quando o tom não cabe em sRGB. Sementes acromáticas permanecem neutras. A escala tem nove tons. A referência técnica é [CSS Color 4](https://www.w3.org/TR/css-color-4/).

1. No modo automático, escolha claro ou escuro e altere a cor principal. A semente é preservada. O editor deriva superfície, texto, texto do botão, cor secundária e texto secundário. A tipografia e as medidas permanecem intactas.
2. Ao alterar diretamente fundo ou textos, o editor passa para manual. Histórico, galeria e importação restauram valores explícitos em modo manual. A secundária e sua cor de texto continuam calculadas. O comando de restauração da cor principal recalcula os tons quando o modo automático está ativo.
3. A verificação usa a luminância relativa sRGB das cores já convertidas e quantizadas. A comparação é feita antes da formatação. O número exibido para texto é truncado para evitar apresentar 4,499 como aprovação em 4,50.
4. Para botões e textos comuns, o limite é 4,5∶1. O editor testa texto sobre superfície, botão normal, hover e texto sobre secundária. O indicador de foco sobre a superfície é avaliado a 3∶1. Quando a cor do botão ou o hover não se destaca a 3∶1 do fundo, o CSS exportado inclui um contorno. Ver [WCAG 2.2, contraste mínimo](https://www.w3.org/WAI/WCAG22/Understanding/contrast-minimum.html) e [contraste não textual](https://www.w3.org/WAI/WCAG22/Understanding/non-text-contrast.html).
5. Se um par falhar, o Studio permite o rascunho local ou JSON e bloqueia a cópia e o download de CSS/SCSS. Corrigir contraste mantém a semente e o fundo e ajusta o texto necessário. A API de baixo nível ThemeDefinition.ToCss permanece disponível para prévia, inclusive de propostas em edição. Consumidores que exportam por conta própria devem verificar HasReadablePairs.
6. As cores de sucesso, aviso, perigo e informação conservam sua semântica. Não é recomendável girá-las com a cor da marca. Antes de expor edição dessas cores, incluir testes por estado, função e superfície real.

Este controle não certifica toda a interface. Transparências, imagens, gradientes, estados desabilitados, componentes com overrides e overlays em outro contêiner precisam de inspeção adicional. O axe automatizado complementa as medições de pares, sem substituir a avaliação assistiva humana.

## Verificações da revisão

- 2.836 testes da biblioteca e 64 do manifesto passaram. A regressão de paleta abrange 125 sementes com dois modos (250 combinações), incluindo neutras, saturadas e intermediárias. Exercita correção sem mudar a semente, métodos de contraste, escala, JSON e CSS.
- Chromium executou 24 casos em cada host. Firefox e WebKit executaram cinco regressões específicas em cada host. Foram 68 execuções aprovadas em Server e WebAssembly. O site WebAssembly usou o caminho base /Omni.Blazor, sem a otimização opcional wasm-tools.
- A revisão inclui navegação entre Wireframes e Builder, alteração de tema entre rotas, contraste de propostas inválidas, recuperação de CSS, modo manual, teclado, axe, exportação e preferências de movimento.
- AppLayout.razor foi baixado no Chromium e compilado em um projeto Razor .NET 10 separado com a DLL local. Os exemplos da Forneria são links para seus hosts de página. Não houve homologação dos fluxos de negócio, do conjunto completo de templates ou de tecnologias assistivas.
