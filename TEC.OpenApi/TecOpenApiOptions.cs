using System;
using System.Collections.Generic;
using System.Reflection;
using Scalar.AspNetCore;

namespace TEC.OpenApi;

/// <summary>
/// Opções de configuração para OpenAPI e Scalar no padrão do ecossistema TEC. Os padrões são neutros: nenhuma marca, provedor de identidade ou tema entra no documento sem o consumidor pedir.
/// </summary>
public sealed class TecOpenApiOptions
{
    /// <summary>Título do documento OpenAPI exibido na interface. Padrão: nome do assembly de entrada da aplicação, ou <c>"API"</c>.</summary>
    public string Title { get; set; } = Assembly.GetEntryAssembly()?.GetName().Name is { Length: > 0 } name ? name : "API";

    /// <summary>Versão da API (ex.: "v1").</summary>
    public string Version { get; set; } = "v1";

    /// <summary>Descrição do propósito e escopo da API. Padrão: nenhuma (o documento sai sem descrição).</summary>
    public string? Description { get; set; }

    /// <summary>
    /// Nome do documento OpenAPI registrado no ASP.NET Core. É o mesmo nome que o <c>MapTecScalar</c> registra no Scalar.
    /// Não pode ser vazio.
    /// </summary>
    public string DocumentName { get; set; } = "v1";

    /// <summary>Se habilitado, registra o esquema de segurança JWT Bearer (RFC 6750).</summary>
    public bool EnableJwtBearer { get; set; } = true;

    /// <summary>Nome do esquema de segurança JWT Bearer.</summary>
    public string JwtBearerSchemeName { get; set; } = "Bearer";

    /// <summary>Descrição explicativa do formato do token JWT.</summary>
    public string JwtBearerDescription { get; set; } = "Autenticação via token JWT Bearer. Exemplo: 'Bearer {seu_token}'";

    /// <summary>
    /// URL opcional de descoberta OpenID Connect (ex.: <c>https://auth.exemplo.com/.well-known/openid-configuration</c>; qualquer provedor OIDC). Precisa ser uma URL absoluta HTTPS, sem usuário
    /// e senha embutidos; valor inválido derruba a subida em <c>AddTecOpenApi</c>.
    /// </summary>
    public string? OpenIdConnectUrl { get; set; }

    /// <summary>Descrição do esquema <c>OpenID</c> (só com <see cref="OpenIdConnectUrl"/>).</summary>
    public string OpenIdConnectDescription { get; set; } = "Descoberta automática OpenID Connect.";

    /// <summary>Nome do contato responsável pela API. Padrão: nenhum (o documento sai sem contato).</summary>
    public string? ContactName { get; set; }

    /// <summary>E-mail de contato da equipe responsável. Padrão: nenhum.</summary>
    public string? ContactEmail { get; set; }

    /// <summary>Nome da licença de uso da API. Padrão: nenhum (o documento sai sem licença).</summary>
    public string? LicenseName { get; set; }

    /// <summary>URL da licença de uso. Só entra no documento junto com <see cref="LicenseName"/>.</summary>
    public Uri? LicenseUrl { get; set; }

    /// <summary>Prefixo da rota onde a documentação interativa Scalar será exposta.</summary>
    public string ScalarRoutePrefix { get; set; } = "docs";

    /// <summary>Título da página da documentação interativa Scalar. Padrão: <c>null</c> (usa <see cref="Title"/>).</summary>
    public string? ScalarTitle { get; set; }

    /// <summary>Tema visual da documentação interativa Scalar. Padrão: o tema padrão do Scalar.</summary>
    public ScalarTheme ScalarTheme { get; set; } = ScalarTheme.Default;

    /// <summary>
    /// Só <b>documenta</b>: marca no documento OpenAPI todas as operações sem <c>[AllowAnonymous]</c> como exigindo o esquema
    /// JWT Bearer (com 401 e 403), mesmo sem <c>[Authorize]</c>. Requer <see cref="EnableJwtBearer"/>. Não aplica
    /// autorização nenhuma às rotas da API: proteja-as com <c>RequireAuthorization()</c> ou <c>[Authorize]</c>.
    /// </summary>
    public bool RequireAuthorizationByDefault { get; set; }

