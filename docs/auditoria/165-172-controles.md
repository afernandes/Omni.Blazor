# Lotes 165 a 172 — controles Omni nas demonstrações

## Resultado

O inventário passou de 203 declarações após o [lote 164](164-pdv.md) para 48. Foram retiradas 155 ocorrências. A contagem considera declarações no Razor, inclusive as que se repetem em listas quando a página é renderizada.

O [teste de composição](../../test/Omni.Blazor.ManifestGen.Tests/NativeControlTests.cs) compara os arquivos com o [inventário de exceções](../../test/Omni.Blazor.ManifestGen.Tests/native-controls.tsv). Das 48 entradas, 42 estão no Playground pausado. As seis restantes cobrem dois comandos de reconexão do host, a área de fechamento externo do menu, uma sonda de foco e dois exemplos didáticos de validação manual e interceptação de teclado.

## Entregas e regressões

| Lote | Mudança | Evidência |
| --- | --- | --- |
| 165 | Cardápio Digital com busca sem distinção de acentos, filtros, limites de sabores, borda, observações, quantidades e cupom PIZZA10 | CardapioBrowserTests cobre teclado, celular em tema escuro, desktop em tema claro, preço do sabor mais caro e confirmação simulada |
| 166 | KDS com atualização periódica liberada no descarte e Garçom com consumo separado por mesa, serviço e rascunhos | ServiceDemoBrowserTests verifica preparo, entrega, histórico e preservação das linhas enviadas |
| 167 | Controles da biblioteca nos layouts e menus compartilhados | ServiceDemoBrowserTests e ForneriaKeyboardTests verificam menu, tema, fechamento e foco |
| 168 | Galeria de templates com controles Omni, inclusive links de navegação | NativeControlTests, verificação de classes CSS e acesso local às 26 rotas |
| 169 | Código copiável obtido dos mesmos arquivos que produzem a prévia. Interações locais em autenticação, administração e preços | TemplateGalleryBrowserTests verifica código, login, recuperação, confirmação, consentimento, usuários e permissões |
| 170 | DataGridWindow com seletores tipados e caixas de seleção, busca lateral com restauração de foco e comandos do Showcase | GridWindowBrowserTests e CompositionBrowserTests |
| 171 | Exemplos de dados, formulários, navegação e sobreposições, paleta arrastável e wireframes de Drawer e PDV | CompositionBrowserTests cobre Chat, Dashboard, troca do Drawer e arraste até o diagrama. BusinessEvolutionBrowserTests cobre inclusão por clique e importação inválida |
| 172 | OmniSegmentedControl.ItemTemplate preserva o nome acessível. Setas, Home e End movem foco e seleção. OmniLink.ButtonStyle e ButtonSize compartilham as classes de OmniButton | OmniSegmentedControlTests, OmniLinkTests e CompositionBrowserTests verificam seleção, conteúdo, link desativado e abertura em nova guia |

## Validação local

- Compilações Release de Forneria.Demo e Omni.Templates.Host sem avisos nem erros.
- Passaram 2.850 testes da biblioteca, 66 do gerador de manifesto, 36 do MCP, 36 de scripts Python e 45 testes selecionados de navegador em Chromium. O MCP foi compilado em uma pasta temporária porque o servidor em execução mantinha o executável aberto.
- Na verificação adicional da galeria, o conteúdo da área de transferência foi comparado com o código exibido nas 25 páginas copiáveis. Os arquivos Razor foram compilados juntos em um projeto temporário com a biblioteca local. A rota /templates/shell/full serve somente para prévia.
- O gerador atualizou o catálogo da API. As verificações check_template_code.py, check_async_safety.py e git diff --check passaram.

Os fluxos são demonstrações locais. Ações sem integração podem aparecer desativadas. Os testes não autenticam usuários em serviços externos, não alteram permissões reais e não enviam pedidos ou pagamentos. A verificação de composição protege todas as páginas inventariadas. A cobertura interativa é direcionada aos cenários acima e não constitui homologação com leitores de tela ou outros navegadores.
