# Seleção — SL43 a SL48

Base de comparação SL42 (`a38bf03`). O Playground permaneceu pausado. A comparação dos catálogos preservou os 3.314 parâmetros existentes, com seus tipos, categorias, padrões e obrigatoriedade. O catálogo regenerado lista 3.330 parâmetros. ApiCompat do SDK sem quebra binária.

## Diagnóstico e regressões

| Lote | Antes | Depois |
| --- | --- | --- |
| SL43 | A hipótese de uma renderização extra na busca síncrona não se confirmou. Havia composição repetida de classe e altura por linha. | Uma renderização por entrada após aquecimento, tanto antes quanto depois. O caminho comum reutiliza a classe simples e o estilo de altura fixa. A regressão distingue a opção selecionada da ativa durante a navegação e verifica a altura de 36 px. |
| SL44 | Quatro testes reproduziram concorrência no MultiSelect. A resolução de códigos sobrevivia à substituição da fonte local, à troca externa das chaves e à edição manual. Um evento atrasado publicava A depois de B. | As três alterações cancelam o pedido pendente. Mesmo um resolvedor que ignora o token não altera a nova seleção. A revisão da edição impede o evento atrasado de substituir o histórico mais recente. |
| SL45 | O Chromium identificou um diálogo sem nome ao abrir o painel adaptável. O cabeçalho também podia desaparecer na mudança de largura com Fechar em foco. | O diálogo herda o nome do campo ou a referência externa. O teste abre pelo teclado a 360 px, verifica o nome, pesquisa, usa Shift+Tab, muda para 1.024 px, retorna ao campo com Tab, verifica o texto e fecha com Escape após voltar a 360 px. |
| SL46 | MultiLookup descartava relevância e destaque ao projetar os itens. O primeiro resultado era “Café longo” mesmo com preferência explícita pelo rótulo curto. | O primeiro resultado é “Café”, com dois destaques e retorno da chave B. Lookup e Select aceitam busca por teclado nos itens carregados. Campos secundários podem definir o alvo. O escore local escolhe a opção ativa sem alterar a ordem visual, e o provedor mantém prioridade remota. |
| SL47 | A ação de repetir de um erro antigo causava uma terceira chamada depois da troca de fonte. Os modelos de conteúdo do Select não estavam disponíveis na mesma forma nas demais entradas. | O teste conta duas chamadas, uma por versão. Uma tentativa após fechamento também é descartada. As regressões passam por carregamento, falha e resultado vazio, com uma única repetição efetiva mesmo se a ação antiga for chamada duas vezes. |
| SL48 | Faltava cobertura conjunta de relevância, virtualização e vínculo de chave em uma lista grande. | Ao pesquisar 10 mil itens locais, uma pontuação por item leva à chave 09999 fora da janela inicial, com até 38 opções montadas. Enter vincula a chave e conserva o rótulo. |

## Uso

- Em Select e Lookup, omitir `SearchOptions` preserva a navegação por prefixo sem distinguir caixa e acentos. Quando configurado, `OptionSearch<TItem>` usa o operador indicado, cujo padrão é Contains. A digitação atua sobre os itens já carregados e não inicia consulta ao servidor.
- Em AutoComplete, MultiSelect, Lookup e MultiLookup, os parâmetros opcionais `LoadingTemplate`, `EmptyTemplate` e `ErrorTemplate` seguem o contrato do Select. O primeiro substitui o carregamento inicial. A ação de criação tem preferência sobre o estado vazio. Quem fornece um modelo personalizado deve incluir nome acessível e anúncio adequado, por exemplo `role="status"` ou `role="alert"`. Use `RetryAsync` do contexto exibido.
- Em Popover, `PanelLabelledBy` tem precedência sobre `PanelAriaLabel`. Na ausência de ambos, o próprio gatilho continua como referência.

## Medições pareadas

Seis pares locais e 18 pares remotos com o mesmo assembly de testes Release, executados em processos separados e alternando a ordem das DLLs SL42 e SL48. Medianas após uma entrada de aquecimento. A alocação é do processo durante as consultas e não mede retenção de memória.

| Cenário bUnit | Tempo SL42 | Tempo SL48 | Alocação SL42 | Alocação SL48 |
| --- | ---: | ---: | ---: | ---: |
| MultiSelect padrão, 20 buscas em 10.000 itens | 400,340 ms | 362,785 ms | 4.844.164 B | 4.746.992 B |
| AutoComplete com provedor em memória, 30 buscas de mil itens e total de 100 mil | 144,340 ms | 148,935 ms | 29.230.304 B | 29.095.664 B |

O cenário local foi mais rápido em cinco dos seis pares e alocou 2,01% menos. O remoto preservou 31 chamadas com o aquecimento e 38 opções montadas no início e no fim. As alocações caíram 0,46%. Os primeiros seis pares indicaram 136,68 ms contra 151,76 ms. Após adicionar 12 pares, a mediana remota permaneceu 3,18% maior. SL48 foi mais lento em 12 dos 18 pares, com diferença mediana pareada de +10,18 ms. Não foi possível isolar a causa da variação de tempo. Não há evidência de aceleração remota. A próxima investigação deve separar custo do renderizador, execução do provedor e coleta de lixo em processo aquecido.

Os [dados de cada execução](selecao-sl43-sl48.csv) registram ordem, duração e alocação. Para repetir, use o assembly de testes SL48 em duas pastas de saída Release idênticas, alterando somente Omni.Blazor.dll. Execute separadamente `Search_DefaultMultiSelectSL42` e `Search_RepeatedRemoteQueriesSL18` via dotnet vstest com log detalhado. Comece por SL42 nos pares ímpares e por SL48 nos pares pares.

## Homologação

- 3.540 testes .NET aprovados e 210 testes de navegador aprovados. Foram 42 por combinação em Server com Chromium, Firefox e WebKit e WebAssembly publicado localmente com Chromium e Firefox.
- O axe-core 4.10.3 não registrou violações nem itens para revisão no estado inicial de /showcase/select em desktop e toque emulado. A auditoria local de contraste passou na rota em repouso, hover, foco e ativação nos dois temas.
- Verificações de segurança assíncrona, localização, tokens e rotas concluídas. O dotnet format terminou com código zero e aviso de carregamento da solução.
- A publicação local utilizou o SDK sem a carga opcional wasm-tools. As verificações usaram dados controlados e navegadores automatizados. Não houve teste com leitor de tela real, aparelho físico, backend autenticado ou rede de produção.
