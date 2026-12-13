# 56 · Retorno do foco no primeiro diálogo

Quando o primeiro clique ocorre antes da importação de `omni-overlay.js`, o módulo pode perder a referência ao botão de origem. Se outro elemento recebe foco durante a ativação, Escape pode devolver o foco a esse elemento.

O `OmniButton` disponibiliza a referência ao botão durante a chamada síncrona de `OnClick`. O host do diálogo captura essa referência antes de despachar a atualização. O módulo dá preferência ao controle registrado pelo navegador, usa o botão de origem quando ainda estiver conectado e recorre ao elemento ativo se nenhuma das duas referências estiver disponível.

A referência de apoio é restaurada ao sair da chamada, inclusive em ativações aninhadas ou com exceção. Ela não acompanha continuações assíncronas. Diálogos abertos após uma espera assíncrona continuam dependendo da captura do navegador ou do foco ativo.

## Regressão

`Dialogo_Escape_DevolveFocoAntesDeRemoverModal` executa com carregamento normal e com a resposta do módulo retida até a ativação por Enter. O teste desloca o foco para o link de salto durante o clique e exige que Escape devolva o foco a “Confirmar simples” antes de remover o diálogo.

Na publicação WebAssembly do lote 54, o Chromium falhou apenas na variante com atraso. Na publicação corrigida, as duas variantes passaram. O teste reproduz a mudança de foco por script e não comprova o comportamento de um leitor de tela real.

`ButtonActivationTests` cobre a restauração em caso de exceção aninhada e a ausência de referência residual durante uma continuação assíncrona.
