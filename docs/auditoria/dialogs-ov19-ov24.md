# Diálogos e edição em camadas • OV19 a OV24

A referência é OV18 (`4505ca4d`). A nova demonstração **Agendar entrega** está em `/showcase/dialog`. Ela compõe componentes Omni e devolve um resumo ao fechar. Não grava pedidos reais. O Playground continua pausado.

## Alterações e regressões

| Lote | Antes | Resultado verificado |
| --- | --- | --- |
| OV19 | A abertura sobrescrevia a geometria do contêiner mesmo com toda a área visível. | Sem mutações de estilo no contêiner padrão. O recorte pelo teclado continua limitando a janela. |
| OV20 | Cada janela registrava eventos de viewport. O arraste escrevia a posição antes do próximo quadro. | Duas janelas compartilham um listener de resize e liberam o último ao fechar. Cem movimentos no mesmo quadro aplicam o último deslocamento. A soltura aplica a posição pendente imediatamente. |
| OV21 | Manter Enter ou Escape pressionado repetia comandos. | Uma ação por pressão, composição preservada. A troca rápida entre campos preservou texto e cursor, inclusive no WebKit. |
| OV22 | Em três casos no Chromium, o diálogo desaparecia com Enter ou Escape no campo de data ou Escape na grade de dias. | O calendário aberto recebe a tecla. O diálogo e a escolha no Select do DataGrid sobrevivem. Escape posterior fecha o diálogo e devolve o foco. |
| OV23 | O teclado cabia a 100%, mas ficava cortado a 125%. | O painel usa a escala CSS acumulada. Pelo menos 99% visível em 390 × 720 e após mudar para 680 × 390. Toque, texto e retorno de foco validados com emulação. |
| OV24 | 11 de 15 regressões de diálogo passavam antes de OV22 e OV23. | 15 de 15 após as correções e teste adicional com axe sem violações no editor. |

Testes em `DialogWindowBrowserTests`, `DialogEditorBrowserTests` e `CircuitRecoveryBrowserTests`. A primeira matriz Chromium Server encontrou apenas “z” depois da reconexão onde se esperava o texto anterior seguido de “z”. Em cinco repetições instrumentadas, os 20 caracteres e a posição 20 do cursor sobreviveram. A causa original não foi comprovada. O teste agora confere o modelo e o campo antes da edição, posiciona o cursor no fim para acrescentar e seleciona tudo para substituir. Passou nos três motores e na repetição completa do Chromium Server.

## Validação local

- Server com Chromium, Firefox e WebKit, 101 aprovações por motor. WebAssembly publicado localmente em `/Omni.Blazor/` com Chromium e Firefox, 100 aprovações por motor e uma exclusão esperada por motor por exigir circuito Server. Total de 503 aprovações. A publicação local não usou otimizações nativas de wasm-tools.
- 3.559 testes unitários e oito testes Python de overlays passaram. Compilação Release do host e formatação dos arquivos C# alterados passaram. Verificações de segurança assíncrona, tokens e literais executadas.
- ApiCompat contra a referência SL60 sem quebra. Os 3.330 parâmetros do catálogo mantiveram tipo, categoria, obrigatoriedade e valor padrão frente a OV18.
- Axe automatizado no editor e toque simulado não substituem validação em dispositivo físico ou leitor de tela.

## Desempenho e retenção

Com Python e Playwright Chromium instalados, execute `python -B scripts/measure_dialog_lifecycle.py --baseline OV18` a partir da raiz. O ensaio carrega os módulos e CSS das duas versões, aquece 50 ciclos e alterna a ordem em dez pares de 100 ciclos. Inclui montagem do DOM, ativação, foco, evento de resize, descarte e retorno de foco. Não mede latência de rede nem renderização completa do Blazor.

| Mediana por 100 ciclos | OV18 | OV24 | Pares mais rápidos em OV24 |
| --- | ---: | ---: | ---: |
| Padrão | 93,50 ms | 91,85 ms | 6/10 |
| Mover, maximizar e redimensionar | 106,50 ms | 80,80 ms | 9/10 |

A redução de 1,8% no padrão ficou dentro da variação observada. Com controles, a mediana caiu 24,1% nesta máquina. Ver [medições pareadas](dialogs-ov24-timings.csv).

No [ensaio separado de retenção](dialogs-ov24-retention.json), com coleta forçada nos ciclos 0, 500 e 1.000, ambas as versões mantiveram 17 nós e 20 listeners, com zero modais alcançáveis. O heap JS cresceu 81.496 bytes em OV18 e 88.144 bytes em OV24. A medida inclui o motor e as referências fracas do ensaio. Não avalia o heap gerenciado.
