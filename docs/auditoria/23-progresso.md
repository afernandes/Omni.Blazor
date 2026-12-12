# 23 · Registro persistente de progresso

Em 11/12/2026 o conjunto documental foi consolidado no commit de referência 3a9499b, sem mudanças de produto. As fases têm profundidades diferentes.

Fase | Estado | Evidência de conclusão ou limite
---|---|---
1. Descoberta | Inventário e baseline executados | [22 projetos, 1.384 arquivos](02-inventario.md), manifesto regenerado, build e testes.
2. Revisão individual | 216/216 em triagem de contrato, fonte e referências. Revisão manual seletiva | [Matriz](20-matriz-de-componentes.md) com 132 B, 74 R e 10 D. Serviços e infraestrutura em [CSV](evidencias/servicos.csv). B não é aprovação funcional. D localiza caso ou risco analisado.
3. Revisão transversal | Fluxos e contratos mapeados | [Matriz de integração](12-integracao-e-coerencia.md), temas, DX, segurança, dependências e release.
4. Execução prática | Parcial com resultados reproduzíveis | [Evidências](22-evidencias-e-cobertura.md). Rotas, teclado, pacotes, cobertura, AOT e benchmark. Ressalvas abaixo.
5. Consolidação | 17 itens priorizados | [Ocorrências](18-backlog-de-melhorias.md) agruparam causas repetidas. Alertas sem atribuição permanecem em triagem.
6. Evolução | Proposta pronta para decisão | [Arquitetura](16-arquitetura-proposta.md), [padrões](17-padroes-e-convencoes.md) e [roadmap](19-roadmap.md). Implementação não iniciada.

## Trabalho remanescente e como retomar

Área | Por que não há conclusão integral | Próximo ensaio e resultado necessário
---|---|---
Componentes e serviços | Referências lexicais não garantem comportamento. Algumas rotas agrupam dezenas de exemplos ou exigem ação | Partir das 74 linhas R e das regras em rotas.csv. Isolar cada seletor em host mínimo, incluir estados aberto, inválido, vazio, hover, foco, loading, readonly e disabled quando aplicáveis. Registrar origem entre componente, demo e shell.
Acessibilidade | axe retornou verificações incompletas. Leitor de tela, touch e caneta reais não foram utilizados | Executar [roteiro assistivo](09-acessibilidade.md) com versões, fala observada e captura. Testar zoom, RTL e teclado virtual em dispositivo.
Infraestrutura | Smoke local não reproduz deploy Linux, site preparado, reconexão real, tráfego ou políticas de CSP de cliente | Repetir workflows de CI e Pages sem publicar, apontar OMNI_BROWSER_STATIC_ROOT para saída preparada e executar sweep e caso omitido. Simular queda de circuito durante modal e consulta.
Desempenho | Timeout inicial e chaves repetidas tornam inadequada uma meta baseada no ensaio atual | Corrigir massa A15 após aprovação, repetir em agente limpo, medir percentis e memória retida conforme [11](11-desempenho.md).
Compatibilidade e distribuição | Origem Git do clone local não permite validar Source Link remoto. Ausência de consumidor histórico e host MAUI nesta solução | Construir com origem oficial, depurar PDB, comparar versão estável via ApiCompat e executar smoke WebView em cada plataforma declarada.
Aplicações e segurança | FoodService e Templates passaram pelo build. Sem roteiro comercial, servidor de produção, integração externa ou teste de abuso | Exercitar navegação, venda sintética e edição nos hosts de exemplo. Verificar configuração do upload e política de autorização em ambiente isolado. Não usar dados reais.

Atualizar por item com commit, ambiente, comando, resultado e link de evidência. Registrar separadamente reproduzido, corrigido e homologado. Nenhum item foi marcado como corrigido nesta etapa.

## Implementação após aprovação do plano

Em 11/12/2026, A01, A12, A11, A02, A07 e A13 receberam correções e testes de regressão locais sobre 3a9499b. O [resultado do lote 1](25-resultado-lote-1.md) separa as verificações executadas das pendências de homologação. Os demais itens seguem no [roadmap](19-roadmap.md).
