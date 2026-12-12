# 15 · Documentação e governança

O repositório tem [README](../../README.md), [guia de contribuição](../../CONTRIBUTING.md), [política de segurança](../../SECURITY.md), [suporte](../../SUPPORT.md), [licença](../../LICENSE), [changelog](../../CHANGELOG.md), [guia de migração](../migracao-auditoria-2026-09-09.md), [localização](../localization.md) e [qualidade](../engineering-quality.md). As notas históricas têm valor como memória de decisões. O [roadmap](../../ROADMAP.md) datado de setembro ainda descreve o sanitizador como regex nas linhas 98 e 341. Hoje HtmlSanitizer usa parser. Marcar a decisão histórica como superada na próxima revisão.

O README declara Server, WASM e “Blazor United / hybrid”. Separar explicitamente render modes da Web App e WebView nativa, registrando plataforma, versão, recursos dependentes de DOM e última execução. Não há host MAUI entre os 22 projetos. Publicar exemplos de limitação de SSR estático e dependências de interatividade.

## Entrega contínua

[CI](../../.github/workflows/ci.yml) inclui verificação NuGet, cobertura, guards de templates, async, localização e tokens, comparação dos artefatos do manifesto, pack e consumidores, AOT e matriz de navegadores. A matriz de Chromium exclui o sweep de publicação. Firefox e WebKit exercitam AuditEvolutionBrowserTests. O [workflow de release](../../.github/workflows/release.yml) usa tags, testes dos binários e publicação com OIDC. Preservar versões de ações fixadas e permissões por job. Reconhecer que executar comandos equivalentes localmente não comprova o estado remoto.

## Contrato preventivo

Frequência | Verificação | Política
---|---|---
PR | Build, suíte atual, regras de formatação dos arquivos tocados, paridade de catálogo e resumo de novo símbolo | Bloquear nova dívida. A06 demonstra que diff de arquivos gerados sozinho é insuficiente.
PR de UI | Teclado por tipo, axe em fixture sem shell e captura nos dois temas | Bloquear regressão confirmada. Resultados inconclusivos recebem responsável e revisão.
PR de estado | Inversão de callbacks, cancelamento, troca de parâmetros e descarte | Reproduzir antes de corrigir. Não depender de sorte na ordem de tarefas.
Semanal | Varredura de rotas, dependências e orçamento de alocação em agente fixo | Agrupar causas por seletor e acompanhar desvio repetido.
Tag | API binária, instalação limpa, estáticos, símbolos, AOT e WASM publicado | Guardar artefatos, hash e evidências do consumidor. Exigir nota de migração de mudança comportamental.

[AGENTS.md](../../AGENTS.md) cobre composição, DI, descarte, teste e manifesto. A instrução do Copilot remete a esse arquivo, o que reduz divergência. Acrescentar exemplos de binding removido, contrato de sucesso do módulo, nomes acessíveis, matriz por host e diretriz de separação de novos arquivos. Explicitar que parameters é o vetor real do JSON e kind separa evento e slot. Aplicar o [contrato mínimo](17-padroes-e-convencoes.md) também a agentes. Priorizar teste de arquitetura sobre analyzer próprio até haver repetição mensurável.
