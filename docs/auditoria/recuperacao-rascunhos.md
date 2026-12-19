# Recuperação de formulários e gravações interrompidas

Rodada de 17/12/2026 sobre o PR #157. O Playground permaneceu pausado. Veja o [guia de integração](../recuperacao-rascunhos.md) e o [levantamento anterior](132-resiliencia.md).

## 1. Rascunhos

O lote 132 já oferecia `DataGridFormRecovery`, com cópia no descarte, prazo para edições comuns e recibo de operações inconclusivas. O DataForm independente já expunha `FieldChanged` e o EditContext. A lacuna estava em disponibilizar à aplicação uma cópia da grade antes do descarte e importá-la em outra instância.

`CheckpointChanged` permite receber uma cópia durante a edição e também o identificador antes do envio ao provedor. `TryImport` aceita um registro autorizado em uma instância livre. Os testes cobrem cópias independentes, expiração, ocupação do vínculo, descarte, serialização e recuperação após falha. O exemplo do Showcase guarda somente os campos escolhidos e não grava dados no navegador.

## 2. Navegação

Dois testes reproduziram uma proteção que continuava registrada após descarte durante a ativação e a saída indevida quando a confirmação nativa falhava. A ativação e a liberação passaram a ser serializadas e uma confirmação indisponível impede a troca de rota. O DataForm independente permite ativação explícita. O teste com três sessões verifica o cancelamento do evento sintético beforeunload e sua liberação depois do descarte. O teste não automatiza o diálogo nativo de fechamento do sistema operacional.

## 3. Concorrência

A grade já detectava substituição da instância de uma linha local e conflitos informados pelo provedor. `VersionSelector` acrescenta a comparação da versão original quando a mesma instância muda ou um rascunho é reaberto. Foram cobertas alteração, exclusão e edição restaurada. A rejeição deixa a linha atual intacta. A validação do servidor e a transação real continuam a cargo do aplicativo.

## 4. Gravação sem resposta confiável

O formulário já reconhecia timeout, cancelamento e falhas de transporte diretas. Os testes adicionais verificam timeout encapsulado, sucesso sem item, chave divergente, JSON malformado e falha de socket. Os dois últimos casos falharam antes da correção. Cada cenário exige o mesmo identificador antes do envio e depois de serializar e restaurar a cópia. A confirmação negativa devolve o rascunho com uma única chamada de escrita.

## 5. Recuperação após gravação confirmada

Uma falha de leitura posterior ao salvamento exibia o título de falha genérica. O alerta agora informa que a alteração foi salva. Na primeira implementação, atualizar provocou duas consultas porque o evento reaplicava os parâmetros da grade. A ação isolada fez uma consulta adicional e manteve o total de inclusões em uma. O alerta tem testes diretos de desabilitação, falha, nova leitura e atributos, além do fluxo integrado.

## 6. Sessões e reconexão

Três contextos de navegador Chromium em Blazor Server, com circuitos separados e textos distintos, executaram 500 ciclos cada em 2 min 11 s. Cada um dos 1.500 ciclos incluiu editar, recriar a grade, retomar a cópia e verificar o texto e a proteção de saída. O descarte final recuperou o valor original. Esses usuários sintéticos não representam contas autenticadas nem validam isolamento de um banco de produção. A rodada prolongada usou a primeira espera de carregamento da página. As verificações seguintes passaram a aguardar o formulário interativo após um timeout de navegação no Firefox.

O WebKit apresentou uma falha de reconexão durante a inclusão. A propriedade aria-busy também era ativada pelo clique antes da validação. O teste agora exige uma resposta do circuito depois de preencher os dados e observa o estado de carregamento da ação de salvar. Passou em cinco repetições isoladas. A falha original não demonstrou perda de dados gravados.

## Verificação local

- 3.046 testes da biblioteca com cobertura e 66 testes do manifesto aprovados. A primeira suíte completa apontou a ausência de testes diretos e do registro do uso do alerta pelo componente pai. Ambos foram corrigidos.
- Builds Release do Server, WebAssembly e BrowserTests sem avisos ou erros. As verificações de segurança assíncrona, literais de localização e tokens passaram.
- Matriz final de 78 execuções aprovadas. Chromium, Firefox e WebKit passaram em 16 cenários por motor no Server e 10 por motor no WebAssembly. A rodada prolongada foi separada.
- Formatação dos arquivos C# alterados aprovada após ajuste de recuo. O carregamento do workspace gerou um aviso.
