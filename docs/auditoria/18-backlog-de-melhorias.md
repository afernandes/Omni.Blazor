# 18 · Backlog consolidado

**5 P1, 9 P2, 2 P3 e 1 P4.** Nenhum P0 demonstrado. Ordem de execução em [19](19-roadmap.md). P é uma mudança localizada, M exige integração entre camadas ou estados e G envolve múltiplos projetos ou pipelines. O risco após o esforço é de implementação. Caminhos Components, Services, Models, Themes e wwwroot são relativos a src/Omni.Blazor. Forneria.Demo.Pages fica em src/Forneria.Demo. Linhas referem-se ao commit de referência. Os vínculos de capítulo incluem as referências técnicas e as [sondas](evidencias/experimentos.md) são reproduções locais.

## A01 · P1 · Formulários · vínculo removido

**Omni.Blazor** · confiança alta · [análise 05](05-blazor.md)

`Components/Base/FormComponent.cs:140–155, 449–465 e Components/Forms/OmniForm.razor:369–385`

A sonda de OmniColorPicker retém Brand após receber expressão nula. Só há atribuição no ramo não nulo e registro no primeiro render. Identidade obsoleta pode direcionar validação ao modelo anterior. Quem reutiliza o campo perde previsibilidade e o operador pode ver erro no registro errado.

**Correção proposta** — Invalidar validação e mensagens próprias, retirar registro anterior por identidade e recalcular inclusive sem expressão. Recriar via chave é mitigação apenas quando descartar edição é aceitável.

**Esforço e risco** — M · alto · altera limpeza de estado, sem nova assinatura. Sem dependência bloqueante.

**Aceite** — Repetir a sonda A01 e alternar A → null → B com mesmo contexto. Consultar ambas as chaves após descarte e contar notificações.

## A02 · P1 · Acessibilidade · posição do divisor

**Omni.Blazor** · confiança alta · [análise 09](09-acessibilidade.md)

`Components/Layout/OmniSplitter.razor:54–106`

Separadores focáveis sem valor atual, com botões de recolher dentro do papel. O axe contou 15 sem valor na rota a 320 px. A árvore acessível não comunica a posição. O integrador não consegue corrigir cada barra pelo atributo da raiz e o usuário perde referência ao ajustar painéis.

**Correção proposta** — Expor nome, painel controlado e valor compatível com limites reais. Mover ações para irmãos. Remover foco só seria válido em separador decorativo.

**Esforço e risco** — M · médio · pode afetar seletores descendentes e ordem de foco. Sem dependência bloqueante.

**Aceite** — Checar setas, limites, colapso, retorno de foco e árvore acessível nos dois eixos. Zerar aria-required-attr e nested-interactive atribuíveis ao divisor.

## A07 · P1 · Design · contraste de contador de sucesso

**Omni.Blazor** · confiança alta · [análise 06](06-design-system.md)

`Themes/_components.scss:856–859 e Components/Navigation/OmniPanelMenuItem.razor:42–48`

Em citation, texto de 11 px com relação 3,0. A variante good usa o mesmo token como tinta e mistura de fundo. O par não atende ao limiar de texto comum. Customizadores não têm ajuste local documentado e leitores com baixa visão perdem o contador.

**Correção proposta** — Criar par semântico de superfície e texto de status, começando pela variante medida. Escurecer o token global afetaria elementos não relacionados.

**Esforço e risco** — P · médio · diferença visual deliberada. Sem dependência bloqueante.

**Aceite** — Medir ≥4,5 para texto normal em claro e escuro, item selecionado, hover e flyout. Isolar contraste residual da navegação da demo.

## A12 · P1 · Concorrência · estado persistido retrocede

**Omni.Blazor** · confiança alta · [análise 05](05-blazor.md)

`Components/Data/OmniDataGrid.razor.cs:292–310,415–443`

A sequência é gerada após aguardar ViewStateChanged. No ensaio A12 a busca visível ficou two e o último JSON armazenável voltou a one. A exclusão mútua serializa uma ordem incorreta. Integradores com callbacks assíncronos podem restaurar pesquisa e filtros antigos na próxima visita.

**Correção proposta** — Reservar a revisão na captura antes do callback. Invalidar pendentes em reset, nova chave e descarte. Conferir revisão sob o gate sem bloquear callback externo. Serializar todos os callbacks reduziria responsividade.

