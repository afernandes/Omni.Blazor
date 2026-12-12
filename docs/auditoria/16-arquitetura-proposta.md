# 16 · Arquitetura proposta

**Manter os projetos e a direção das referências.** As falhas reproduzidas se concentram nas transições de estado dentro de cada feature. Criar outra assembly de abstrações aumentaria empacotamento e custo de migração sem resolver essas transições.

```mermaid
flowchart LR
  subgraph Formularios
    F[Entrada] --> B[Vínculo atual]
    B --> R[Registry e EditContext]
  end
  subgraph Grade
    G[DataGrid] --> P[Coordenação de persistência]
    P --> S[Storage tipado]
  end
  subgraph Navegador
    S --> J[Módulo core]
    Q[MediaQuery] --> M[Módulo responsive]
    H[Host de overlay] --> O[Foco e pilha]
  end
  C[Contratos de teste] -.-> B
  C -.-> P
  C -.-> Q
  C -.-> H
```

Os blocos são responsabilidades. Começar com métodos privados e estado local. Só extrair classe quando houver ciclo de vida independente e teste útil. Em `Components/Base` manter a identidade do campo e o limite de validação. Em `Components/Data` manter a revisão da intenção de gravação. Em `Services` manter serialização e transporte, com sucesso explícito. Não mover ordenação de intenções para o adaptador JS, que desconhece o estado controlado do grid.

## Fluxo prioritário de persistência

```mermaid
sequenceDiagram
  participant G as Grid
  participant C as Callback do consumidor
  participant S as Persistência
  G->>G: Capturar estado A, chave e revisão 1
  G->>C: Notificar A
  G->>G: Capturar B e revisão 2
  G->>C: Notificar B
  C-->>G: B concluído
  G->>S: Conferir revisão e gravar B sob exclusão
  S-->>G: Resultado explícito
  C-->>G: A concluído
  G->>G: Descartar persistência de A obsoleta
```

Reset e mudança de chave invalidam pendências. Ordenar também a remoção com gravações em curso. O contrato de callback do host permanece independente do resultado de persistir. Sem repetição automática ilimitada e sem bloquear a interação quando storage falhar.

## Referências externas selecionadas

Referência oficial | Prática observada | Aplicação viável no Omni
---|---|---
[Radzen DataGrid](https://blazor.radzen.com/datagrid-virtualization) | Demonstração de consulta da janela visível | Exibir no showcase quantas linhas o provider recebeu e quantas foram renderizadas. Ajuda a diferenciar busca remota de redução do DOM.
[Telerik Grid](https://www.telerik.com/blazor-ui/documentation/components/grid/virtual-scrolling) | Documenta relação entre altura, altura da linha e página | Ensinar o efeito de RowHeight e overscan sob troca de densidade. Não replicar parâmetros sem equivalência.
[Radix Dialog](https://www.radix-ui.com/primitives/docs/components/dialog) | Explicita contenção e retorno de foco ao disparador com Escape | Publicar contrato do DialogHost inclusive quando o disparador é removido. Exercitar pilhas e popovers internos.
[MudThemeProvider](https://mudblazor.com/api/MudThemeProvider) | Expõe paletas claras e escuras e configuração de tipografia e elevação | Documentar pares de tokens e uma prévia de contraste. Preservar CSS custom properties e identidade âmbar do Omni.

Benchmark de abordagens documentadas, sem copiar implementação ou comparar velocidade entre produtos. Um fornecedor adicional só seria útil diante de decisão funcional concreta. Preservar o diferencial de catálogo gerado, integração tipada e consumo sem script manual.
