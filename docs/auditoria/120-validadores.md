# Lote 120 · Validadores e formulários no Playground

Todos os componentes de Forms têm prévia direta. O [catálogo do Playground](evidencias/evolucao/playground-120.json) passa de 136 para 144 prévias em 219 componentes, com 113 exemplos compiláveis, 2.231 membros e 1.443 controles automáticos. O [resumo](evidencias/evolucao/resumo-120.json) agrupa as 75 demonstrações sob demanda por categoria.

## Roteiro de regressão

Selecione o componente, tente validar a entrada inválida, corrija o valor e valide novamente. Confira a mensagem junto ao campo e o resultado do envio.

| Componente | Entrada inválida | Correção |
| --- | --- | --- |
| CompareValidator | Bia com referência Ana e operador Equal | Ana |
| RangeValidator | 11 no intervalo de 1 a 10 | 10, limite inclusivo |
| RegexValidator | abc | 12345-678 para CEP ou AB123 para código |
| CustomValidator | teste | OM-1 |
| DataAnnotationValidator | Nome vazio | Ana |
| ValidationMessage | Nome vazio | Ana |
| PropertyGrid | Envio sem nome | Preencha o nome e valide novamente |
| DataFormWizard | Avançar sem nome ou concluir sem e-mail | Preencha cada etapa e conclua |

A seleção de padrões de expressão regular limita a prévia a dois formatos conhecidos. O editor de intervalo ajusta o máximo quando o mínimo o ultrapassa. Restaurar repõe os limites de 1 a 10. A anotação individual usa a mensagem do modelo com validação global desligada. ValidationMessage demonstra a mesma regra com a validação global do formulário.

## Atualização da mensagem

O formulário já comunicava o erro ao EditContext. Com parâmetros estáveis, o validador podia manter a apresentação anterior após o envio. A base passa a solicitar nova renderização quando ShowMessage está ativo. O teste de componente verifica os dois valores da opção. Os testes de navegador conferem o erro visível e sua remoção após correção, inclusive para obrigatoriedade, e-mail e comprimento.

Em WebAssembly, o campo numérico podia disparar a validação ao perder o foco e deslocar o botão entre o início e o fim do clique. A região de mensagem fica depois do botão e usa `aria-live="polite"`. Os testes mantêm o envio com um único clique.

## Evidências

O [PR #125](https://github.com/afernandes/Omni.Blazor/pull/125) integrou o lote 119 na revisão `14cb96b`. O lote 120 foi desenvolvido em paralelo.

- Passaram 2.705 testes da biblioteca e 36 dos scripts. A formatação dos arquivos C# alterados passou com aviso de carregamento do workspace.
- Passaram 109 testes de Playground, acessibilidade e navegação em cada configuração (Server com Chromium e WebAssembly com Chromium, Firefox e WebKit), totalizando 436 execuções sem falhas.
- A verificação automatizada cobriu 144 prévias e 25 estados. As [188 medições a 200%](evidencias/evolucao/zoom-120.json) ficaram sem estouro horizontal.
- A varredura axe não registrou violações nas 134 rotas nem nas 21 rotas com toque emulado. A revisão de layout cobriu 44 rotas. As 21 rotas que dependem de [avaliação assistiva humana](95-homologacao-assistiva.md) permanecem pendentes.