**Esforço e risco** — M · médio · muda ordem efetiva de gravação, manter eventos públicos. Independente de A11. Integrar os testes após as duas correções.

**Aceite** — Passar A12 com último JSON two, reset durante callback, chave trocada e desmontagem. Confirmar em navegador após recarga com storage disponível.

## A13 · P1 · Segurança · upload persistente na demonstração

**Forneria.Demo** · confiança alta no desenho · risco condicional à exposição · [análise 10](10-seguranca.md)

`src/Forneria.Demo/Forneria.Demo/Program.cs:59–73,108–138`

Endpoint de demonstração grava no diretório servido, mantém extensão e desativa antiforgery. O limite por arquivo é 10 MiB. Se publicado com escrita, pode hospedar conteúdo não confiável ou acumular arquivos no mesmo domínio. Exemplo copiável induz implantação inadequada.

**Correção proposta** — Desabilitar escrita no perfil público. Para persistência real, isolar entrega e aplicar controles do capítulo 10. Nome aleatório sozinho não controla conteúdo.

**Esforço e risco** — M · médio · altera a demo, sem impacto binário na RCL. Sem dependência bloqueante.

**Aceite** — Em configuração pública garantir nenhuma gravação. Em fixture autorizada validar tipo, tamanho total, limpeza e entrega isolada.

## A03 · P2 · Acessibilidade · abas e painéis

**Omni.Blazor** · confiança alta · [análise 09](09-acessibilidade.md)

`Components/Navigation/OmniTabs.razor:8–30, 69–99`

Quatro botões com tabIndex 0 e só um destino existente. ArrowRight e End não movem o foco. Tab e Enter selecionam Histórico. Referências quebradas e tabulação longa. Consumidores com formulários pagam várias paradas por grupo e usuários de teclado perdem a navegação prevista.

**Correção proposta** — Usar foco móvel e alvos estáveis sem montar todo o conteúdo antecipadamente. Um painel comum pode ser alternativa se a relação for inequívoca. Definir ativação manual para conteúdo caro.

**Esforço e risco** — M · médio · ordem de Tab e estratégia de montagem observáveis. Sem dependência bloqueante.

**Aceite** — Repetir A03, resolver todos os IDs, testar Home, End, setas, Enter, Space, aba removida e ActiveIndexChanged uma vez por ativação.

## A04 · P2 · Semântica e idioma · avaliação somente leitura

**Omni.Blazor** · confiança alta · [análise 09](09-acessibilidade.md)

`Components/Inputs/OmniRating.razor:15–24, 121`

ReadOnly troca slider por img e conserva aria-valuemin/max/now. O mesmo formatador invariante produz o número do texto falado. A API mistura valor de máquina e nome humano. Integradores precisam sobrescrever rótulos e a pronúncia pode ficar ambígua.

**Correção proposta** — Condicionar valores ao slider e formatar o nome com a cultura do componente. Conservar substituição AriaLabel. Uma string fixa perderia localização.

**Esforço e risco** — P · baixo · muda anúncio e DOM. Sem dependência bloqueante.

**Aceite** — Axe sem aria-allowed-attr, imagem nomeada em pt-BR com 4,5 e slider com aria-valuenow 4.5. Verificar estado desabilitado.

## A05 · P2 · Acessibilidade · progresso sem nome

**Omni.Blazor** · confiança alta · [análise 09](09-acessibilidade.md)

`Components/Display/OmniProgressCircular.razor:20–24,75 e Forneria.Demo.Pages/Pages/Showcase/Display/ProgressCircularPage.razor:39–45`

AriaLabel é opcional e o exemplo copiável o omite. A rota dispara aria-progressbar-name. O padrão propaga indicadores indistinguíveis para aplicações. Usuário ouve o percentual sem contexto da operação.

**Correção proposta** — Nomear cada exemplo conforme a operação e documentar aria-labelledby. Avaliar fallback localizado apenas se não houver nome externo. Tornar parâmetro obrigatório já quebraria fontes.

**Esforço e risco** — P · baixo · documentação e anúncio. Sem dependência bloqueante.

**Aceite** — Checar nome computado de cada indicador determinado e indeterminado. Garantir que o exemplo copiado também passe isoladamente.

## A06 · P2 · DX · descrições omitidas em base genérica

**Omni.Blazor** · confiança alta · [análise 08](08-developer-experience.md)

