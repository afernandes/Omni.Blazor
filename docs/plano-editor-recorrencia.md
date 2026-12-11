# Editor de recorrência

## Edição civil
A regra tipada mantém início, horário local, fuso, frequência, intervalo e limites. O formulário só publica regras válidas. A prévia usa o mesmo cálculo da biblioteca e apresenta exceções e meses curtos.

## Interoperabilidade
O adaptador aceita um horário por dia, frequência diária, lista de dias da semana ou dia fixo mensal. O dialeto é explícito. Início, fuso, exclusões e limites pertencem ao contexto da regra. O consumidor precisa aplicar esses metadados e a política de horário de verão ao configurar o agendador.

```mermaid
flowchart LR
    C[Expressão CRON] --> I[Interpretar no dialeto escolhido]
    I --> P[Prévia da importação]
    P --> A[Aplicar]
    A --> R[RecurrenceRule]
    E[Editor visual] --> R
    R --> V[Prévia de ocorrências]
    R --> X[Expressão exportada e contexto]
```

## Showcase e verificação
Demonstrar edição semanal, mês curto, exclusões e conversão opcional. Verificar ida e volta por ocorrências, entradas incompatíveis, preservação dos limites, edição e layout responsivo.
