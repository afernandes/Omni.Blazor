# 10 · Segurança e fronteiras de confiança

## Modelo de ameaças

Origem → destino | Controle observado | Risco residual e dono
---|---|---
Dados e HTML → DOM | `Utilities/HtmlSanitizer.cs` 8–36 usa AngleSharp, lista permitida, remoção de namespaces e elementos ativos. `wwwroot/js/modules/omni-data.js` 305 passa o HTML por sanitização antes de escrever | Compatibilidade entre políticas C# e JS precisa de corpus comum. O host valida origem, limites de tamanho, URLs, esquemas e conteúdo de terceiros.
Markup, atributos e CSS do desenvolvedor → renderização | Splat e customização são recursos intencionais | Não repassar dicionários externos nem considerar MarkupString uma operação de escape. Mapear valores não confiáveis a estilos e rotas permitidos.
Navegador → estado de grid | `DataGridStateStorageService.cs` 16–35 desserializa com contexto tipado e verifica versão | Chave com prefixo não separa contas. O teste de persistência inclui filtro e pesquisa. Não gravar identificadores sensíveis, separar contexto de usuário e limpar no logout. A11 afeta a confirmação de remoção.
Seleção de arquivo → servidor | A demo gera nome único e limita tamanho individual | A13 é restrito ao exemplo Server. Exposição depende de disponibilizar esse host e permitir envio. A RCL não publica esse endpoint nos consumidores.
Interface → operações de negócio | Política de exibição pode ocultar ações | Autorizar e validar cada operação na API. Não confiar em visibilidade, estado de cliente ou callbacks para controle de acesso.

## Decisão de implantação

A13 é prioridade antes de expor a demonstração com escrita. Um arquivo recebido pode ficar disponível no mesmo domínio. Os controles locais de nome e tamanho não definem tipo aceito, retenção ou isolamento de origem. Usar modo sem persistência por padrão na demo pública. Para armazenamento real, exigir autorização, proteção de requisições adequada ao mecanismo de autenticação, limite total e por usuário, validação de formato, retenção e entrega isolada. Referências em [OWASP File Upload](https://cheatsheetseries.owasp.org/cheatsheets/File_Upload_Cheat_Sheet.html) e [segurança do Blazor](https://learn.microsoft.com/en-us/aspnet/core/blazor/security/?view=aspnetcore-10.0).

O pacote não requer script global do consumidor. Essa propriedade não certifica CSP estrita. O uso de Style, atributos inline e módulos deve ser medido em um host com política em modo relatório antes de bloqueio. Não há evidência de exploração, XSS confirmado, exfiltração ou compatibilidade integral com Trusted Types. Revisão defensiva com dados sintéticos e de código local. Não houve envio de arquivos aos endpoints nem acesso às imagens locais preexistentes.

Dependências e cadeia de publicação estão em [14](14-dependencias-e-distribuicao.md). A ausência de alertas conhecidos não cobre vulnerabilidades inéditas, pacotes abandonados ou políticas de autorização do consumidor.
