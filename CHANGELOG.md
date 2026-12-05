# CHANGELOG.md

Sequência de versões do componente.

## [1.0.0] - 2026-12-05

- **Versão**: primeira versão estável (1.0.0). Sem mudança de código nesta versão.

## [0.1.0] - 2026-11-24

- SDK exato no global.json, sem referências externas nas convenções e Dependabot com cooldown de 14 dias.

## [Não lançado]

- **Alterado (BREAKING, 0.1.0)**: padrões neutros. `Title` passa de `"API Tudo em Código"` para o nome do assembly de entrada (ou `"API"`); `Description` passa a `null` (era um texto com a marca); `ScalarTitle` passa a `null` e usa o `Title` (era `"Referência da API | Tudo em Código"`); `ScalarTheme` passa de `Mars` para `ScalarTheme.Default`. O esquema `OpenID` não cita mais Keycloak (`OpenIdConnectDescription`, padrão genérico) e as tags/descrição do pacote deixam de citar Keycloak e a marca. **Migração**: quem dependia dos valores antigos define `Title`, `Description`, `ScalarTitle` e `ScalarTheme = ScalarTheme.Mars` nas opções. A propriedade `Description` passou a `string?`.
- **Alterado (BREAKING, 0.1.0)**: o documento passa a descrever, por padrão, erros 4xx/5xx sem corpo como `application/problem+json` (esquema `TecProblemDetails`, com `codigo`, `erros` e `traceId`) e o header `If-Match` obrigatório, com 428 e 412, em todo PUT e PATCH. **Migração**: `DocumentProblemDetails = false` e `DocumentIfMatch = false` restauram o documento anterior.
- **Alterado**: versão divergente em `If-Match` é documentada como 412 Precondition Failed (RFC 9110), não 409.
- **Adicionado**: `TecProblemDetailsOperationTransformer` e `TecHttpHeadersOperationTransformer`; opções `DocumentProblemDetails`, `DocumentIfMatch`, `DocumentIdempotencyKey`, `IdempotencyMetadataTypeNames`, `DocumentETagOnGetById` e `OpenIdConnectDescription`.
- **Adicionado**: `Idempotency-Key` (opcional) nos POST cujo endpoint carrega o metadado `IdempotentAttribute` do TEC.Cqrs.AspNetCore (detecção por nome do tipo, sem dependência nova).
- **Adicionado**: header de resposta `ETag` no 200 dos GET por id, opt-in (`DocumentETagOnGetById`).

## [0.0.1] - 2026-10-30

- **Adicionado**: Implementação inicial do `TEC.OpenApi` com suporte a OpenAPI nativo do ASP.NET Core e interface interativa Scalar.
- **Adicionado**: Alvo único `net10.0` com análise de Native AOT no build; o documento OpenAPI e os transformers valem sempre, sem `#if` de TFM. O pacote não depende de nenhum `TEC.*`.
- **Adicionado**: `TecOpenApiOptions` com parametrização de metadados corporativos, esquema de segurança JWT Bearer e temas visuais do Scalar. `ContactName`, `ContactEmail`, `LicenseName` e `LicenseUrl` têm padrão `null`: contato e licença só entram no documento se o consumidor definir. `RequireAuthorizationByDefault` só documenta, não aplica autorização às rotas.
- **Adicionado**: Métodos de extensão `AddTecOpenApi()`, `MapTecOpenApi()`, `MapTecScalar()` e `MapTecApiDocs()`. Os `MapTec*` devolvem `IEndpointConventionBuilder`, então dá para encadear `.RequireAuthorization()`; chamá-los sem `AddTecOpenApi()` lança `InvalidOperationException`. `MapTecScalar()` registra `DocumentName` no Scalar, e com nome diferente de `v1` a interface já abre o documento certo.
- **Adicionado**: Guarda de ambiente: fora de Development, os `MapTec*` não mapeiam nada sem `ExposeOutsideDevelopment = true` e registram um aviso (EventId 5001).
- **Adicionado**: `RequireDocumentationAuthorization` e `DocumentationAuthorizationPolicy`, aplicados ao documento e à interface Scalar.
- **Adicionado**: Validação em `AddTecOpenApi()`: `OpenIdConnectUrl` precisa ser URL absoluta HTTPS, sem usuário e senha; valor inválido derruba a subida. `DocumentName` vazio e `DocumentationAuthorizationPolicy` só com espaços também.
- **Adicionado**: Transformers canônicos `TecOpenApiDocumentTransformer` e `TecAuthorizeOperationTransformer`. O requisito de segurança das operações protegidas sai como `"security": [{"Bearer": []}]` (a referência ao esquema `Bearer` leva o documento hospedeiro).
- **Adicionado**: Suíte de testes unitários com TUnit.
