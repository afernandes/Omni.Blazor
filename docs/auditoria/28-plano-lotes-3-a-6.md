# 28 · Plano integrado dos lotes 3 a 6

Plano aprovado em 12/12/2026 para execução contínua. Ver [resultado](30-resultado-lotes-3-a-6.md).

Partir da implementação local do lote 2 sobre 33fc5ac. Manter a ordem do [roadmap](19-roadmap.md) e usar os critérios do [backlog](18-backlog-de-melhorias.md). Cada item exige reprodução, correção, teste de regressão e evidência do resultado. Separar mudanças funcionais da formatação. Preservar uploads e arquivos locais do editor.

## Lote 3 · Ciclo de vida e datas

```mermaid
stateDiagram-v2
    Desligado --> Conectando: consulta válida
    Conectando --> Ativo: sucesso ainda atual
    Conectando --> Desligado: falha ou cancelamento
    Ativo --> Desligado: troca ou remoção
    Desligado --> Descartado: dispose
    Conectando --> Descartado: invalidar e liberar
    Ativo --> Descartado: cancelar inscrição
```

- A10. Isolar cada inscrição de OmniMediaQuery por identidade, ignorar respostas e eventos antigos, liberar referências e permitir nova tentativa após falha transitória no próximo render. Propagar exceções do consumidor. Testar A → vazio, A → B, atraso, descarte e contagem de listeners.
- A09. Usar relógio controlável e fuso opcional em Chat e Gantt. Preservar DateTime, o comportamento local padrão e datas civis sem fuso. Converter instantes UTC para a apresentação. Testar dois fusos, virada de dia, horário de verão, marcador, cabeçalho e separadores em Server e WASM.
- Etapa 7. Rever os limites de responsabilidade de formulário, grid e interop à luz dos testes. Fazer extrações apenas quando simplificarem a manutenção sem mudar callbacks e API.

## Lote 4 · Catálogo, demonstração e formatação

```mermaid
flowchart LR
    Razor --> Diretivas --> Comentario[Comentário inicial] --> Manifesto
    XML -->|Prioridade| Manifesto
    Manifesto --> MCP
    Manifesto --> Documentacao
    Rotas --> Exemplos
```

- A06. Ignorar diretivas genéricas sem capturar comentário posterior ao markup. Testar precedência de XML, busca MCP e duas gerações idênticas. Conferir todos os resumos.
- A14. Distinguir exemplos de componentes na navegação e no README. Conferir idioma, página agrupada e captura desktop.
- A16. Corrigir só os seis arquivos diagnosticados em commit local separado. Adicionar verificação incremental em CI e executar dotnet format --verify-no-changes na solução.

## Lote 5 · Medição

```mermaid
flowchart LR
    Massa --> Unicidade --> Expansao[Contagem expandida] --> Benchmark --> Relatorio
```

A15. Separar IDs de raízes e filhos, conferir 100 e 1.000 linhas expandidas (10 e 100 raízes com nove filhos cada), testar colisão induzida e repetir medição identificando ambiente, trabalho e alocação. Manter histórico antigo identificado como inválido para comparação.

## Lote 6 · Contratos e distribuição

```mermaid
flowchart LR
    Tag[Referência estável] --> APIs[Comparação binária]
    Candidato --> APIs
    Tag --> Manifestos[Diferenças semânticas]
    Candidato --> Manifestos
    APIs --> Relatorio
    Manifestos --> Relatorio
    Consumidor[Consumidor anterior] --> Candidato
```

A17. Comparar pacote de referência versionado e candidato, testar consumidor compilado contra a versão anterior, detectar remoção de parâmetro, alteração de default, evento e token em fixtures. Guardar relatório informativo em CI e documentar exceções e migração. Validar empacotamento e smokes sem publicar pacotes.

## Fechamento

Rodar build Release, testes de componente, scripts, manifesto, formatação, matriz de navegador pertinente, compatibilidade e benchmarks. Atualizar índice, roadmap e progresso com evidências e limites. Sem publicação externa ou merge adicional neste plano.

## Linha de base em 12/12/2026

- A06. O manifesto de entrada tem 216 componentes e 24 resumos ausentes, incluindo OmniRating e OmniTextBox.
- A16. A verificação da solução com dotnet format --verify-no-changes --no-restore reproduziu 25 diagnósticos nos seis arquivos da auditoria.
- A17. O pacote estável AndersonN.Omni.Blazor 0.12.0 está disponível no cache NuGet e a tag v0.12.0 contém um catálogo de 210 componentes. A execução preliminar de dotnet pack da biblioteca do lote 2 com PackageValidationBaselineVersion=0.12.0 criou o pacote local. Ainda é preciso provar a detecção de regressões em fixtures e validar o consumidor.

### A15 · Ensaio de controle da cardinalidade

Em 12/12/2026, o assembly Release de Omni.Blazor.Benchmarks da cópia verificada do lote 2 foi carregado em PowerShell 7.7.0 (.NET 11). Para cada RowCount o ensaio instanciou DataGridHierarchyBenchmarks, chamou Setup e inspecionou a árvore. Os IDs 1 a 9 pertenciam a raízes e filhos. Em uma segunda instância, somente os IDs dos filhos foram substituídos em memória por uma sequência a partir do número de raízes. As mesmas quatro operações foram chamadas diretamente, sem cronometragem e sem alterar o binário.

Massa | Linhas pretendidas | IDs distintos | FlatRows | TreeCollapsed | TreeFullyExpanded | RebuildOnItemsChange
---|---:|---:|---:|---:|---:|---:
Original | 100 | 91 | 100 | 10 | 10 | 10
Controle | 100 | 100 | 100 | 10 | 100 | 100
Original | 1.000 | 991 | 1.000 | 100 | 910 | 910
Controle | 1.000 | 1.000 | 1.000 | 100 | 1.000 | 1.000

As séries anteriores de expansão e reconstrução mediram quantidades diferentes de trabalho. A regressão deve validar a quantidade de IDs e a saída de cada operação antes do primeiro ciclo de medição. O ensaio não demonstra defeito da biblioteca com dados válidos.

### A17 · Inventário do contrato anterior

O commit indicado no nuspec de AndersonN.Omni.Blazor 0.12.0 é bccda65b1f540b5d70c2dd602fe2eef016a3ef21, igual à tag v0.12.0 resolvida. A comparação preliminar usa os arquivos da tag e os artefatos gerados do lote 2. Os números devem ser recalculados depois de A09 e A06.

- Os 210 componentes anteriores continuam presentes entre os 216 atuais. Nos componentes comuns, 2.869 membros passaram a 2.887, com 12 parâmetros e seis eventos adicionais. Nenhuma remoção ou diferença de kind, type, default, required ou enumValues foi encontrada nos membros comuns.
- O JSON reúne parâmetros, eventos e slots no vetor parameters e usa kind para distingui-los. Procurar apenas em vetores events ou slots omitiria essas mudanças.
- A lista de tokens em llms-full.txt passou de 41 para 43 nomes com a inclusão de --omni-good-subtle e --omni-on-good-subtle. A lista de nomes não detecta sozinha alterações de valores no tema.
- O ensaio não substitui ApiCompat nem a execução do consumidor compilado contra a versão anterior.