`tools/Omni.Blazor.ManifestGen/Generator.cs:176–183, ManifestBuilder.cs:91 e Components/Inputs/OmniTextBox.razor:1–5`

O primeiro sinal < em diretiva genérica precede o comentário. O extrator retorna null. Há 24 componentes sem summary, todos com esse sinal antes do comentário. Busca e documentação perdem contexto. Quem escolhe componentes recebe informação incompleta e pode omitir opções importantes da interface.

**Correção proposta** — Ignorar diretivas Razor antes de procurar markup e preservar precedência do XML. Mover comentários manualmente manteria o defeito para novos tipos.

**Esforço e risco** — P · baixo · altera manifesto, llms e busca MCP. Sem dependência bloqueante.

**Aceite** — Testar base genérica e comentário posterior ao HTML. Regenerar em duas passagens, verificar 216 descrições ou exceções justificadas e busca MCP.

## A08 · P2 · Teclado · rolagem da referência de API

**Forneria.Demo.Pages** · confiança média · alerta reproduzido, barreira manual pendente · [análise 09](09-acessibilidade.md)

`src/Forneria.Demo/Forneria.Demo.Pages/Pages/Showcase/ShowcaseApiTable.razor:16`

O wrapper rolável não explicita foco. Na primeira rodada foi primeiro alvo em 113 casos. A disponibilidade de foco nativo depende do motor. Em largura estreita pode ser difícil consultar as colunas finais pelo teclado. O problema se multiplica por todas as páginas que reutilizam a tabela.

**Correção proposta** — Dar nome e foco à região quando houver overflow sem outra forma de alcance. Uma alternativa é reorganizar metadados em lista no modo estreito.

**Esforço e risco** — P · baixo · nova parada de foco se necessária. Sem dependência bloqueante.

**Aceite** — Em três motores alcançar a última célula sem mouse e sair sem armadilha. Não criar parada extra quando tudo cabe.

## A09 · P2 · Localização · fuso implícito

**Omni.Blazor** · confiança média · uso confirmado, divergência depende de implantação · [análise 12](12-integracao-e-coerencia.md)

`Components/Data/Chat/ChatModels.cs:12, Components/Data/Chat/OmniChat.razor:319 e Components/Data/Gantt/OmniGantt.razor:639`

Criação de mensagem e indicador de hoje usam DateTime.Now. A origem é o processo que executa o componente. Um host remoto pode agrupar mensagens no dia errado ou deslocar o marcador para a equipe. O consumidor precisa conhecer a zona do servidor.

**Correção proposta** — Documentar zona padrão, permitir fuso explícito, usar instante UTC com conversão na apresentação e preservar datas civis. Troca direta do tipo público exige migração.

**Esforço e risco** — M · alto · manter assinatura DateTime e comportamento legado por padrão. Sem dependência bloqueante.

**Aceite** — Fixar instante próximo à meia-noite, executar em dois fusos e comparar Server/WASM, separadores de dia e horário de verão.

## A10 · P2 · Interop · inscrição de mídia obsoleta

**Omni.Blazor** · confiança alta no fluxo estático · sem reprodução de desconexão · [análise 05](05-blazor.md)

`Components/Layout/OmniMediaQuery.cs:97,124–175 e wwwroot/js/modules/omni-responsive.js:87–113`

Consulta nula não entra no ramo de atualização. A consulta é memorizada antes do await, e catch cobre também callback do consumidor. Listener anterior pode alterar layout após remoção da consulta. Falha transitória pode impedir retry e deixar erros do host invisíveis.

**Correção proposta** — Modelar desligado, conectando e ativo. Desinscrever na transição nula, versionar conclusões e limitar captura a indisponibilidade prevista. Evitar repetição infinita em render.

**Esforço e risco** — M · médio · exceções antes ocultas podem chegar ao ErrorBoundary. Sem dependência bloqueante.

**Aceite** — Usar módulo controlado com A → null, A → B e descarte antes da resposta. Contar inscrições e falhas de callback. Cobrir as 42 linhas hoje sem execução dirigida.

## A11 · P2 · Persistência · falha convertida em sucesso

**Omni.Blazor** · confiança alta · [análise 12](12-integracao-e-coerencia.md)

`Services/DataGridStateStorageService.cs:38–74 e wwwroot/js/modules/omni-core.js:48–53`

