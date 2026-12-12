# 13 · Testes e prevenção de regressões

## Base observada

A suíte padrão passou com 2.762 aprovações e uma omissão. A execução de cobertura em separado passou nas quatro suítes. O [gate agregado por assembly](evidencias/gate.txt) ficou acima de 80% nas sete verificações. O pacote de PO tem apenas sete linhas instrumentadas no relatório agregado, o que limita interpretações sobre formatos reais.

[Contagem por componente](evidencias/cobertura.csv) usa união de arquivo e número de linha do Cobertura entre as quatro execuções, normalizando o prefixo src e usando o maior número de hits por linha. Inclui Razor e parcial homônimo. Outros parciais, herança e JS ficam fora. OmniMediaQuery teve 0/42, OmniPanelMenuSection 0/3 e OmniOverlayHosts 0/0. Neste último não há denominador. OmniTabs atingiu 26/28 mesmo com A03. OmniSplitter atingiu 59/239. Priorizar comportamento antes de aumentar a meta percentual.

## Casos mínimos

ID | Nível e nome proposto | Oráculo
---|---|---
A01 | bUnit · Render_ExpressionRemoved_ClearsResolvedName | Identidade e mensagens antigas removidas. [Reprodução](evidencias/experimentos.md).
A02 | Playwright · Resize_KeyPressed_ExposesCurrentPosition | Nome, valor e posição concordam em ambas as orientações.
A03 | Playwright · Navigate_ArrowRight_MovesTabFocus | Um tab stop, relações resolvidas e foco visível.
A04–05 | axe · Render_ReadOnly_ExposesNamedGraphic | Sem valores de slider na imagem, nomes dos indicadores contextualizados.
A06 | ManifestGen · LeadComment_GenericBase_PreservesSummary | Resumo preservado, sem capturar comentário posterior ao HTML.
A10 | módulo controlado · Render_QueryRemoved_UnsubscribesOnce | Zero listeners após retirada, nova tentativa após falha e descarte durante import.
A11 | JS + integração · SaveAsync_StorageUnavailable_ReturnsFalse | O erro chega ao bool sem interromper a edição.
A12 | bUnit · ApplyViewStateAsync_EarlierCallbackFinishesLast_PersistsLatestIntent | Conteúdo atual igual ao último JSON. Ver [sonda](evidencias/experimentos.md).
A13 | host · Upload_PublicDemo_RejectsPersistence | Fixture isolada, zero arquivos acessíveis ao final.

Usar TaskCompletionSource e sinais explícitos para reentrância. No browser, aguardar estado de aplicação em vez de apenas intervalos. A varredura existente usa uma espera de 900 ms em PublishedRouteSweepBrowserTests.cs 56. Manter uma janela de observação para exceções tardias e registrar a condição de prontidão do exemplo.

O [plano individual](evidencias/interacoes.csv) complementa esses casos. Acrescentar captura com fontes carregadas, idioma fixo e animações estabilizadas. Comparar por componente, tema e viewport, mantendo uma tolerância calibrada com repetições idênticas. Exigir revisão humana de alteração intencional. A11 mostra por que simular somente o retorno da camada C# deixa lacuna na integração com JS.
