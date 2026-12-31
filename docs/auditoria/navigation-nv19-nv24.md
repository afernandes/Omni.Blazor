# Navegação NV19 a NV24

Referência NV18 em `2fa09434`. A execução local usou publicações Release de Forneria.Demo.Wasm com o mesmo SDK, sem a carga opcional wasm-tools e com caminho base `/Omni.Blazor/`. O Playground permaneceu pausado. Não houve mudança de assinatura pública.

## NV19 — TreeGrid virtual

Antes, se uma rolagem ocorria na janela antiga e outra na nova antes do mesmo quadro, o primeiro evento reservava o quadro e o segundo era ignorado. O navegador agora lê a revisão do último evento e ainda exige que seja a revisão renderizada. Cada instância guarda apenas a última linha enviada e a respectiva revisão. A navegação para uma pendência de edição passa pela mesma alteração de revisão do teclado.

| Cenário | NV18 | NV24 |
| --- | --- | --- |
| 20 eventos em quadros distintos na mesma linha virtual | 20 chamadas | 1 chamada |
| Duas revisões no mesmo quadro | Nenhuma entrega | Uma entrega da revisão atual |
| Revisão alterada sem novo evento ou descarte antes do quadro | Proteção necessária | Nenhuma entrega obsoleta no teste de navegador |

O teste de contagem usa o módulo real de dados e um receptor instrumentado, sem tráfego de rede. O teste de edição simula um erro de gravação seguido por uma rolagem atrasada. As verificações no componente real também percorrem as extremidades da grade e confirmam a rolagem manual.

Nos [seis pares alternados](navigation-nv24-pairs.json), cada página executou cinco percursos de aquecimento e 50 válidos. O cronômetro da página soma os tempos desde o disparo de cada evento de teclado até focusin na linha esperada. End, seta esquerda e Home devem focar as linhas ARIA 5001, 4992 e 2. As esperas entre quadros ficam fora do cronômetro. Os eventos são sintéticos e não medem a pintura final da tela.

| 300 percursos por versão | NV18 | NV24 |
| --- | ---: | ---: |
| Mediana | 11,5 ms | 11,5 ms |
| Percentil 95 pelo posto 285 | 16,4 ms | 15,9 ms |

A mediana foi menor em três pares e maior em três. A redução comprovada está nas chamadas repetidas. O resultado não demonstra aceleração geral do teclado. Os registros isolados de 50 percursos em cada execução de memória tiveram medianas de 13,8 ms e 10,8 ms. A comparação alternada reduz a influência da ordem e tem precedência. O protocolo anterior de NV18 incluía a automação e não é diretamente comparável.

## NV20 — Memória da lista de abas

A medição usa páginas isoladas em Chromium. Depois de 20 ciclos de aquecimento, o teste abre a lista, exige foco dentro do menu, envia Escape e exige a remoção do elemento. Em cada rodada de 1.000 ciclos há cinco pontos de coleta forçada via CDP. O controle sem referências e a rodada com uma referência fraca por menu usam páginas diferentes.

| Variação entre 0 e 1.000 ciclos | [NV18](navigation-nv24-before.json) | [NV24](navigation-nv24-after.json) |
| --- | ---: | ---: |
| Heap JS sem rastrear menus | +1.317.564 bytes | +1.317.476 bytes |
| Heap JS com referências fracas | +1.345.852 bytes | +1.339.540 bytes |
| Menus vivos após coleta final | 0 de 1.000 | 0 de 1.000 |
| Nós DOM nos cinco pontos | 3.227 | 3.227 |
| Ouvintes nos cinco pontos | 59 | 59 |

Os aumentos de heap são próximos mesmo sem as referências do teste. As contagens de ouvintes globais se mantiveram estáveis. Consulte os perfis [antes](navigation-nv24-heap-before.json) e [depois](navigation-nv24-heap-after.json).

