# Sessões simultâneas e descarte

## Medição de referência

Em Release, no commit bdc8a20, foram executados seis processos sequenciais do host de ensaio em Chromium. Cada processo abriu três contextos com Blazor Server, interrompeu cada conexão uma vez, reconectou e alternou a montagem da grade de 100 mil registros com 64 campos. Cada amostra força coleta de lixo. A contagem solicitada exclui as duas montagens de preparação.

| Processo | Ciclos por circuito | Duração do laço em segundos | Heap inicial em MB | Heap final em MB |
| --- | ---: | ---: | ---: | ---: |
| 1 | 1.500 | 13,4 a 13,5 | 15,03 a 22,38 | 15,83 a 16,47 |
| 2 | 1.500 | 18,7 a 18,8 | 15,08 a 17,92 | 16,60 a 16,87 |
| 3 | 10.000 | 95,1 a 95,5 | 15,99 a 16,43 | 11,06 a 11,51 |
| 4 | 10.000 | 93,1 a 93,4 | 15,76 a 19,43 | 10,37 a 11,00 |
| 5 (pausa de 200 ms) | 1.500 | 335,3 a 335,4 | 14,74 a 15,00 | 7,50 a 7,91 |
| 6 (pausa de 200 ms) | 3.000 | 650,8 a 651,1 | 13,15 a 16,08 | 9,63 a 10,00 |

As faixas mostram amostras do heap gerenciado compartilhado do processo, em milhões de bytes, coletadas em instantes diferentes pelos três circuitos. Não se deve somá-las. Nos 82.500 ciclos, nenhuma referência rastreada sobreviveu de uma amostra para a próxima e as 18 amostras finais tinham zero referências vivas. Os 18 circuitos fecharam e registraram o descarte. Isso cobre volume de interações e retenção dos componentes observados. A duração máxima de 10 minutos e 51 segundos não substitui um ensaio de várias horas.

## Reprodução em PowerShell

```powershell
$projeto = 'benchmarks/Omni.Blazor.Interactions'
dotnet build $projeto -c Release
$rodadas = @((1500, 0), (1500, 0), (10000, 0), (10000, 0), (1500, 200), (3000, 200))
foreach ($rodada in $rodadas) {
    $ciclos, $pausa = $rodada
    dotnet "$projeto/bin/Release/net10.0/Omni.Blazor.Interactions.dll" $ciclos $pausa 3 true 0
    if ($LASTEXITCODE) { throw 'Falha na rodada de memória' }
}
```

## Descarte em navegação interna

O ensaio `--navigation` alterna duas rotas do Blazor Server 25 vezes. Abre o editor da grade e navega pelo Blazor com o modal aberto. Clicar no menu por trás dele é impedido pela camada de fundo. A rota de destino deve remover essa camada e montar uma grade com campos de entrada. A última rota força coleta e exige que o circuito seja o mesmo desde o início.

Chromium, Firefox e WebKit concluíram 25 ciclos cada. O resultado por motor foi de 125 referências fracas e zero alvos vivos no final. A medição acompanha RecoveryGrid, OmniDataGridForm, Workload, OmniDataGrid e OmniTextBox. Não mede diretamente memória nativa, objetos internos do navegador ou todos os assinantes JavaScript.
