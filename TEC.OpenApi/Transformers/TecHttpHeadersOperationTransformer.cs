using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace TEC.OpenApi.Transformers;

/// <summary>
/// Documenta os headers HTTP do contrato TEC: <c>If-Match</c> (PUT/PATCH, com 428 e 412), <c>Idempotency-Key</c> (POST
/// idempotente) e <c>ETag</c> na resposta do GET por id. Cada recurso é controlado por <see cref="TecOpenApiOptions"/>.
/// </summary>
public sealed class TecHttpHeadersOperationTransformer(TecOpenApiOptions options) : IOpenApiOperationTransformer
{
    /// <inheritdoc />
    public Task TransformAsync(OpenApiOperation operation, OpenApiOperationTransformerContext context, CancellationToken cancellationToken)
    {
        var method = context.Description.HttpMethod;

        if (options.DocumentIfMatch && (Is(method, "PUT") || Is(method, "PATCH")))
            AddIfMatch(operation);

        if (options.DocumentIdempotencyKey && Is(method, "POST") && IsIdempotent(context))
            AddIdempotencyKey(operation);

        if (options.DocumentETagOnGetById && Is(method, "GET") && IsGetById(context.Description.RelativePath))
            AddETag(operation);

        return Task.CompletedTask;
    }

    private static bool Is(string? method, string expected) => string.Equals(method, expected, StringComparison.OrdinalIgnoreCase);

    private bool IsIdempotent(OpenApiOperationTransformerContext context)
    {
        if (options.IdempotencyMetadataTypeNames.Count == 0)
            return false;

        foreach (var item in context.Description.ActionDescriptor.EndpointMetadata)
        {
            if (item.GetType().FullName is { } name && options.IdempotencyMetadataTypeNames.Contains(name, StringComparer.Ordinal))
                return true;
        }

        return false;
    }

    /// <summary>Rota cujo último segmento é um único parâmetro (<c>recursos/{id}</c>, <c>recursos/{id:guid}</c>).</summary>
    private static bool IsGetById(string? relativePath)
    {
        if (string.IsNullOrEmpty(relativePath))
            return false;

        var path = relativePath.Split('?')[0].TrimEnd('/');
        var segments = path.Split('/');
        var last = segments[^1];
        return segments.Length > 1 && last.Length > 2 && last[0] == '{' && last[^1] == '}' && last.Count(c => c == '{') == 1;
    }

    private static bool HasHeader(OpenApiOperation operation, string name) =>
        operation.Parameters?.Any(p => p.In == ParameterLocation.Header && string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase)) == true;

    private static void AddHeader(OpenApiOperation operation, string name, string description, bool required)
    {
        operation.Parameters ??= [];
        operation.Parameters.Add(new OpenApiParameter
        {
            Name = name,
            In = ParameterLocation.Header,
            Required = required,
            Description = description,
            Schema = new OpenApiSchema { Type = JsonSchemaType.String }
        });
    }

    private static void AddResponse(OpenApiOperation operation, string code, string description)
    {
        operation.Responses ??= new OpenApiResponses();
        if (!operation.Responses.ContainsKey(code))
            operation.Responses[code] = new OpenApiResponse { Description = description };
    }

    private static void AddIfMatch(OpenApiOperation operation)
    {
        if (HasHeader(operation, "If-Match"))
            return;

        AddHeader(operation, "If-Match", "ETag da versão que o cliente leu (concorrência otimista, RFC 9110). Obrigatório.", required: true);
        AddResponse(operation, "428", "Precondição obrigatória: o header If-Match não foi informado.");
        AddResponse(operation, "412", "Precondição falhou: a versão do recurso difere do ETag informado em If-Match.");
    }

    private static void AddIdempotencyKey(OpenApiOperation operation)
    {
        if (HasHeader(operation, "Idempotency-Key"))
            return;

        AddHeader(operation, "Idempotency-Key", "Chave única da tentativa. Repetir a requisição com a mesma chave devolve a resposta original sem executar a operação de novo.", required: false);
    }

    private static void AddETag(OpenApiOperation operation)
    {
        if (operation.Responses is null || !operation.Responses.TryGetValue("200", out var response) || response is not OpenApiResponse concrete)
            return;

        concrete.Headers ??= new Dictionary<string, IOpenApiHeader>();
        if (!concrete.Headers.ContainsKey("ETag"))
        {
            concrete.Headers["ETag"] = new OpenApiHeader
            {
                Description = "Versão atual do recurso. Envie-a em If-Match nas escritas.",
                Schema = new OpenApiSchema { Type = JsonSchemaType.String }
            };
        }
    }
}