No perfil separado de 2.000 ciclos sem referências fracas, o teste conta construções de WebAssembly.Module com origem em dotnet.runtime e agrega três snapshots por categoria. Nos dois builds a contagem de módulos no heap passou de 23 para 743 e 1.056. As instâncias passaram de 77 para 797 e 1.110. O contador do runtime cresceu 720 na primeira metade e 313 na segunda, sem construções de outras origens observadas pelo contador. Há evidência de geração de código pelo runtime nas duas revisões. O contador observa o construtor JavaScript, sem cobrir todas as formas possíveis de compilação. Não mede o heap gerenciado do .NET, não comprova estabilização e não atribui todos os bytes a uma única causa.

A investigação preservou as opções de compilação do aplicativo. Os arquivos registram apenas totais agregados dos snapshots, filtrados para diferenças de pelo menos 4.096 bytes ou 100 unidades. Os bytes de categorias nativas do snapshot não são diretamente somáveis ao heap JavaScript medido por Runtime.getHeapUsage.

## NV21 — Aprovação assíncrona nas abas

Antes, os dois testes de fechamento em grupo fechavam a aba recém-selecionada quando chegava uma aprovação antiga. A mudança de seleção agora cancela a confirmação em grupo pendente. Mesmo se a aplicação ignorar o token e responder positivamente, a aba permanece aberta. O fechamento individual continua atuando sobre a aba solicitada. Cobertura adicional para veto, reordenação, descarte e substituição de menus durante o carregamento permanece na suíte.

## NV22 e NV23 — Busca e espaço disponível

A busca incremental no submenu agora tenta a última letra como novo prefixo se a sequência completa não tiver correspondência. O prefixo é local ao nível e reinicia ao abrir ou fechar o ramo. A sequência rápida `d o p l` deve sair de Documento PDF e chegar a Planilha. O teste também exige retorno ao acionador com Escape em LTR e RTL.

Em um contêiner de 280 px com direção RTL, zoom CSS de 200% e uma cadeia de 70 caracteres sem espaços, a largura rolável da trilha caiu de 629 para 280 px e a do menu de 679 para 280 px. As abas com lista limitam títulos longos à largura disponível e preservam o nome completo na lista. A regressão confirma que os três controles continuam operáveis. O teste injeta o texto longo no DOM para verificar o layout, sem alterar os dados do Showcase.

## NV24 — Verificação integrada

- 3.610 testes aprovados em Omni.Blazor.Tests em Release. ApiCompat sem quebra em relação à DLL de NV18.
- 101 testes direcionados em cada ambiente. Server com Chromium, Firefox e WebKit e WebAssembly com Chromium e Firefox, totalizando 505 execuções aprovadas. A seleção cobre NavigationDepth, NavigationWorkspace, NavigationRegression, NavigationFocus, TreeGrid_VirtualWindow, FundamentalControls, OverlayInteraction, OverlayEdge e OverlayLifecycle.
- axe-core 4.10.3 em Chromium nas páginas de TreeGrid, Popover, ContextMenu, Tabs e Breadcrumb e nos últimos quatro estados abertos. Zero violações e zero regras incompletas nas duas versões. A avaliação não inclui leitor de tela, zoom nativo do navegador ou dispositivo físico.
- Verificação de formatação dos arquivos C# alterados com código de saída zero e aviso de carregamento do workspace. Passaram as verificações de segurança assíncrona, tokens, literais de localização e espaços em branco.

### Reprodução

Preparar os dois diretórios wwwroot com `scripts/prepare_github_pages.py` para `/Omni.Blazor`. Usar Python com Playwright e Chromium. A variável `$axe` aponta para o arquivo local axe.min.js. As medições de heap são executadas separadamente da comparação de tempo. O servidor local registrou timeouts em conexões durante os ciclos prolongados. As verificações de foco, fechamento e contagem terminaram com código zero.

```powershell
$script = 'scripts/measure_navigation_runtime.py'
python -B $script $nv18 navigation-nv24-before.json
python -B $script $nv24 navigation-nv24-after.json
python -B $script $nv18 navigation-nv24-heap-before.json --heap --cycles 2000
python -B $script $nv24 navigation-nv24-heap-after.json --heap --cycles 2000
python -B $script $nv24 navigation-nv24-pairs.json --compare $nv18 $axe
```
