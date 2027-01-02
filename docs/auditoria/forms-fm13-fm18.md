# Edição e persistência · FM13 a FM18

O controle é FM12 (`618e0bff`). O Playground permaneceu pausado. A recuperação persistente de rascunhos continua opcional. A cópia em memória de `Snapshot()` dura enquanto o formulário mantém aquele modelo e não habilita persistência no navegador.

## FM13 e FM14 · Restaurar sem perder o estado de edição

- A cópia padrão continua superficial. Restaurar limpa a marca de modificação dos campos escalares restaurados que estavam limpos na captura. Uma alteração em uma lista mutável permanece sinalizada, pois restaurar a mesma referência não desfaz a alteração.
- `OmniDataForm` encaminha `SnapshotFactory` e `SnapshotRestorer` ao `OmniForm`. A fábrica precisa copiar o modelo e os filhos mutáveis. Ela é chamada na captura e novamente em cada restauração. A instância original não é aceita como cópia. O restaurador recebe o modelo atual e uma cópia independente. Essa mudança evita que a segunda edição altere a versão salva em memória.
- Uma restauração profunda de um modelo inicialmente limpo redefine as marcas de edição do contexto. Quando já havia alterações na captura, a restauração mantém as marcas anteriores e trata de forma conservadora os campos aninhados. Sem captura, o reset preserva os dados modificados.
- A validação explícita entrega o evento de campo aos validadores e preserva a marca de modificação anterior. Validar um cadastro novo e cancelar sem editar não abre a confirmação de descarte.

## FM15 a FM17 · Erros do servidor e ciclo CRUD

O provedor pode associar erros a caminhos de propriedades do esquema. O cadastro de clientes do Showcase usa o seguinte retorno.

```csharp
return DataGridFormMutationResult<ClienteCadastro>.ValidationFailedForFields(
    new Dictionary<string, string[]>
    {
        [nameof(ClienteCadastro.Nome)] = ["Já existe um cliente com este nome."]
    });
```

A fábrica copia as mensagens. O editor associa caminhos visíveis ao EditContext, aceita diferenças de caixa e direciona o foco ao primeiro campo inválido disponível. Caminhos desconhecidos e chaves vazias permanecem no aviso geral. O callback de falha recebe todas as mensagens. `ValidationFailed(IEnumerable<string>, string?)` continua disponível para falhas gerais.

Ao editar, apenas a mensagem do servidor daquele campo é retirada. A nova tentativa limpa as mensagens da resposta anterior e executa a validação novamente. As mensagens de outros validadores são preservadas. A gravação bloqueia os editores até a resposta. Após rejeição, o usuário pode corrigir e reenviar sem perder os dados. Uma confirmação de descarte aberta bloqueia a submissão.

## FM18 · Evidências

Com o mesmo executável de testes e troca exclusiva da DLL da biblioteca, 6 dos 17 casos comuns passaram em FM12 e 17 em FM18. Os cinco casos que dependem das APIs novas foram executados somente em FM18. Os 22 casos novos passaram na suíte final.

| Operação | FM12 | FM18 |
| --- | --- | --- |
| Três restaurações com lista e objeto filho | A segunda recuperava dados já editados | As três recuperam o estado capturado |
| Validação explícita de campo limpo | Marcava edição | Continua limpo com um evento de campo |
| Edição durante a gravação de criação ou alteração | Campo habilitado | Bloqueado e liberado após a rejeição |
| Envio durante a confirmação de descarte | Uma gravação indevida | Zero gravações |
| Descarte com contexto vivo | 0 de 75 referências retidas | 0 de 75 referências retidas |

### Medições

Foram usados cinco pares com ordem alternada e sem a matriz local de navegadores em execução. Cada rodada usa cinco montagens por estratégia. Cada amostra executa 200 ciclos de captura, edição de um escalar e restauração em um modelo com um cliente e 20 contatos. São 25 amostras por estratégia, totalizando 10.000 ciclos por versão. Os números abaixo são medianas por bloco de 200 ciclos.

| Estratégia | Tempo FM12 | Tempo FM18 | Bytes FM12 | Bytes FM18 |
| --- | ---: | ---: | ---: | ---: |
| Superficial | 0,155 ms | 0,121 ms | 70.448 | 70.448 |
| Profunda configurada | 0,327 ms | 0,509 ms | 320.048 | 569.648 |

Na primeira implementação, o registro de campos limpos consumiu 166.448 bytes em um bloco superficial. A versão final só registra propriedades quando o contexto já está modificado. A cópia profunda passou a alocar mais 1.248 bytes por ciclo neste modelo, pois a restauração precisa de uma segunda cópia independente. A diferença mediana foi de 0,182 ms por bloco. O custo depende da fábrica fornecida pela aplicação.

Os tempos incluem aquecimento e variam com a carga. As alocações usam `GC.GetAllocatedBytesForCurrentThread()` no dispatcher. O teste de retenção mantém o EditContext vivo após descarte e coleta explícita, verificando 50 formulários e 25 objetos raiz retornados pela fábrica por versão. Não mede o heap JavaScript, nem a latência de um servidor de produção.

### Verificações

- 3.744 testes .NET em Release aprovados sem exclusões. ApiCompat aprovado contra FM12. Manifesto regenerado. O formatador terminou com código zero e aviso de carregamento do workspace. Segurança assíncrona, tokens de componentes e literais de localização passaram.
- 47 testes por combinação em Server com Chromium, Firefox e WebKit e WebAssembly com Chromium e Firefox. As 235 execuções passaram. O Showcase usa provedor em memória. Nos cinco ambientes, o teste de cliente duplicado conferiu mensagem, foco, aria-invalid e remoção do erro após edição.
- axe-core 4.10.3 no Chromium 160.0.8195.19 produziu resultados idênticos em form-validation, data-form, data-form-wizard, formfield e stepper. Nenhuma violação ou item de revisão. A verificação automática não cobre leitores de tela reais.

### Reprodução

1. Compilar os testes em Release e duplicar o diretório de saída. Na pasta de controle substituir só `Omni.Blazor.dll` pela DLL de FM12.
2. Rodar `dotnet vstest Omni.Blazor.Tests.dll "--TestCaseFilter:FullyQualifiedName~PersistenceFlow&FullyQualifiedName!~FieldResponse&FullyQualifiedName!~GraphOptions" "--Logger:console;verbosity=detailed"` nas duas pastas. Em FM18 executar também o filtro completo `FullyQualifiedName~PersistenceFlow`.
3. Para as medições usar `FullyQualifiedName~PersistenceFlowLifetimeTests` em cinco pares alternados e coletar as linhas `Persistence cycle`.
4. Usar a [matriz e o comando de acessibilidade de FM06](forms-fm01-fm06.md#reprodução) nas publicações locais correspondentes.
