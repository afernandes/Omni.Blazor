# 21 · Maturidade em 11/12/2026

**7,10/10** — média aritmética simples de 142 pontos em 20 dimensões com o mesmo peso. Escala solicitada de 0 a 2 crítico, 3 a 4 insuficiente, 5 a 6 funcional com melhorias relevantes, 7 a 8 profissional, 9 alta maturidade e 10 excelência demonstrada. A fração expressa a conta, sem representar precisão estatística. A pontuação não autoriza release.

Para distinguir notas vizinhas, 5 indica barreiras repetidas em tarefas básicas, 6 indica mecanismo funcional com falha em cenário relevante, 7 indica práticas estáveis com limitações conhecidas e 8 indica múltiplas evidências de automação e uso. Atribuí uma nota por julgamento técnico por dimensão, sem descontar automaticamente a quantidade de alertas. A evidência parcial restringe a inferência à amostra, em especial em UX, segurança e desempenho.

Dimensão | Nota | Justificativa e limites
---|---:|---
Arquitetura | 8 | Dependências unidirecionais e IA opcional. Coordenação do grid ainda reúne decisões independentes.
Qualidade de código | 7 | Guards e descarte estruturado coexistem com falhas de ordenação e 25 diagnósticos de formato.
Blazor | 7 | Validação versionada e interop tipada. A01 e A10 revelam lacunas no ciclo dos parâmetros.
Coerência dos componentes | 7 | Class e Style em 206 entradas, booleanos coerentes. Variação legítima de Size precisa de orientação.
Design System | 7 | Tokens e densidade consistentes. A07 exige pares de cores. Revisão parcial de acentos personalizados.
UI | 7 | Amostra visual coerente nos dois temas. Abas parcialmente visíveis e cabeçalho estreito. Avaliação parcial.
UX | 6 | Operações básicas funcionam. A03, A08 e persistência afetam tarefas repetidas. Sem pesquisa com usuários.
DX | 8 | Consumo local dos pacotes passou. Configuração curta e catálogo gerado. A06 e A14 reduzem descoberta.
Acessibilidade | 5 | Teclado e ARIA presentes, com problemas concretos em divisores, abas e contraste. Sem leitor real.
Segurança | 7 | Parser restritivo, análise NuGet e políticas de release. A13 é condicional ao host demo. CSP e implantação parciais.
Desempenho | 7 | Virtualização, limites e benchmarks disponíveis. A15 diminui precisão. Sem carga multiusuário.
Robustez | 6 | Inversão reproduzida em A12 e falso sucesso em A11 apesar de cancelamento e validação defensiva.
Interoperabilidade | 7 | Módulos específicos e testes em navegadores. Divergência de erro entre C# e JS. Hybrid não validado.
Extensibilidade | 8 | Slots, tipos genéricos, configuração e módulos por capacidade. Falta verificar consumidores derivados anteriores.
Manutenibilidade | 7 | Organização por área e manifesto automatizado. Grid e SCSS grandes exigem revisão focada.
Internacionalização | 7 | JSON, PO, pseudo-localização e testes. Formatação de nome e zona local precisam de ajuste. RTL parcial.
Testabilidade | 8 | bUnit, integração, três motores e cobertura acima do gate. Lacuna de OmniMediaQuery e callbacks fora de ordem.
Documentação | 7 | Catálogo e guias extensos, com descrições ausentes, contagem ambígua e roadmap histórico.
Distribuição | 8 | Pacotes e símbolos produzidos, consumidores locais aprovados. Sem comparação binária com tag anterior.
Engenharia e governança | 8 | CI em matriz, dependências e publicação autenticada. Faltam evidências locais de todos os gates remotos.

Reavaliar após corrigir P1. Exigir para evolução de acessibilidade a remoção das barreiras confirmadas e validação assistiva. Para robustez, repetir as duas sondas com resultados corretos e ampliar a matriz de cancelamento. Para desempenho, medir o custo de interação no host real depois de corrigir a massa do benchmark. [Evidências](22-evidencias-e-cobertura.md) e [prioridades](18-backlog-de-melhorias.md).
