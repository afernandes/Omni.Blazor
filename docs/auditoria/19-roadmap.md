# 19 · Roadmap incremental

[DataGrid remoto com HTTP, teclado e linhas estruturais](grade-http-acessibilidade.md)

[Rolagem remota contínua do OmniDataGrid](grade-janelas-remotas.md)

[Validação dos editores, janelas remotas e circuitos simultâneos](validacao-janelas-circuitos.md)

[Carga gerenciada, concorrência e recuperação](carga-gerenciada.md)

[Memória, painéis flutuantes e reconexão](memoria-paineis-reconexao.md)

[Latência, edição virtualizada, zoom e ciclos de CRUD](latencia-e-ciclos.md)

[Isolamento de memória, agregações e latência em Server e WebAssembly](desempenho-e-sobreposicoes.md)

[Auditoria de circuitos, janelas remotas, memória e matriz de regressão](circuitos-e-janelas.md)

**Retomada da biblioteca a partir do [lote 124](124-paleta.md)**

1. Priorizar falhas que possam executar ações indevidas ou sobrescrever dados. A primeira correção cobre a paleta de comandos. O [lote 125](125-datagrid.md) cobre troca de fonte, filtros, paginação, recuperação de erro e descarte no DataGrid.
2. O [lote 126](126-formularios.md) cobre validações concorrentes, troca de modelo e duplicidade de envio. O [lote 127](127-seletores.md) cobre resultados obsoletos, troca de origem e seleção em controles bloqueados. O [lote 128](128-ciclo-de-vida.md) cobre descarte de assinaturas de viewport, referências JavaScript, callbacks tardios e cancelamento de notificações.
3. O [lote 129](129-desempenho.md) compara alocações e renderizações na grade, no seletor e nas mensagens de validação. O [lote 130](130-latencia-memoria.md) mede a latência em navegador e a memória após 1.500 ciclos no mesmo circuito. O [lote 131](131-rolagem-reconexao.md) cobre falhas de entrega da posição da grade, circuitos concorrentes, reconexão e o p95 da validação com atraso simulado. O [lote 132](132-resiliencia.md) cobre timeouts, reconciliação de gravações, recuperação após expiração, rolagem sob carga e três circuitos de uma hora por versão. Repetir a comparação de heap em processos sequenciais, estender a duração por circuito e validar com um serviço real. Manter a homologação assistiva humana em aberto.
4. Os [lotes 133 a 139](133-139-temas.md) separam as preferências de aparência, compartilham o contrato de exportação e introduzem as famílias Oceano e Âmbar. Os [lotes 140 a 144](140-144-estudio.md) entregam editor, prévias responsivas, Grafite, Farol, Jade, galeria e homologação automatizada. O [Layout Builder](layout-builder-atlas.md) herda a família escolhida no Theme Studio, inclusive Metronic 9.6. Os [lotes 145 a 157](145-157-composicao.md) integram onze estruturas, o catálogo e a exportação de aplicativos. Priorizar validação assistiva manual, navegação entre telas com estado persistente e conectores reais em ambiente de teste. O [ensaio HTTP local](transporte-http.md) cobre perda de resposta, conflito entre abas, repetição de pedido e validação assíncrona cancelável. O ensaio usa SQLite com novas conexões por operação. A [medição de sessões e descarte](sessoes-isoladas.md) cobre processos isolados e mudanças de rota. A [auditoria de resiliência](resiliencia-multiusuario.md) cobre reinício de processo, concorrência e isolamento no host sintético, descarte, temas personalizados e uma sessão contínua de duas horas. A [auditoria de recursos do navegador](recursos-navegador.md) inclui interrupção de processo antes e depois do commit, reconexão e estados acessíveis dos seletores. A [auditoria de interações](interacoes-assincronas.md) amplia a medição para 500 ciclos e cobre operações canceladas, troca de regras, painéis e navegação por teclado. Permanecem em aberto a integração com serviços e identidades externos, interrupções dentro do próprio commit e a homologação assistiva humana.

Os próximos cenários são alvos de investigação. Registrar defeitos apenas quando reproduzidos. A ampliação do Playground fica pausada, com o lote 123 preservado em branch separada.

