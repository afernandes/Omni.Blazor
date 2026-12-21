# Grades em consultas e interações reais

Esta rodada complementa a [evolução inicial](evolucao-grids.md). As funcionalidades de servidor usam LINQ no núcleo. A dependência do PostgreSQL pertence apenas ao projeto de integração.

## Provedor EF Core

O [provedor executável](../../test/Omni.Blazor.PostgresTests/ProdutoProvider.cs) recebe o mesmo contrato de um `GridDataProvider<Produto>`. A aplicação restringe a origem aos dados permitidos antes de chamar `ApplyGridFilters`. Os IDs do esquema de filtro precisam coincidir com os nomes enviados pela grade. O método valida e combina os filtros de coluna com a consulta avançada. Pesquisa livre e critérios de acesso são decisões do provedor.

Aplique a ordenação com um dicionário de expressões permitidas. A última expressão de `ApplyGridSort` deve identificar unicamente o registro. O desempate dá ordem estável em uma consulta com empates. Mudanças nos dados entre requisições ainda podem deslocar páginas por offset. Para uma leitura consistente de totais e linhas durante escritas concorrentes, defina o isolamento transacional apropriado no aplicativo.

O exemplo filtra por categoria, preço, data e situação. A categoria admite agrupamento remoto. Os totais vêm do conjunto filtrado antes do recorte, e o resumo por categoria só consulta as chaves presentes na página. Textos seguem a collation do banco. Para filtros de dia, a amostra mapeia uma propriedade DateOnly. Se a origem guarda instantes, defina o fuso e a projeção de data na aplicação.

### Reproduzir

Com o PostgreSQL instalado, configure `PG_BIN` para a pasta de executáveis ou deixe `pg_ctl` no PATH. Na raiz, execute `python scripts/test_grid_postgres.py`. O script inicia outra instância em loopback, com porta e senha temporárias, encerra essa instância ao terminar e libera a pasta de trabalho. O teste também pode usar uma conexão de teste via `OMNI_TEST_POSTGRES`. Sem conexão, o teste de banco fica explicitamente ignorado e os testes de contrato continuam executáveis.

O [teste](../../test/Omni.Blazor.PostgresTests/GridPostgresTests.cs) cria uma tabela temporária com 50.000 registros. Compara duas páginas de 25 linhas com uma sequência de referência calculada em C#, confere totais e chaves de grupo, exclui linhas da tabela temporária e verifica o novo total em uma página que deixou de existir. Também cobre token já cancelado, campos desconhecidos, operadores bloqueados, limite incompleto, conversão fracionária para inteiro e ordenações repetidas ou inválidas. A execução local usou PostgreSQL 18 e EF Core 10.

## Planilhas

A escrita XLSX agora percorre as células em ordem de linha com XmlWriter diretamente na entrada ZIP. A tabela tipada continua materializada com limite de 100.000 células. O caminho da planilha esparsa ordena os endereços antes da gravação. As strings continuam literais, inclusive quando começam com sinal de igualdade.

| Indicador | Antes | Depois |
| --- | ---: | ---: |
| Mediana de bytes alocados | 53.564.456 | 20.407.504 |
| Mediana de duração em ms | 253,0 | 201,9 |
| Tamanho do XLSX em bytes | 303.761 | 303.743 |

O [ensaio](evidencias/grid-xlsx.cs) usa bUnit, 9.999 registros, dez colunas numéricas, cabeçalho e MemoryStream em Release. Copie o arquivo e global.json para uma pasta vazia, ajuste a diretiva de projeto para o caminho absoluto e execute `dotnet run --file grid-xlsx.cs -c Release`. As [cinco amostras por versão](evidencias/grid-xlsx.txt) vêm após um aquecimento. A economia de 61,9% refere-se ao total alocado no processo durante a operação. A duração variou com a carga da máquina e não representa um limite de latência. O ensaio não mede pico de memória residente.

Na validação independente, o Open XML SDK 3.5.1 abriu o XLSX em modo de leitura. O OpenXmlValidator para Office 2019 registrou zero erros. Foram encontradas 100.000 células e o último valor foi 99989, conforme a sequência gerada. Esta conferência cobre o formato do arquivo, sem testar a interface do Excel.

## Personalização e acessibilidade

- `VirtualizeColumns` aceita px, porcentagens da janela e rem. Alterar o tamanho da fonte raiz recalcula os espaços e os deslocamentos das colunas congeladas. A medição usa o mesmo observador da janela.
- Em uma coluna com `VirtualizeEditor="true"`, o último editor focado permanece montado. Os outros editores podem ser desmontados ao sair da janela. Ative essa opção apenas quando o valor for salvo em um rascunho externo a cada alteração. O padrão preserva o estado local.
- Em `/showcase/pivot`, abra a configuração, mova Ano para linhas e Categoria para colunas. Uma dimensão de linha e uma medida precisam continuar visíveis. A rotação reinicia a navegação de detalhes e envia a nova configuração quando existe provedor remoto.
- Os testes de navegador usam teclado e axe em `/showcase/datagrid`, `/showcase/entity-picker` e `/showcase/pivot`. Verificam foco após mover uma coluna, retorno ao fechar uma seleção múltipla, mudança da fonte raiz e rotação dos eixos. A leitura falada com NVDA ou VoiceOver continua uma etapa manual.

## Registro da validação

Em 20/12/2026 a suíte principal passou com 3.162 testes, a de PostgreSQL passou com três e os scripts passaram com 49. A compilação dos dois hosts não emitiu avisos. O verificador de formatação retornou sucesso com um aviso de carregamento do workspace.

A matriz incluiu Chromium, Firefox e WebKit em Server e WebAssembly. Em cada combinação foram executados três cenários de rolagem com edição, mais três de teclado e axe. Em WebKit com Server, a primeira execução deixou de observar a transição para 125 px no tempo do teste. O cenário passou três vezes em seguida com o mesmo código. Uma sonda separada confirmou larguras de 125, 138 e 100 px para fontes de 20, 22 e 16 px. A causa original continua indeterminada. A regressão passou a aguardar a primeira medição do cabeçalho e a conferir separadamente o elemento de referência de 1 rem e a coluna de 6,25 rem.

Para repetir, compile os dois hosts em Release. Configure `OMNI_BROWSER_HOST` como `server` ou `wasm` e `OMNI_BROWSER_ENGINE` como `chromium`, `firefox` ou `webkit`. Execute o comando abaixo com os navegadores do Playwright instalados.

```powershell
dotnet test test/Omni.Blazor.BrowserTests -c Release --filter "FullyQualifiedName~GridFeatureAccessibilityTests|FullyQualifiedName~GridWindowBrowserTests.Scroll_MixedWidths"
```
