# 03 · Arquitetura atual

```mermaid
flowchart TD
  S[Forneria Server] --> P[Forneria Pages]
  W[Forneria WASM] --> P
  P --> AI[Omni.Blazor.Ai]
  AI --> R[Omni.Blazor]
  P --> R
  F[FoodService] --> FP[FoodService.Pages] --> R
  H[Templates.Host] --> T[Templates] --> R
  R --> L[Omni.Localization]
  J[Json] --> L
  PO[Po] --> L
  G[ManifestGen] --> AI
  G --> R
  G -. gera .-> M[components.json]
  M -. embutido .-> MCP[MCP]
```

Setas contínuas indicam dependências selecionadas. As referências diretas adicionais constam no [grafo tabular](evidencias/projetos.csv). Não há ciclo de ProjectReference nessa leitura. A direção permite alterar o cliente de IA ou os provedores de idioma sem converter o núcleo em aplicação. Manter essa separação.

## Fluxos em execução

```mermaid
sequenceDiagram
  participant P as Pai
  participant I as FormComponent
  participant E as EditContext
  participant V as Validador
  P->>I: Value e ValueExpression
  I->>I: Resolver identificador do campo
  I->>P: ValueChanged
  I->>E: NotifyFieldChanged
  I->>V: Validar com cancelamento
  V-->>I: Resultado
  I->>E: Publicar se contexto e versão conferem
```

A ordem inclui uma suspensão no callback do pai. Antes da retomada o vínculo pode mudar. O teste A01 demonstra estado obsoleto já na atualização dos parâmetros. O risco de publicação em outro campo precisa de teste adicional.

`AddOmniComponents` registra capacidades JS por escopo e serviços de UI. A extensão em `src/Omni.Blazor/Extensions/ServiceCollectionExtensions.cs` separa registros substituíveis TryAdd e concretos AddScoped. O host é dono do escopo, cada componente é dono de suas inscrições. Em Server um circuito pode sobreviver à troca de página. Em WASM um serviço de escopo pode permanecer durante toda a sessão. O descarte do componente continua necessário.

O caminho de estilo parte de OmniTheme, do bundle SCSS e dos atributos no HTML. Módulos ES são carregados sob demanda por áreas. O contrato de sucesso deve atravessar ambas as linguagens, como mostra A11. A biblioteca expõe operações de baixo nível, por exemplo DialogReference.Tcs. Restringir sua visibilidade agora quebraria consumidores. Medir uso e oferecer operação de conclusão controlada antes de descontinuar acesso.
