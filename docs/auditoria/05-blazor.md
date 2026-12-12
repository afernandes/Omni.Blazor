# 05 · Blazor e ciclo de vida

**A01** é reproduzível com [o experimento de campo](evidencias/experimentos.md). `FormComponent.OnParametersSet` só escreve o identificador quando há expressão. Ao receber null explicitamente mantém o nome calculado. O registro de OmniForm ocorre no primeiro render, mas a remoção procura o nome corrente. Se o nome mudar sem recriar a instância, a chave antiga pode sobreviver. O uso de `@key="_ctx"` no EditForm protege a troca de contexto inteiro, sem cobrir o mesmo contexto com campo diferente.

O caminho de validação em `FormComponent.cs` 199–276 já testa versão, descarte e identidade do campo. Preservá-lo. Incluir a troca de expressão no mesmo limite de invalidação. Limpar apenas as mensagens que o próprio componente publicou. Testar expressão válida → nula → outra válida e Name explícito com e sem registry.

**A10** envolve uma transição de assinatura independente. Quando Query e Breakpoint passam a null, o monitor antigo não é retirado. O módulo já remove a assinatura ao receber outra consulta, mas não recebe comando nessa transição. Além disso, gravar a consulta antes do await inibe a tentativa seguinte em caso de exceção. Separar falha de interop de exceção de callback. Manter SSR sem dependência do DOM e iniciar o monitor após renderização interativa.

**A03** mostra o limite de `@key`. A chave das abas mantém a identidade dos botões, porém a referência do painel inativo não resolve. Testar também inclusão, remoção e reordenação com ActiveIndex controlado, sem disparar callback duplicado nem recriar formulários inadvertidamente.

**A11–A12** distinguem serialização do acesso e ordem de intenção. A sonda A12 manteve two em memória e entregou one na última gravação. O semáforo não restaura a ordem anterior ao callback. Em uma navegação, o componente precisa invalidar operações pendentes antes de liberar dependências. Para serviços de interop, prever desconexão sem engolir exceções do consumidor. [Guia de descarte do Blazor](https://learn.microsoft.com/en-us/aspnet/core/blazor/components/component-disposal?view=aspnetcore-10.0).

Não foi identificada justificativa para trocar FormComponent por InputBase em massa. Uma migração afetaria validação, integração com registry, parâmetros e consumidores derivados. O investimento imediato deve se concentrar nas transições observadas.
