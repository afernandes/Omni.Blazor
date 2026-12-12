# 26 · Segundo lote — teclado e acessibilidade

Plano de execução das quatro correções da etapa 5 do [roadmap](19-roadmap.md). Preservar a API pública, os estilos existentes e a montagem sob demanda. Para cada ID, reproduzir a falha antes da correção e repetir o teste depois.

## A03 · Navegação em OmniTabs

```mermaid
flowchart LR
    A[Tab entra no grupo] --> B[Foco em uma aba]
    B --> C[Setas, Home ou End]
    C --> B
    B --> D[Enter, espaço ou clique]
    D --> E[Selecionar e montar painel ativo]
    E --> F[Notificar uma vez por mudança]
```

Manter um botão na ordem de tabulação e separar foco de seleção. Criar alvos estáveis para aria-controls com painéis inativos ocultos e vazios. Preservar ActiveIndex e restaurar foco válido ao remover uma aba. Cobrir em bUnit registro dinâmico, montagem e eventos. Em Playwright verificar teclado, foco, IDs, saída do grupo e axe.

## A04 · Avaliação

```mermaid
flowchart LR
    V[Valor] --> R{Somente leitura?}
    R -->|Sim| I[Imagem com nome localizado]
    R -->|Não| S[Slider com valores invariantes]
    S --> N[Nome localizado]
```

Preservar AriaLabel explícito. Testar valores fracionários em pt-BR e en-US, alternância de ReadOnly, atributos permitidos por papel e regressão do teclado.

## A05 · Progresso circular

```mermaid
flowchart LR
    A[Operação da demo] --> B[Nome específico no exemplo e no código copiável]
    B --> C[Validar nome acessível]
    D[Nome externo por aria-labelledby] --> C
```

Nomear exemplos determinados e indeterminados, documentar a alternativa de rótulo externo e preservar a compatibilidade dos parâmetros. Verificar exemplos isolados, nomes computados e a regra aria-progressbar-name.

## A08 · Tabela da referência de API

```mermaid
flowchart LR
    M[Renderização ou redimensionamento] --> O{Há rolagem horizontal?}
    O -->|Sim| F[Região identificada e focável]
    O -->|Não| N[Sem parada adicional]
    F --> T[Alcançar última coluna e sair com Tab]
```

Medir a área rolável e a tabela na demo via módulo isolado. Liberar observadores ao descartar. Testar tela estreita, redimensionamento, acesso à última coluna e saída sem mouse em Chromium, Firefox e WebKit.

## Entrega

Manter markup, C# e estilos isolados em arquivos próprios. Rodar testes dirigidos e suíte ampliada, build Release, verificações do repositório, formatação e regeneração se houver alteração de documentação pública. Registrar imagens, limitações e resultados por ID. O PR do primeiro lote é independente deste plano.
