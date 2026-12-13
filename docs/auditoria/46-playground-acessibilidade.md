# Playground e revisão de acessibilidade

O [PR 113](https://github.com/afernandes/Omni.Blazor/pull/113) integra os lotes 35 a 45. Este acompanhamento registra as alterações posteriores. Os [resultados por rota](evidencias/evolucao/playground-acessibilidade-46.json) preservam a comparação com os [43 casos anteriores](evidencias/evolucao/revisao-43.json).

## Como experimentar

Abra `/showcase/playground`, selecione um componente e altere os campos. Há 31 prévias diretas. Para conferir o fluxo nos dois sentidos, digite em TextBox ou TextArea, confira o campo Value e o trecho Razor, altere Value e volte à prévia. Em Switch e CheckBox use a barra de espaço. Restaurar limpa os valores e recria o exemplo. Controles numéricos da prévia usam limites próprios.

Os demais 188 componentes permitem abrir a página de demonstração sob demanda dentro do Playground. Há rotas compartilhadas entre componentes. Os controles do formulário editam o trecho Razor e a demonstração usa dados próprios. Eventos, tipos genéricos e templates podem exigir código complementar. Trocar o componente ou restaurar os valores remove a página incorporada.

## Verificações

- As 134 rotas do catálogo passaram no axe 4.10.3 sem violações. A página do Playground e as 31 prévias diretas também foram examinadas. Os resultados inconclusivos nas rotas do catálogo caíram de 43 para 36.
- As 43 rotas originais e o Playground foram examinados com cores forçadas e toque emulado em larguras de 640 e 320 pixels com direção LTR e de 320 pixels com direção RTL. Nenhuma dessas 132 combinações apresentou transbordamento horizontal da página, múltiplos rótulos nos campos examinados ou nomes ARIA nos elementos genéricos verificados.
- O link de salto usava deslocamento absoluto para a esquerda, o que acrescentava 9.999 pixels à largura rolável em RTL. O posicionamento agora segue o início lógico da linha. As oito referências visuais em RTL mostravam uma única cor. Foram revisadas e substituídas pelas capturas dos controles visíveis. A comparação passou a rejeitar capturas monocromáticas.
- O seletor segmentado comunica o grupo e o estado pressionado. Os campos com rótulo externo deixaram de criar rótulos vazios adicionais. Seletores e menus vinculam o acionador ao painel enquanto ele está montado. Há regressões para abertura e fechamento, atualização do texto após digitação e navegação por teclado.

## Revisão humana pendente

As 36 rotas inconclusivas têm verificações sobrepostas. São 20 de contraste, dez de associação de cabeçalhos, oito de tamanho ou espaçamento de alvos e uma de valores ARIA no exemplo de slider. A lista por rota está na evidência JSON. A redução de casos automáticos não representa certificação.

Execute o [protocolo de revisão](34-45-evolucao.md#protocolo-de-revisão-de-acessibilidade) com NVDA e VoiceOver, toque físico e zoom real. Registre versão do sistema, tecnologia assistiva, controle, foco, anúncio e resultado. Só encerre cada cenário após a execução correspondente.

## Reprodução

O fluxo [Visual regression](../../.github/workflows/visual.yml) prepara a publicação WebAssembly, executa o axe com `--playground --width 640` e coleta a matriz com `scripts/review_showcase_accessibility.py`. Os testes de navegador estão em `PlaygroundBrowserTests` e `PopupAccessibilityBrowserTests`. Os testes de componentes cobrem os contratos de marcação, associação, seleção e ciclo de vida.
