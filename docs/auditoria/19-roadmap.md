# 19 · Roadmap incremental

**Lote 1 implementado localmente em 11/12/2026.** A01, A12, A11, A02, A07 e A13 têm testes de regressão no repositório. Consulte o [resultado do lote 1](25-resultado-lote-1.md) para cobertura e limites das etapas 1 a 4. A homologação assistiva e de implantação continua aberta.

**Critério de aceite para cada correção** — anexar um teste automatizado que reproduza o defeito na base anterior e passe após a mudança. Registrar comando, resultado e limites por ID. Quando houver alteração visual, incluir comparação nos dois temas. Uma execução sem o ambiente necessário não conta como aprovação.

**Próximas etapas** — A03, A04, A05 e A08 em teclado e exemplos, A10 e A09 em interop e datas, A06, A14 e A16 em manutenção, A15 em desempenho e A17 em releases. A etapa 7 permanece uma avaliação de arquitetura.

O [backlog](18-backlog-de-melhorias.md) contém os critérios por ocorrência. As etapas abaixo definem como liberar grupos de alterações. Estimativas são relativas e incluem testes. Duas frentes podem começar juntas, proteção da demo e regressões de estado. Nenhuma etapa pressupõe reescrita.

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

**Ganhos rápidos** — A05, A06, A14, A15 e A16 podem ser PRs pequenos. Antes de expor a demo, validar a configuração de A13 no destino.

Cada PR deve ter uma causa principal e rollback por reversão da mudança, sem apagar preferências existentes. Não alterar o formato persistido em A12. Se uma migração futura for inevitável, versionar o leitor e testar downgrade. Na consolidação visual, manter aliases até a retirada anunciada. Para A17, guardar resultados por tag e permitir exceção documentada com responsável, motivo e prazo.
