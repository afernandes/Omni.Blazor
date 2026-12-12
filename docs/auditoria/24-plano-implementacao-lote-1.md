# 24 · Plano de implementação do primeiro lote

Base conferida em 3a9499b. Plano aprovado. Consulte o [resultado do lote 1](25-resultado-lote-1.md). O [backlog](18-backlog-de-melhorias.md) define os achados e as [sondas](evidencias/experimentos.md) registram as reproduções. Este lote cobre apenas os seis itens selecionados. O [roadmap](19-roadmap.md) mantém A03–A06, A08–A10 e A14–A17 nas etapas seguintes.

## Fluxo de entrega por correção

```mermaid
flowchart LR
    R[Reproduzir no código atual] --> T[Teste de regressão falha pelo motivo previsto]
    T --> C[Correção mínima]
    C --> V[Teste passa e cenários vizinhos permanecem verdes]
    V --> E[Registrar evidência e impacto]
    V -->|Regressão| C
```

Cada item terá teste permanente com nome Metodo_Cenario_ResultadoEsperado. Registrar comando, resultado anterior e posterior, arquivos e limitações no [progresso](23-progresso.md). Falha de infraestrutura não vale como reprodução. Preservar assinaturas públicas, formato persistido, identidade visual e arquivos locais. Não incluir dependências de produção.

## 1 · A01 — Identidade de campos

Em FormComponent e no registro do OmniForm, distinguir a inscrição anterior do vínculo recebido. Na troca de nome, expressão, modelo ou registro, invalidar o trabalho assíncrono antigo, limpar somente as próprias mensagens e retirar a inscrição anterior pela identidade correta. Preservar Name explícito e a inscrição de outro componente que reutilize o nome.

```mermaid
flowchart LR
    A[Receber parâmetros] --> B{Mudou vínculo?}
    B -->|Sim| C[Invalidar validação e retirar registro antigo]
    C --> D[Resolver nome e campo atuais]
    D --> E[Registrar se aplicável]
    B -->|Não| F[Preservar estado]
```

Aceite em bUnit com OmniColorPicker e formulário real. Exercitar A → null → B no mesmo EditContext, validação antiga concluída depois da troca, alteração de Name, colisão de nomes e descarte. Verificar nome, destinatário, mensagens e contagem de eventos.

## 2 · A12 e A11 — Persistência do DataGrid

Separar ordem de intenção, que pertence ao grid, do resultado efetivo, que pertence ao adaptador de armazenamento. Manter correções e testes independentes.

```mermaid
sequenceDiagram
    participant G as DataGrid
    participant P as Callback do pai
    participant S as Storage
    G->>G: Reservar revisão A e capturar chave
    G->>P: Notificar A
    G->>G: Reservar revisão B
    G->>P: Notificar B
    P-->>G: B concluído
    G->>S: Revalidar e gravar B sob exclusão
    S-->>G: Sucesso ou falha explícita
    P-->>G: A concluído
    G->>G: Ignorar gravação obsoleta
```

- **A12** — Em OmniDataGrid.razor.cs, reservar revisão antes da suspensão externa. Coordenar reset e remoção com escritas em andamento. Invalidar pendências ao trocar chave ou descartar. Não manter semáforo durante callback do consumidor. Usar TaskCompletionSource para inverter conclusões, comparar estado visível e último JSON, testar reset, troca de chave, descarte e recarga.
- **A11** — Em DataGridStateStorageService e omni-core.js, retornar resultado explícito nas operações tipadas de gravação e remoção. Manter os caminhos existentes de tema, histórico e tour. Exercitar sucesso, falha de cota, remoção bloqueada e cancelamento, incluindo teste do módulo JS real em contexto isolado.

## 3 · A02 e A07 — Acessibilidade e tema

- **A02** — Em OmniSplitter, separar os botões da barra focável, vincular nome e painel e sincronizar valor e limites com a posição efetiva. Preservar arraste e foco. Testar os dois eixos, teclado, ponteiro, limites, colapso e expansão. Inspecionar árvore acessível e executar axe no divisor. Registrar mudança de DOM que possa afetar seletores.
- **A07** — No tema do contador de sucesso do OmniPanelMenuItem, ajustar o par texto e superfície sem modificar a cor global de sucesso. Registrar imagens antes e depois. Medir contraste efetivo de texto normal de pelo menos 4,5:1 em claro, escuro, hover, seleção e menu flutuante. Separar falhas do shell.

## 4 · A13 — Upload da demonstração

O host Forneria.Demo recebe arquivos de UploadPage e TransferQueuePage. Proposta de padrão público sem persistência, sem servir uploads existentes. Preservar a demonstração local de envio real mediante configuração explícita em Development, com armazenamento temporário isolado fora do webroot, limites individuais e totais, validação dos formatos aceitos, entrega controlada e limpeza. Atualizar os dois exemplos para indicar disponibilidade e evitar sucesso fictício. Não apagar nem mover arquivos preexistentes.

```mermaid
flowchart LR
    H[Host] --> P{Development e opção local habilitada?}
    P -->|Não| N[Sem escrita ou entrega de uploads]
    P -->|Sim| V[Validar requisição e lote]
    V -->|Inválido| R[Recusar sem resíduos]
    V -->|Válido| T[Armazenar temporariamente e limpar]
```

Testar em hosts isolados com arquivos sintéticos. Perfil público sem escrita ou acesso a arquivos, opção desativada por padrão, perfil local com envio válido, rejeição por tipo ou limite, falha parcial e limpeza. Conferir as duas páginas em Server e WASM.

## Fechamento

Executar testes dirigidos por item e depois build Release, suíte .NET, verificações de scripts, formatação dos arquivos tocados e matriz de navegador pertinente. Comparar com a [baseline](22-evidencias-e-cobertura.md), que já contém 25 diagnósticos de formato. Regenerar manifesto e recursos se necessário. Atualizar status no roadmap sem retirar os demais itens. Separar resultado local de homologação assistiva e de implantação. Sem publicação externa.
