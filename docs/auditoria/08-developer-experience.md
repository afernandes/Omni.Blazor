# 08 · Experiência do desenvolvedor

O início é curto. Instalar `AndersonN.Omni.Blazor`, registrar `builder.Services.AddOmniComponents()` e incluir `<OmniTheme />` no head. O catálogo e os exemplos evitam procurar nomes no código. Para uso de OmniAiConversation, documentar o pacote adicional junto ao componente, além do README. O caminho principal evita script global e mantém a configuração avançada opcional.

## Contrato visto pelo consumidor

Propriedade | Observação no manifesto | Convenção recomendada
---|---|---
Value, ValueChanged | 44 entradas chamadas Value incluem seletores e dados. Há 31 ValueChanged | Exigir o par para binding de campo. Não inventar callback para função de projeção.
Disabled, ReadOnly, Required | 62, 36 e 30, todos booleanos | Diferenciar bloqueio de interação, leitura e validação. Testar foco e seleção de texto.
Size | ComponentSize em 26, AvatarSize em duas, string em duas, int em uma | Documentar se representa escala visual, unidade CSS ou contagem. Manter enums específicos quando a semântica divergir.
Variant, Color | Vários enums de variante por família, Color string em cinco casos | Publicar exemplos por família e restringir entradas externas a valores aprovados pelo host.
Class, Style, Id | Class e Style em 206 entradas cada. Id não aparece como parâmetro nesse levantamento | Explicar como passar atributos ao elemento correto e como distinguir ID gerado, da raiz e do input. Não inferir que todo componente tem elemento raiz.
Label, Placeholder, ChildContent | Dez Label e 20 Placeholder, um destes é fragmento de UI | Separar rótulo acessível de dica temporária e slot de carregamento.
Loading, Error, HelperText | Três Loading, um Error e nenhum HelperText com esse nome | Descrever mecanismos equivalentes de cada família antes de ampliar APIs.

## Onde a descoberta falha

A06 afeta 24 resumos do catálogo. Para OmniTextBox há comentário válido após `@inherits FormComponent<string>`. O gerador trata o sinal de menor do genérico como início de marcação. O processo de regeneração reproduz o problema sem gerar diff. Outros 197 registros de parâmetros, eventos e slots não têm summary, incluindo repetições por herança. Separar documentação de membros declarados e herdados para evitar autorias duplicadas.

A14 explica por que a interface exibe 150 componentes em uma biblioteca com 216 entradas. Uma página pode reunir múltiplos componentes. Tornar o rótulo preciso é mais seguro que forçar uma página para cada auxiliar. [Instruções de consumo](../agent-skill.md) e MCP precisam de teste de busca por conceito após corrigir A06.

Para erros de integração, incluir no guia o caso de coluna sem PropertyName com estado persistido, a chave estável por usuário e o resultado de gravação indisponível. O teste `OmniDataGridSortViewStateTests` já separa a exigência de coluna nomeada para quem habilita estado. Preservar essa ergonomia.
