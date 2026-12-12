# 01 · Resumo executivo

**Recomendação de produto** — manter a arquitetura e tratar primeiro persistência, identidade de campos e acessibilidade das interações centrais. Se houver implantação pública do host Server de demonstração, desabilitar a escrita de arquivos até definir controles de armazenamento. Não há evidência de que aplicações que apenas referenciam a biblioteca exponham essa rota.

A maturidade estimada é **7,10/10**, com desempenho mais consistente em arquitetura, DX, testabilidade, distribuição e governança. Acessibilidade recebeu 5 e robustez 6. A [avaliação](21-maturidade.md) separa critérios e limitações. O [backlog](18-backlog-de-melhorias.md) reúne 17 itens, cinco de prioridade alta. Não houve P0 demonstrado.

## Por que agir agora

Prioridade alta | Evidência | Decisão
---|---|---
A12 · DataGrid | O estado visível terminou com a segunda busca. Ao atrasar o primeiro callback, a última gravação enviou a primeira busca | Reservar ordem antes do callback e coordenar reset. Corrigir junto do contrato de erro A11.
A01 · Formulários | Ao retirar a expressão de OmniColorPicker, o nome permaneceu Brand | Invalidar identidade e registro do campo anterior. Exercitar validação e desmontagem.
A02 · Divisor | O axe identificou 15 separadores focáveis sem valor em uma página. Há ações aninhadas | Expor posição e separar comandos.
A07 · Menu | Texto de status de 11 px com contraste 3,0 para requisito de 4,5 | Corrigir o par de cores sem alterar a identidade geral.
A13 · Demonstração | Código do host grava uploads em diretório servido. O risco depende do perfil implantado | Isolar ou impedir persistência pública antes de disponibilizar o exemplo.

## O que já funciona

- O manifesto regenerado confirma 216 componentes. A camada de IA é opcional, o tema é centralizado e os serviços de navegador são segmentados.
- O build Release passou. A suíte principal registrou 2.762 aprovações, uma omissão e zero falhas. As duas reproduções novas falharam como esperado contra o comportamento desejado, em execução separada. A cobertura do núcleo foi 81,90%.
- As execuções filtradas em Server e WASM no Chromium e a amostra em Firefox e WebKit passaram. Os seis pacotes foram consumidos pelo smoke local e dois executáveis Native AOT passaram em Windows x64.

A varredura de 150 rotas em quatro combinações de tema e largura produziu 600 observações. O layout compartilhado explica parte da recorrência dos alertas. Não atribuir todos os alertas de uma página aos componentes nela demonstrados. [Evidências e limites](22-evidencias-e-cobertura.md).

O primeiro marco deve mostrar que a tela e a última gravação concordam mesmo sob reentrância, que os formulários abandonam o vínculo anterior e que ações essenciais têm nome, valor e foco verificáveis. Ampliar a API ou reorganizar grandes arquivos antes disso aumentaria o custo de separar regressões.