    /// <summary>
    /// Mapeia o documento e a interface fora de Development. Padrão: <c>false</c>: em qualquer outro ambiente
    /// (Production, Staging...) os métodos <c>MapTec*</c> não mapeiam nada e registram um aviso. Ligar é decisão explícita;
    /// combine com <see cref="RequireDocumentationAuthorization"/> ou <see cref="DocumentationAuthorizationPolicy"/>.
    /// </summary>
    public bool ExposeOutsideDevelopment { get; set; }

    /// <summary>
    /// Exige usuário autorizado pela política padrão (<c>RequireAuthorization()</c>) no documento e na interface, em qualquer
    /// ambiente. A aplicação precisa de <c>UseAuthentication</c> e <c>UseAuthorization</c>.
    /// </summary>
    public bool RequireDocumentationAuthorization { get; set; }

    /// <summary>
    /// Nome da política de autorização aplicada ao documento e à interface, em qualquer ambiente. Quando definido, vale no
    /// lugar da política padrão (implica <see cref="RequireDocumentationAuthorization"/>). A política precisa estar
    /// registrada em <c>AddAuthorization</c>. Não pode ser só espaços.
    /// </summary>
    public string? DocumentationAuthorizationPolicy { get; set; }

    /// <summary>
    /// Descreve as respostas de erro (4xx/5xx já declaradas na operação e sem corpo) como <c>application/problem+json</c>
    /// (RFC 9457), com o esquema <c>TecProblemDetails</c> (<c>type</c>, <c>title</c>, <c>status</c>, <c>detail</c>,
    /// <c>instance</c> e as extensões TEC <c>codigo</c>, <c>erros</c>, <c>traceId</c>). Respostas que já têm corpo
    /// (ex.: <c>ProducesProblem</c>, <c>Produces&lt;T&gt;</c>) não são alteradas. Padrão: <c>true</c>.
    /// </summary>
    public bool DocumentProblemDetails { get; set; } = true;

    /// <summary>
    /// Documenta o header <c>If-Match</c> (obrigatório) nas operações PUT e PATCH, com as respostas <c>428</c> (header
    /// ausente) e <c>412</c> (versão divergente, Precondition Failed, RFC 9110). Operações que já declaram o parâmetro <c>If-Match</c> não são
    /// alteradas. Desligue se as suas escritas não usam concorrência otimista. Padrão: <c>true</c>.
    /// </summary>
    public bool DocumentIfMatch { get; set; } = true;

    /// <summary>
    /// Documenta o header <c>Idempotency-Key</c> (opcional) nas operações POST cujo endpoint carrega metadado de
    /// idempotência (tipo listado em <see cref="IdempotencyMetadataTypeNames"/>). Padrão: <c>true</c>.
    /// </summary>
    public bool DocumentIdempotencyKey { get; set; } = true;

    /// <summary>
    /// Nomes completos dos tipos de metadado de endpoint que marcam uma operação como idempotente. A comparação é por
    /// nome (sem referência ao pacote que define o tipo, compatível com AOT). Padrão: o <c>IdempotentAttribute</c> do
    /// TEC.Cqrs.AspNetCore (<c>.WithIdempotency()</c>).
    /// </summary>
    public IList<string> IdempotencyMetadataTypeNames { get; } = ["TEC.Cqrs.AspNetCore.Idempotency.IdempotentAttribute"];

    /// <summary>
    /// Opt-in: documenta o header de resposta <c>ETag</c> no 200 dos GET cuja rota termina em um único parâmetro
    /// (<c>/recursos/{id}</c>), a convenção de "obter por id". Não há metadado confiável para distinguir "por id" de
    /// outras rotas parametrizadas, por isso fica desligado por padrão. Padrão: <c>false</c>.
    /// </summary>
    public bool DocumentETagOnGetById { get; set; }
}
