# Lote 119 · Assinatura e reconhecimento de voz

O Playground passa a oferecer 136 prévias diretas em 219 componentes, com 105 exemplos compiláveis. Todos os componentes da categoria Inputs têm prévia direta. As [83 demonstrações sob demanda](evidencias/evolucao/resumo-119.json) estão agrupadas por categoria em `backlog.byCategory`. O [relatório do editor](evidencias/evolucao/playground-119.json) contabiliza 2.148 membros e 1.390 controles automáticos, incluindo o indicador somente leitura do valor da assinatura.

## Experimentos

- **SignaturePad** — desenhe um traço sintético, altere altura, cor, espessura, formato ou qualidade, depois desfaça e limpe. O campo Value informa se existe assinatura. A imagem não aparece no trecho Razor nem no histórico de eventos.
- **SpeechToText** — escolha o idioma e as opções de resultados, inicie o ditado e observe o resultado mais recente. O botão usa o contexto do componente. A prévia informa quando o navegador não oferece suporte.
- **SpeechToTextButton** — altere os rótulos, ícones e aparência. O botão detecta a disponibilidade do reconhecimento. O histórico registra a ocorrência do evento sem copiar a transcrição. Restaurar ou mudar de componente limpa o estado da prévia.

O reconhecimento só é solicitado após uma ação do usuário. O serviço de voz do navegador pode usar processamento remoto. Use apenas dados de teste. As regressões substituem o reconhecedor por uma implementação controlada no navegador e não acionam o microfone.

## Correções e regressões

O artefato WebAssembly publicado perdeu as propriedades de configuração do reconhecimento durante o trimming. O teste reproduziu o idioma indefinido e as tentativas de chamar OnStart e OnResult em vez dos métodos invocáveis configurados. O componente preserva essas propriedades para a serialização. As regressões verificam a troca de idioma, o recebimento da transcrição, a limpeza e a falta de suporte.

Ao trocar de componente durante a inicialização do canvas, o SignaturePad podia liberar a referência .NET antes de concluir a chamada JavaScript. A inicialização e as atualizações agora são serializadas com o descarte. O teste mantém a chamada pendente e verifica a validade da referência antes e depois da conclusão.

O axe 4.10.3 passou nas 134 rotas, nas 136 prévias e nos 25 estados dinâmicos. Também passaram as verificações em 44 rotas de layout, nas 21 rotas de toque emulado e nos [172 cenários de zoom](evidencias/evolucao/zoom-119.json). A homologação com tecnologias assistivas reais continua pendente.

## Entrega e validação

O [PR #124](https://github.com/afernandes/Omni.Blazor/pull/124) integrou os lotes 110 a 117 na revisão `e8cc85a`. O lote 119 foi desenvolvido em paralelo, em branch separada.

Passaram 2.703 testes da biblioteca e 35 dos scripts. A matriz de Playground, acessibilidade e rotas passou em Server com Chromium e WebAssembly com Chromium, Firefox e WebKit, com 100 testes por configuração. Na primeira rodada, o WebKit excedeu o prazo ao procurar a célula Farinha da planilha. A suíte completa desse navegador passou na execução isolada com os mesmos limites. A verificação de formatação passou com aviso de carregamento do workspace.

A captura foi exercitada com traços sintéticos e a voz com reconhecimento simulado. A validação não cobre caneta física, permissão real de microfone ou precisão de transcrição de um provedor.
