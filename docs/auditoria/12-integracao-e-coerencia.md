# 12 · Integração, coerência e internacionalização

## Matriz de fronteiras

Origem e destino | Garantia esperada | Evidência e risco | Prova de regressão
---|---|---|---
Campo → registry → validator | Mesmo nome e modelo durante o ciclo | A01 reproduz nome obsoleto. OmniValidatorBase.cs 74, 91, 117 e 145 consulta o registry | Trocar o campo sem trocar EditContext, validar e desmontar. Nenhuma entrada antiga.
Grid → callback → storage | Última intenção vence | A12 comprova que o JSON pode regredir. A11 mostra falha silenciosa | Aguardar A, concluir B, liberar A, reler. Repetir com reset e chave nova.
MediaQuery → módulo → layout | Uma assinatura por consulta ativa | A10 pode sobreviver à retirada da consulta | Alternar consulta e breakpoint, remover ambos e redimensionar.
DialogHost → dropdown → foco | Somente o overlay superior fecha | O host acompanha overlays e foco em OmniDialogHost.razor.cs 10–39. Fluxo combinado sem validação integral | Abrir duas instâncias, Escape interno, Escape externo, verificar retorno ao disparador ao navegar.
Tema → menu → contadores | Texto legível em qualquer superfície suportada | A07, cores semânticas usadas também como texto pequeno | Fotografar menu fixo e flyout aberto, medir texto com fundo composto.
DataGrid virtual → editor → item | Identidade e valor do registro preservados | Uso de chaves e virtualização requer teste de reciclagem | Editar, rolar além do overscan, filtrar e retornar sem transferir valor ao vizinho.

## Localização

O núcleo tem infraestrutura de cultura e pacotes JSON e PO, complementados por recursos e teste de literais. O gate passou. Isso não detecta formatação misturada. A04 demonstrou a frase “Avaliação 4.5 de 5” com contexto português. O número de aria-valuenow é de máquina. Já o texto pronunciado deve respeitar a cultura. Manter os dois caminhos separados.

OmniChat usa horário local do processo para criar mensagens e compara Date para separadores. OmniGantt calcula o indicador com o mesmo pressuposto. Em Server o relógio local pode divergir do fuso de negócio. A09 pede um contrato explícito de instante e zona, preservando datas civis e compatibilidade do tipo público. Não substituir DateOnly por instantes.

Exercitar pt-BR e en-US para decimais e data, ar para direção e dígitos, de para expansão e cultura sintética para chaves ausentes. Inspecionar ícones direcionais, ordem de navegação e alinhamento em RTL. As quatro ocorrências textuais de `[dir` nos SCSS não quantificam uso de propriedades lógicas. Não inferir ausência de RTL sem ensaio.

A [matriz por componente](20-matriz-de-componentes.md) detalha estado e integração. O [mapa de contratos](08-developer-experience.md) distingue semântica compartilhada e diferenças justificadas.
