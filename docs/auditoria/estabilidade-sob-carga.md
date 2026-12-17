# Estabilidade sob carga e descarte de componentes

Rodada local de 17/12/2026 sobre os oito commits do PR #156. O Playground permaneceu pausado. Os resultados seguintes se referem à branch de continuação.

## 1. EntityPicker e TransferQueue

O log da execução anterior apontou que o dispatcher do bUnit não executou a primeira asserção do EntityPicker antes do prazo. Na fila, uma asserção sobre a conclusão falhou dentro do prazo. As evidências não isolam o motivo do atraso.

Para comparar antes e depois, executei os dois casos 12 vezes em grupos de até quatro processos de teste simultâneos com DOTNET_PROCESSOR_COUNT=2 por processo. Foram 24 aprovações em cada etapa. Não reproduzi os estouros. Não alterei a implementação dos componentes com base nesses sintomas.

- O teste do seletor confirma o cancelamento da consulta anterior e aguarda a nova opção sem bloquear a thread, verificando também a ausência do rótulo antigo.
- O teste da fila usa uma tarefa para manter o trabalho em andamento até observar 2 de 5 bytes sem conclusão. Só então libera o trabalho e verifica os 5 bytes e o estado concluído. As esperas assíncronas têm limite de cinco segundos.

## 2. Heap gerenciado e JS Interop

[ManagedRetentionTests](../../test/Omni.Blazor.Tests/Services/ManagedRetentionTests.cs) mantém o controlador da fila vivo ao descartar dez contextos. A referência JS de cada Popover deixa de aceitar acesso ao componente, e o teste confirma a remoção de Escape. Após a coleta forçada, nenhuma das 30 referências fracas para filas, popovers e receptores JS mantinha alvo vivo. O bUnit usa um módulo de teste. A medição com o servidor real aparece na seção 6.

## 3. DataGrid

As regressões reproduziram notificações após o descarte. A entrega tardia de um evento de redimensionamento e de uma soltura sobre o painel de agrupamento disparava um callback cada. O preenchimento de 101 linhas por 100 colunas ainda publicava uma rejeição por tamanho. As três entradas agora encerram o processamento antes de tocar na grade descartada.

A seleção de 201 testes passou, incluindo os cenários de sobreposição de pesquisa, ordenação e paginação, reentrada no cancelamento, resposta obsoleta e falha de provedor após o descarte.

## 4. Perda do circuito

[CircuitRecoveryBrowserTests](../../test/Omni.Blazor.BrowserTests/CircuitRecoveryBrowserTests.cs) abre uma inclusão, preenche o nome e encerra o processo de teste antes de salvar. Um servidor novo na mesma porta não conhece o circuito anterior. O navegador carrega um documento novo, exibe os dados iniciais e permite nova edição com o nome em branco.

O rascunho em memória se perde com o circuito. A reconexão ao circuito ainda vivo mantém o rascunho no teste de interrupção temporária. O cenário usa o provedor do showcase, sem persistência de dados de produção. Não foi introduzido armazenamento de campos do usuário no navegador.

## 5. Foco em diálogos aninhados

O cenário falhava ao tentar focar o primeiro controle útil depois de um campo em uma região inerte. A seleção do foco inicial e a navegação circular agora excluem elementos indisponíveis. O teste do módulo real em DOM controlado também cobre visibilidade oculta, tabindex negativo, Shift+Tab, Tab e restauração ao gatilho de cada camada.

## 6. Sessões simultâneas

[ConcurrentInteractionBrowserTests](../../test/Omni.Blazor.BrowserTests/ConcurrentInteractionBrowserTests.cs) abre três contextos independentes e sincroniza a abertura e o fechamento de uma confirmação, um Popover e uma inclusão cancelada no DataGridForm. Verifica a presença e o fechamento das camadas, o foco dos gatilhos e erros de página. O padrão é de três ciclos. Para reproduzir a rodada prolongada com o Server compilado em Release, use um terminal PowerShell dedicado.

```powershell
$env:OMNI_BROWSER_HOST = 'server'
$env:OMNI_BROWSER_ENGINE = 'chromium'
$env:OMNI_STRESS_CYCLES = '500'
dotnet test test/Omni.Blazor.BrowserTests -c Release --filter 'FullyQualifiedName~ConcurrentInteractionBrowserTests'
```

A execução de 500 ciclos por sessão terminou em 2 min 55 s, com 1.500 aberturas e fechamentos. O processo Forneria.Demo do teste foi amostrado com `dotnet-gcdump report -p <PID>` (ferramenta 10.0.750501) a intervalos de aproximadamente 23 segundos. Cada coleta induz uma coleta de lixo. Os valores são observações durante o teste e não representam uma comparação de versões.

| Amostra | Heap gerenciado em bytes | Objetos | OmniPopover | DotNetObjectReference de OmniPopover | OmniDataGridForm |
| --- | ---: | ---: | ---: | ---: | ---: |
| 1 | 26.340.488 | 182.320 | 12 | 12 | 3 |
| 2 | 21.965.631 | 184.904 | 12 | 12 | 3 |
| 3 | 19.679.716 | 185.127 | 12 | 12 | 3 |
| 4 | 17.155.775 | 184.028 | 12 | 12 | 3 |
| 5 | 16.835.810 | 183.761 | 12 | 12 | 3 |
| 6 | 16.740.271 | 184.477 | 12 | 12 | 3 |
| 7 | 16.863.551 | 183.235 | 12 | 12 | 3 |

A oitava tentativa de coleta falhou ao fim da execução e foi excluída. A ferramenta informou possível perda de eventos em heaps grandes no .NET 10. As contagens monitoradas não cresceram nesta janela. Os dados não permitem excluir vazamentos em outros fluxos ou sessões de várias horas.

## Validação local

- Server, WebAssembly e BrowserTests compilados em Release sem erros ou avisos.
- 108 execuções aprovadas na seleção de navegador. Em Chromium, Firefox e WebKit foram 21 por motor no Server e 15 por motor no WebAssembly. A execução prolongada foi separada.
- Verificações de segurança assíncrona e literais de localização aprovadas.
- 3.030 testes da biblioteca aprovados, sem casos ignorados. A verificação de formatação dos arquivos C# alterados terminou com código zero e aviso de carregamento do workspace.
