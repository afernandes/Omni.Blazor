# Teclado virtual

A página [Virtual Keyboard](https://afernandes.github.io/Omni.Blazor/showcase/virtual-keyboard) reúne os exemplos. Para executar a versão desta branch, inicie o Forneria.Demo e abra `/showcase/virtual-keyboard`.

## Digitação sequencial

Use o vínculo direto para uma sequência de dígitos ou uma caixa de busca. A tecla de apagar remove o último grafema. O valor continua sendo uma string, inclusive se começar com zero.

```razor
<OmniTextBox @bind-Value="_pin" ReadOnly />
<OmniVirtualKeyboard @bind-Value="_pin" Type="VirtualKeyboardType.Numeric" MaxLength="6" />
```

Declare `private string _pin = string.Empty;` no arquivo parcial. O evento `OnKeyPress` preserva o texto tentado em `Text`. Consulte `ValueChanged` nos argumentos para distinguir uma edição de um caractere recusado por `MaxLength`. O limite usa unidades UTF-16 e aceita ou recusa uma tecla inteira, inclusive .com. Evite registrar eventos de digitação de dados sensíveis.

## Edição de um formulário

```razor
<OmniVirtualKeyboardScope Placement="VirtualKeyboardPlacement.Auto">
    <OmniTextBox @bind-Value="_nome" aria-label="Nome" />
    <OmniTextArea @bind-Value="_notas" aria-label="Notas" />
    <OmniNumeric TValue="decimal" @bind-Value="_quantidade" />
</OmniVirtualKeyboardScope>
```

Declare os campos de texto como string e a quantidade como decimal. Importe Omni.Blazor.Components e Omni.Blazor.Models. Use o registro padrão AddOmniComponents e um modo interativo do Blazor.

- A edição ocorre no campo ativo. O controle recebe os eventos de entrada e continua responsável por máscara, validação e conversão. Em inputs sem seleção disponível, como email nativo, a inserção ocorre no final.
- Campos desabilitados, somente leitura, dentro de uma região inerte ou com o atributo `data-vk-ignore` são excluídos. Escopos aninhados têm destinos independentes. A tecla de confirmação insere uma quebra de linha na área de texto. Em outros campos envia Enter, sem submeter automaticamente o formulário.
- Inline mantém o painel na página. Antes do primeiro foco, ele procura o primeiro campo elegível. Top e Bottom ancoram o painel na janela. Auto escolhe o lado do campo com mais espaço. Escape, Fechar ou toque fora dispensam o painel flutuante.
- AutoLayout usa inputmode numeric ou decimal. Defina AutoLayout como false para manter Type. Layout personalizado tem prioridade. Numeric é destinado a dígitos. Decimal usa o separador da cultura de formatação. Combined combina texto e números. Qwertz e Azerty rearranjam letras com a camada de símbolos padrão. Para outras convenções, forneça Layout.
- O teclado nativo do dispositivo permanece disponível. O escopo não lê o texto de um campo para uma segunda propriedade nem registra um segundo valor no formulário. O aplicativo mantém a responsabilidade pela proteção dos dados.

## Recursos opcionais para terminais

```razor
<OmniVirtualKeyboardScope Placement="VirtualKeyboardPlacement.Bottom"
                          SuppressNativeKeyboard="true"
                          RepeatOnHold="true"
                          ShowEditingKeys="true">
    <OmniTextBox @bind-Value="_nome" aria-label="Nome" />
    <OmniTextArea @bind-Value="_notas" aria-label="Observações" />
</OmniVirtualKeyboardScope>
```

Os três parâmetros começam desligados. Habilite cada um conforme a operação do terminal.

| Parâmetro | Comportamento |
| --- | --- |
| `SuppressNativeKeyboard` | Solicita `inputmode="none"` nos campos elegíveis do escopo. Preserva o modo numérico original para escolher o teclado e restaura o atributo ao desabilitar a opção ou descartar o componente. O sistema operacional pode ignorar a solicitação. |
| `RepeatOnHold` | Repete letras, números, espaço, Backspace e setas de cursor após 500 ms, a cada 90 ms. Soltar o ponteiro, sair da tecla, perder foco ou cancelar o toque interrompe a repetição. Enter e mudanças de campo não se repetem. |
| `ShowEditingKeys` | Acrescenta Caps Lock, duas setas de cursor e os botões de campo anterior e seguinte. As setas respeitam a direção do campo. A ordem das teclas latinas predefinidas permanece estável. |

Caps Lock afeta letras e é reiniciado na troca de campo. As setas usam segmentação em grafemas quando o navegador fornece Intl.Segmenter. Os botões de navegação percorrem os campos editáveis e tabuláveis do escopo em ordem de documento, voltando à outra extremidade ao chegar ao fim. A tecla Tab física continua sob controle do navegador. Um escopo aninhado tem seu próprio destino.

Em um diálogo ou painel lateral com popover aberto, Escape fecha primeiro o teclado flutuante ativo e devolve o foco ao campo. O próximo Escape fica disponível para o contêiner. A digitação continua dependendo do circuito para atualizar o modelo no Blazor Server. A reconexão de um circuito existente não equivale a armazenamento persistente ou recuperação de rascunhos.