**Lote 1 integrado pelo [PR #110](https://github.com/afernandes/Omni.Blazor/pull/110).** A01, A12, A11, A02, A07 e A13 têm testes de regressão no repositório. Consulte o [resultado do lote 1](25-resultado-lote-1.md) para cobertura e limites das etapas 1 a 4. A homologação assistiva e de implantação continua aberta.

**Critério de aceite para cada correção** — anexar um teste automatizado que reproduza o defeito na base anterior e passe após a mudança. Registrar comando, resultado e limites por ID. Quando houver alteração visual, incluir comparação nos dois temas. Uma execução sem o ambiente necessário não conta como aprovação.

**Lote 2 implementado localmente.** A03, A04, A05 e A08 cobrem teclado, semântica e exemplos da etapa 5. Consulte os [testes e evidências](27-resultado-lote-2.md).

**Lotes 3 a 6 implementados localmente.** A10 e A09 cobrem ciclo de vida e datas. A06, A14 e A16 cobrem catálogo, rótulos e formatação. A15 valida a massa antes de medir. A17 compara o pacote e o catálogo com a referência estável. A etapa 7 foi revisada com os testes de vínculo, persistência e assinatura. Consulte os [resultados](30-resultado-lotes-3-a-6.md) e o [guia de compatibilidade](29-contratos-e-migracao.md).

**Acompanhamento após integração.** Executar a matriz remota de CI e inspecionar o relatório por versão, testar leitores de tela e dispositivos físicos, repetir as medições em agente dedicado e verificar a configuração do ambiente de publicação. Nenhum desses ambientes externos foi homologado pela execução local.

O [backlog](18-backlog-de-melhorias.md) preserva o diagnóstico original. A tabela mantém a sequência planejada, as dependências e os critérios de revisão.

Etapa e objetivo | IDs e dependência | Benefício e aceite | Esforço, risco e impacto
---|---|---|---
1. Preparar testes de caracterização | A01, A11 e A12. Sem pré-requisito | Reproduzir falhas no commit original com as sondas, anexar JSON e nome observado, congelar contrato de eventos | P. Risco baixo, só infraestrutura de teste.
2. Isolar a escrita na demo | A13. Independente | Perfil público sem gravação e teste de limites em fixture privada | M. Risco médio de afetar amostra de upload. Comunicar diferença entre perfis.
3. Reparar estado e formular contratos de storage | A01, A11, A12 após 1 | Validar troca de expressão e chave, inversão de callbacks, reset e armazenamento indisponível. Testar recarga em Server e WASM | M por correção. Risco alto para formulários dinâmicos. Preservar assinaturas e publicar nota de comportamento.
4. Remover barreiras mais graves | A02, A07. Capturas antes de alterar DOM ou tokens | Posição anunciada, controles irmãos, contraste ≥4,5 em ambas as paletas. Validar axe e inspeção humana | M. Risco médio para CSS de consumidores. Apresentar diff visual.
5. Completar teclado e exemplos | A03, A04, A05, A08 após fixtures de acessibilidade | Passar roteiro de abas, rating e progresso. Verificar acesso à última coluna e retorno de foco nos três motores | M. Ordem de foco mudou. Fornecer roteiro de migração para automações.
6. Estabilizar interop e datas | A10, A09 após testes de ciclo de vida e definição de zona | Contar listeners, simular descarte e falha, validar duas zonas e mudança de dia | M. Risco alto se defaults de data mudarem. Adotar opção explícita primeiro.
7. Consolidar organização interna | A01, A10 e A12 após 3 e 6 | Isolar coordenação apenas onde os testes a delimitarem. Comparar comportamento e API antes e depois | M. Risco de alterar sequência de callbacks. Reverter extração se não simplificar manutenção.
8. Corrigir descoberta e manutenção | A06, A14, A16. Independente das mudanças de runtime | Regeneração sem diff posterior, nomes de contagem corretos, format limpo | P por item. Baixo risco. Atualizar documentação, ferramentas e catálogo juntos.
9. Estabelecer orçamento confiável | A15 antes de otimizações | Validar IDs, contagem e novo baseline em agente dedicado. Comparar alocação com trabalho equivalente e medir UI separadamente | M. Risco de invalidar série histórica. Não alterar API por microbenchmark.
10. Proteger releases | A17 após 8 e com baseline estável | Comparar versões, validar consumidor anterior, falha induzida na fixture e release candidata com smokes | G. Risco de falso positivo. Relatório informativo antes de bloquear tag.

**Implantação** — Antes de expor a demo, validar a configuração de A13 no destino.

Cada PR deve ter uma causa principal e rollback por reversão da mudança, sem apagar preferências existentes. Não alterar o formato persistido em A12. Se uma migração futura for inevitável, versionar o leitor e testar downgrade. Na consolidação visual, manter aliases até a retirada anunciada. Para A17, guardar resultados por tag e permitir exceção documentada com responsável, motivo e prazo.
