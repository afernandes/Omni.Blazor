# Lote 47 · Prévias com dados e revisão das 36 rotas

## Playground

A página `/showcase/playground` oferece 37 prévias diretas e 182 demonstrações sob demanda. As amostras usam dados locais. Para reutilizar um trecho, forneça os dados e os tipos citados no exemplo. As propriedades sem ligação com a prévia continuam disponíveis para editar o trecho Razor.

| Componente | Como testar |
| --- | --- |
| OmniDataGrid | Alterne AllowPaging para exibir as cinco cidades de Cities. Teste a pesquisa e a ordenação da coluna Cidade. |
| OmniDataForm | Envie o formulário vazio, preencha Nome e confira OnValidSubmit. Restaurar recria o modelo PlaygroundContact. |
| OmniChart | Altere AriaLabel e alterne ShowDataTable. A tabela apresenta os valores da série Orders. |
| OmniSelect e OmniAutoComplete | Selecione Recife, confira Value e o trecho Razor e troque para Manaus no editor. |
| OmniMultiSelect | Selecione duas cidades, remova uma e confira os campos marcados e o trecho gerado. |

## Revisão técnica

O [inventário por rota](evidencias/evolucao/revisao-47.json) compara as 36 rotas inconclusivas do lote 46, com axe 4.10.3 no Chromium a 1.366 px. Em 134 rotas não houve violações confirmadas pelo axe. O número de rotas com regras inconclusivas caiu de 36 para 22. As categorias se sobrepõem na medição anterior.

| Regra | Antes | Depois | O que mudou |
| --- | ---: | ---: | --- |
| target-size | 8 | 0 | Os botões de ícone e os incrementos numéricos passaram a ter pelo menos 24 × 24 pixels CSS. |
| aria-valid-attr-value | 1 | 0 | Os dois controles do slider expõem true ou false, inclusive quando desabilitados. |
| th-has-data-cells | 10 | 2 | A tabela de API define a coluna Padrão para todas as linhas e explicita o escopo dos cabeçalhos. |
| color-contrast | 20 | 20 | Foram coletados os motivos de cada observação, incluindo imagens, sobreposição, pseudo-elementos e caracteres isolados. |

A matriz de 44 rotas em 640 px LTR, 320 px LTR e 320 px RTL passou com cores forçadas e toque emulado. A verificação mede overflow e rótulos. O campo `manual` permanece pendente mesmo quando o axe deixa de reportar uma regra.

### Homologação em aberto

- No DataGrid e na planilha, confira a associação dos cabeçalhos durante rolagem nos dois eixos, expansão e mudança de colunas. A contagem de células montadas pode incluir agrupamentos e espaçadores. Ela não comprova qual cabeçalho o leitor anuncia.
- Nas 20 rotas de contraste, compare o texto com o fundo efetivo em repouso, foco e hover. O Scheduler retornou a regra inconclusiva sem identificar um nó. Reproduza a agenda com eventos visíveis antes de encerrar a avaliação.
- Execute o [protocolo de revisão](34-45-evolucao.md#protocolo-de-revisão-de-acessibilidade) com NVDA, VoiceOver, dispositivo de toque físico e zoom real. Registre versões, ação, foco e anúncio observado.

## Regressão

Os testes de navegador estão em `ReviewAccessibilityBrowserTests` e `PlaygroundBrowserTests`. Os testes da biblioteca cobrem os estados do slider e a sincronização de OmniAutoComplete, inclusive a preservação da digitação quando o valor permanece o mesmo. O servidor de validação usa conexões HTTP persistentes para o carregamento do WebAssembly. A suíte Python verifica a reutilização da conexão após respostas 200 e 404 e rejeita evidências truncadas.
