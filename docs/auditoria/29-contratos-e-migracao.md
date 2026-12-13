# 29 · Contratos, compatibilidade e migração

## Datas e consultas de mídia

OmniChat e OmniGantt aceitam DisplayTimeZone e Clock. O relógio padrão é TimeProvider.System. Para testes, forneça uma implementação de TimeProvider que retorne um DateTimeOffset fixo em GetUtcNow. O Gantt lê o relógio a cada reconstrução e usa o mesmo valor no marcador, cabeçalho e intervalo vazio. Datas de tarefas e marcos continuam civis.

Sem DisplayTimeZone, o chat exibe os campos DateTime recebidos como antes e novas mensagens usam a hora local do processo. Em Server, a zona local pode diferir da zona do navegador. Ao selecionar um fuso, SendAsync cria mensagens em UTC. Na exibição, valores Utc e Local representam instantes. Valores Unspecified representam datas civis e não sofrem deslocamento. Converta dados históricos cujo fuso de origem seja conhecido antes de migrar. Templates personalizados recebem a mensagem original. Para garantir o mesmo resultado nos dois hosts, transporte UTC e forneça a mesma zona.

```razor
<OmniChat Messages="@messages" CurrentUserId="me" DisplayTimeZone="@TimeZoneInfo.Utc" />
```

OmniMediaQuery desliga a inscrição quando não há consulta nem breakpoint. Se havia correspondência, comunica false. Inscrições obsoletas não alteram a consulta atual. Uma falha de comunicação permite nova tentativa em uma renderização posterior. Exceções dos callbacks do consumidor chegam ao fluxo de tratamento de erros do host.

## Comparação de pacotes

Executar a partir do repositório com histórico de tags completo, SDK .NET 10 e Python 3. O diretório artifacts deve conter os seis pacotes da mesma versão, gerados pelos passos de empacotamento de CI. Usar uma pasta sem versões antigas.

```powershell
python -m unittest discover -s scripts/tests -p "test_contracts.py"
python scripts/check_contracts.py ./artifacts
python scripts/smoke_packages.py ./artifacts
```

A referência fixada é AndersonN.Omni.Blazor 0.12.0. O script verifica a correspondência do commit do pacote com a tag e compila um consumidor contra a versão estável. Executa o mesmo binário antes e depois de substituir as DLLs de Omni.Blazor e Omni.Localization pelos arquivos do candidato. O identificador do módulo distingue as versões carregadas mesmo quando AssemblyVersion coincide.

O ApiCompat do SDK compara as cinco bibliotecas com as referências da versão estável. Uma amostra descartável remove Text e precisa produzir CP0002. O relatório adicional compara componentes, parâmetros, eventos, slots, tipos, obrigatoriedade, defaults, enumerações, assinaturas das APIs de configuração e tokens publicados no índice com declarações em _tokens.scss. Cada sobrecarga tem identidade própria. A ferramenta MCP é validada pelo comando no pacote e por execução. O relatório não mede CSS computado, comportamento dos métodos ou equivalência semântica dos dados persistidos.

CI e release guardam o JSON de contract-reports por 90 dias no workflow da revisão. Diferenças de contrato ou falha do consumidor candidato geram aviso para revisão. Ausência de referência, falha de infraestrutura ou incapacidade de detectar a remoção controlada falham na verificação. Para mudar a referência, atualizar BASELINE após publicar uma versão estável e verificar a tag e o pacote correspondentes.

## Revisão de exceções

Para cada incompatibilidade intencional, registrar no PR a versão de origem e destino, símbolo ou token, impacto, responsável, justificativa, migração, teste e prazo de remoção da exceção. Preservar aliases durante a janela anunciada de migração. Anexar o relatório à revisão da tag e manter o arquivo se o histórico precisar ultrapassar a retenção da CI. A comparação é informativa até existir histórico confiável de releases.