O módulo engole erros. A sonda de cota e remoção retorna undefined sem rejeição. O serviço usa InvokeVoidAsync e retorna true. Aplicações que verificam o bool recebem falso sucesso. Preferências podem se perder ou permanecer após tentativa de limpeza.

**Correção proposta** — Introduzir operação interna que devolva bool, sem mudar silenciosamente o contrato de outros consumidores do módulo. Propagar exceção tipada é alternativa se todos os chamadores tratarem.

**Esforço e risco** — P · médio · corrige resultado observável sem mudar assinatura. Coordenar com A12 para cobrir remoção.

**Aceite** — Induzir indisponibilidade em fixture, esperar false em salvar e remover e true em sucesso. Revalidar tema, histórico e tour.

## A15 · P2 · Medição · chaves repetidas na árvore

**Omni.Blazor.Benchmarks** · confiança alta · [análise 11](11-desempenho.md)

`benchmarks/Omni.Blazor.Benchmarks/DataGridHierarchyBenchmarks.cs:33–41,55`

Raízes usam r, filho usa 100r+c+1. A raiz 1 e o primeiro filho da raiz 0 têm ID 1. O seletor usa Id. Uma distribuição ambígua pode enviesar decisões sobre expansão e cache. Nenhuma falha de usuário final provada.

**Correção proposta** — Gerar chaves disjuntas, validar cardinalidade e separar cenário proposital de colisões. Aumentar repetições não remove esse viés.

**Esforço e risco** — P · baixo · redefine baseline de desempenho. Sem dependência bloqueante.

**Aceite** — Verificar IDs distintos e contagem de linhas expandidas para 100 e 1.000 antes de rodar novamente. Manter valores antigos rotulados.

## A14 · P3 · Documentação · unidade de contagem

**Forneria.Demo.Pages** · confiança alta · [análise 08](08-developer-experience.md)

`src/Forneria.Demo/Forneria.Demo.Pages/Layout/ShowcaseLayout.razor:35 e README.md:166`

A interface usa ShowcaseCatalog.All.Count e mostra 150 componentes. O catálogo gerado contém 216. Páginas agrupadas parecem componentes ausentes. Desenvolvedores e usuários da demo recebem números incompatíveis.

**Correção proposta** — Rotular como exemplos ou entradas de navegação. Para número de componentes usar o manifesto, evitando literal repetido.

**Esforço e risco** — P · baixo · texto localizado. Sem dependência bloqueante.

**Aceite** — Verificar captura desktop, idioma e página que reúne mais de um componente. Não exigir igualdade entre contagens de conceitos diferentes.

## A16 · P3 · Engenharia · formatação divergente

**Solução** · confiança alta · [análise 04](04-qualidade-de-codigo.md)

`Components/Overlay/OmniDialogHost.razor.cs:197,199 e demais posições em evidencias/formato.txt`

dotnet format reportou 21 diagnósticos de espaços e quatro de ordenação de imports. Diffs acumulam ruído para revisão. Sem efeito funcional observado para o usuário.

**Correção proposta** — Corrigir somente arquivos indicados em commit isolado e ativar verificação incremental. Evitar formatação geral junto de mudança funcional.

**Esforço e risco** — P · baixo · sem mudança de contrato. Sem dependência bloqueante.

**Aceite** — Executar format --verify-no-changes na solução e comprovar ausência de novos diagnósticos nos arquivos tocados.

## A17 · P4 · Contratos · comparação de pacote

**Solução** · confiança média · evolução · [análise 14](14-dependencias-e-distribuicao.md)

`Directory.Build.props:9–16,42,67 e .github/workflows/ci.yml:58–86,175–177`

Há cobertura, validações de manifesto e smoke. Falta evidência de comparação binária com versão anterior neste levantamento. Consumidor pode descobrir incompatibilidade apenas ao atualizar. A superfície extensa torna revisão manual cara.

**Correção proposta** — Testar pacote anterior em fixture, comparar APIs públicas e diff semântico por parâmetro. Alternativa inicial é relatório informativo antes de bloquear release.

**Esforço e risco** — G · médio · custo de CI, sem alteração de runtime. Usar manifesto corrigido em A06 como referência de documentação.

**Aceite** — Remover um parâmetro apenas na fixture e provar detecção. Verificar também alteração de default, token e evento.
