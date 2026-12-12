# 25 · Resultado do lote 1

11/12/2026 · Alterações locais sobre 3a9499b · .NET 10 · Windows. O [plano aprovado](24-plano-implementacao-lote-1.md) cobre seis achados. Os outros onze continuam no [roadmap](19-roadmap.md). Sem publicação.

## Correções e testes de regressão

ID | Comportamento corrigido | Testes que protegem o contrato
---|---|---
A01 | Ao retirar ou substituir a expressão, o campo deixa de usar o vínculo antigo. A validação pendente perde validade. Trocar o nome ou descartar o componente preserva o registro de outro campo que reutilizou o nome. | FormBindingTests com troca de expressão, mensagens próprias e externas, validação tardia e colisão de nomes.
A12 | O grid reserva a ordem antes do callback do consumidor. Reset e gravação usam a mesma exclusão. Troca de chave e descarte invalidam pendências. O formato salvo permanece igual. | DataGridPersistenceOrderTests com conclusão invertida e gravação em curso. AuditRemediationBrowserTests com recarga e reset.
A11 | Gravar e remover no adaptador tipado devolvem falso se o armazenamento recusar a operação. Cancelamento prévio é propagado. | DataGridStateStorageServiceTests e módulo JavaScript real com operações permitidas e bloqueadas em AuditRemediationBrowserTests.
A02 | O separador tem nome, painel associado, posição e limites. Os botões de recolher e expandir são irmãos do alvo de interação. Seletores que esperavam o papel na própria barra devem buscar .omni-splitter-target dentro de .omni-splitter-bar. | OmniSplitterTests nos dois eixos. Teclado, arraste e regras axe de atributos obrigatórios e controles aninhados em AuditRemediationBrowserTests.
A07 | O contador de sucesso usa dois tokens específicos, preservando a cor global. O contraste calculado com as cores renderizadas é 6,40∶1 no claro e 9,11∶1 no escuro. | AuditRemediationBrowserTests com axe no contador em repouso, hover, seleção por classe e menu flutuante.
A13 | Upload real desabilitado por padrão e indisponível em produção e WASM. A opção local usa lotes temporários em memória. | DemoUploadHostTests com hosts Production e Development, cabeçalho ausente, PDF sintético, download, lote misto inválido e excesso individual e agregado. AuditRemediationBrowserTests verifica as duas páginas no perfil padrão.

Na base anterior, as regressões reproduziram vínculo antigo, persistência fora de ordem, falha de storage mascarada, atributos ausentes no divisor, contraste insuficiente no claro e oferta de upload sem habilitação. Os testes de descarte também protegem comportamento que já funcionava.

## Comparação visual

Componente | Claro | Escuro
---|---|---
Contador | [Antes](evidencias/lote1/antes-citation-light.png) · [Depois](evidencias/lote1/depois-citation-light.png) | [Antes](evidencias/lote1/antes-citation-dark.png) · [Depois](evidencias/lote1/depois-citation-dark.png)
Divisor | [Antes](evidencias/lote1/antes-splitter-light.png) · [Depois](evidencias/lote1/depois-splitter-light.png) | [Antes](evidencias/lote1/antes-splitter-dark.png) · [Depois](evidencias/lote1/depois-splitter-dark.png)

## Uso local do upload

No Server em Development, definir `DemoUploads__Enabled=true` e acessar via loopback. Não expor esse perfil por proxy. São aceitos até cinco arquivos por lote, com soma máxima de 10 MiB. A verificação de PNG, JPEG e PDF usa extensão e assinatura inicial. O cache tem orçamento de 32 MiB e expiração de dez minutos. Reiniciar o processo elimina os lotes. Arquivos antigos em wwwroot/uploads ficam fora do conteúdo estático da demo e permanecem no disco. Conferir separadamente arquivos de implantações anteriores e servidores externos de conteúdo estático.

## Verificação local

O executável do MCP estava em uso no checkout principal. A solução foi compilada em cópia local isolada da mesma base com as alterações de código e testes, sem copiar uploads anteriores. O processo original permaneceu aberto.

```powershell
dotnet build -c Release
dotnet test -c Release --no-build --filter "FullyQualifiedName!~PublishedRouteSweepBrowserTests"
```

- Build Release com zero erros e 12 avisos de metadados Git e Source Link da cópia local.
- 2.781 aprovados, zero falhas e um ignorado. Foram 2.584 na biblioteca, 33 no MCP, 60 no gerador, 40 em localização e 64 no navegador. O caso ignorado exige o artefato preparado do GitHub Pages. A varredura PublishedRouteSweepBrowserTests ficou fora do filtro.
- Em execuções dirigidas, os seis casos de AuditRemediationBrowserTests passaram em Chromium com Server e WASM e em Firefox e WebKit com Server. Os resultados adicionais não foram somados à suíte. Após corrigir o tratamento de erros HTTP das rotas de upload, a execução final Server passou inclusive na navegação para a página 404 e nos exemplos Fluent Schema.
- Verificações de templates, segurança assíncrona, tokens e literais de localização passaram. Regeneração do catálogo e de recursos com alteração de apenas dois tokens no llms-full.txt.

A cobertura é local. Continuam pendentes leitor de tela, dispositivos físicos, implantação e verificação da expiração pelo tempo real de dez minutos. A validação dos arquivos sintéticos ocorreu via HTTP. Os testes de interface verificaram o perfil desabilitado.

## Complemento de 12/12/2026

A expiração em tempo real de A13 foi confirmada em servidor isolado. A revisão de teclado de A02 também preserva o foco após alternar cada painel. Consulte a [validação complementar](30-resultado-lotes-3-a-6.md).
