# 17 · Padrões e convenções de contribuição

## Contrato mínimo de qualidade

1. Declarar finalidade, família, comportamento controlado e não controlado, defaults e estados não aplicáveis. Documentar cada parâmetro, slot, callback e efeito colateral. Exigir resumo no manifesto após geração.
2. Separar markup, lógica e CSS isolado nos novos componentes conforme escopo. Estilo reutilizável permanece no tema. Uma classe por arquivo. Não mover em massa componentes antigos sem teste de equivalência.
3. Conservar base OmniComponent, OmniComponentWithChildren ou FormComponent quando houver o respectivo contrato. Explicar exceções para configuração e componentes sem DOM. Raiz com Class por último, Style e atributos. Especificar como nomear o controle interno.
4. Declarar propriedade do estado e identidade de listas com @key. Recomputação reativa via ParameterState quando apropriada. Cobrir troca de parâmetro para null, remoção de item ativo e atualização do pai durante callback.
5. Escrever campos por SetValueAsync. Reservar ValueChanged para binding, callback de ação para intenção e evento de conclusão para resultado. Definir política sobre valores iguais e reentrância. Não disparar evento por simples render.
6. Documentar quem cria, cancela e descarta cada operação. Atribuir revisão antes do primeiro await externo. Desinscrever ao trocar origem. Não segurar lock durante await. Toda tarefa iniciada sem espera precisa de observação de exceções.
7. Usar capacidade JS tipada de escopo restrito. Estabelecer sucesso, indisponibilidade, cancelamento e desconexão nos dois lados. Não suprimir falha de callback como indisponibilidade de JS.
8. Manter HTML nativo quando suficiente. Validar nome, papel, valor, teclado, movimento reduzido, foco visível, contraste e reflow. Distinguir desabilitado de somente leitura e mensagem de validação de placeholder.
9. Usar recursos para texto e cultura de apresentação para conteúdo humano. Usar formato invariante para protocolos. Documentar fuso de instantes e preservar semântica de data civil.
10. Incluir bUnit e showcase, cenário negativo e testes de integração proporcionais ao risco. Nomes `Metodo_Cenario_ResultadoEsperado`. Regenerar catálogo, localização se aplicável, verificar formato, executar build e testes. Anexar diff comportamental, screenshots e migração se necessários.

## Checklist de revisão

- Consigo descrever a última intenção válida quando dois callbacks concluem em ordem inversa?
- O foco e o registro continuam válidos quando o item ou o host desaparece?
- O exemplo mínimo mantém um nome acessível e funciona sem recurso externo?
- Quais entradas vêm de outro usuário, da rede ou de storage? Quem autoriza a operação?
- A alteração afeta assinaturas, HTML, CSS, tokens, idioma, versão do pacote ou consumidores de JS?
- Há evidência do antes e do depois em cada host alegado?

Aplicar verificação textual para literais e tokens já cobertos pelos scripts. Preferir teste de contrato para semântica de callbacks. Considerar analyzer Roslyn para uso direto de IJSRuntime em componentes se surgirem reincidências. Excluir implementações de infraestrutura e validar precisão em amostra antes de transformar em erro.
