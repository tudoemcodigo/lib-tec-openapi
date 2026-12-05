using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace TEC.OpenApi.Transformers;

/// <summary>
/// Descreve as respostas de erro (4xx/5xx) sem corpo como <c>application/problem+json</c> (RFC 9457) com o esquema
/// <see cref="SchemaName"/>. Respostas que já declaram corpo não são alteradas.
/// </summary>
public sealed class TecProblemDetailsOperationTransformer : IOpenApiOperationTransformer
{
    /// <summary>Nome do esquema registrado em <c>components/schemas</c>.</summary>
    public const string SchemaName = "TecProblemDetails";

    /// <summary>Tipo de mídia das respostas de erro.</summary>
    public const string MediaType = "application/problem+json";

    /// <inheritdoc />
    public Task TransformAsync(OpenApiOperation operation, OpenApiOperationTransformerContext context, CancellationToken cancellationToken)
    {
        if (operation.Responses is null)
            return Task.CompletedTask;

        foreach (var (code, response) in operation.Responses)
        {
            if (!IsError(code) || response is not OpenApiResponse concrete)
                continue;

            if (concrete.Content is { Count: > 0 })
                continue;

            concrete.Content = new Dictionary<string, OpenApiMediaType>
            {
                [MediaType] = new() { Schema = new OpenApiSchemaReference(SchemaName, context.Document) }
            };
        }

        return Task.CompletedTask;
    }

    /// <summary>Esquema compatível com <c>ProblemDetails</c> (RFC 9457) com as extensões TEC <c>codigo</c>, <c>erros</c> e <c>traceId</c>.</summary>
    /// <returns>O esquema.</returns>
    public static OpenApiSchema CreateSchema() => new()
    {
        Type = JsonSchemaType.Object,
        Description = "Erro no formato application/problem+json (RFC 9457) com extensões TEC.",
        Required = new HashSet<string> { "type", "title", "status", "detail", "codigo" },
        Properties = new Dictionary<string, IOpenApiSchema>
        {
            ["type"] = Text("Identificador do problema, no formato urn:tec:problema:<codigo-em-minusculas-com-hifens>."),
            ["title"] = Text("Título curto e fixo do problema."),
            ["status"] = new OpenApiSchema { Type = JsonSchemaType.Integer, Format = "int32", Description = "Status HTTP da resposta." },
            ["detail"] = Text("Mensagem sobre esta ocorrência."),
            ["instance"] = Text("Caminho da requisição, sem query string."),
            ["codigo"] = Text("Código estável do erro, em maiúsculas (ex.: LIMITE_DE_REQUISICOES)."),
            ["erros"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Array,
                Description = "Erros individuais (ex.: falhas de validação por campo).",
                Items = new OpenApiSchema
                {
                    Type = JsonSchemaType.Object,
                    Required = new HashSet<string> { "codigo", "mensagem" },
                    Properties = new Dictionary<string, IOpenApiSchema>
                    {
                        ["codigo"] = Text("Código estável do erro."),
                        ["mensagem"] = Text("Mensagem do erro."),
                        ["campo"] = Text("Campo associado, quando houver.")
                    }
                }
            },
            ["traceId"] = Text("Identificador de rastreamento (TraceId da atividade atual, ou TraceIdentifier da requisição).")
        }
    };

    private static OpenApiSchema Text(string description) => new() { Type = JsonSchemaType.String, Description = description };

    private static bool IsError(string code)
    {
        if (code == "default")
            return true;

        if (code.Length == 3 && (code[0] == '4' || code[0] == '5') && (code[1..] == "XX" || code[1..] == "xx"))
            return true;

        return int.TryParse(code, NumberStyles.None, CultureInfo.InvariantCulture, out var status) && status >= 400;
    }
}
