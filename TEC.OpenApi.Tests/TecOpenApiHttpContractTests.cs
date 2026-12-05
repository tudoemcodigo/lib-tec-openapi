using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using TEC.OpenApi;

namespace TEC.Cqrs.AspNetCore.Idempotency
{
    /// <summary>Dublê do metadado do TEC.Cqrs.AspNetCore: a detecção é por nome completo do tipo.</summary>
    public sealed class IdempotentAttribute;
}

namespace TEC.OpenApi.Tests
{
    public class TecOpenApiHttpContractTests
    {
        private static async Task<(WebApplication App, JsonDocument Document, string Text)> GerarAsync(Action<TecOpenApiOptions>? configure = null)
        {
            var builder = WebApplication.CreateEmptyBuilder(new WebApplicationOptions { EnvironmentName = "Development" });
            builder.WebHost.UseTestServer();
            builder.Services.AddLogging();
            builder.Services.AddRouting();
            builder.Services.AddTecOpenApi(configure);

            var app = builder.Build();
            app.UseRouting();
            app.MapGet("/pedidos/{id}", (string id) => id).Produces<string>(200).Produces(404);
            app.MapGet("/pedidos", () => "lista").Produces<string>(200);
            app.MapPut("/pedidos/{id}", (string id) => id).Produces(204).Produces(404);
            app.MapPatch("/pedidos/{id}", (string id) => id).Produces(204);
            app.MapPut("/ja-declarado/{id}", (string id, [FromHeader(Name = "if-match")] string versao) => id + versao).Produces(204);
            app.MapPost("/pedidos", () => "criado").WithMetadata(new TEC.Cqrs.AspNetCore.Idempotency.IdempotentAttribute()).Produces(201).Produces(400);
            app.MapPost("/outros", () => "x").Produces(201);
            app.MapGet("/com-problema", () => "x").ProducesProblem(404);
            app.MapGet("/com-corpo", () => "x").Produces<string>(200).Produces<string>(404);
            app.MapTecOpenApi();
            await app.StartAsync();

            using var response = await app.GetTestClient().GetAsync("/openapi/v1.json");
            var text = await response.Content.ReadAsStringAsync();
            return (app, JsonDocument.Parse(text), text);
        }

        private static JsonElement Operacao(JsonDocument document, string path, string method) =>
            document.RootElement.GetProperty("paths").GetProperty(path).GetProperty(method);

        private static bool TemHeader(JsonElement operacao, string nome) =>
            operacao.TryGetProperty("parameters", out var parametros)
            && parametros.EnumerateArray().Any(p => p.GetProperty("in").GetString() == "header"
                && string.Equals(p.GetProperty("name").GetString(), nome, StringComparison.OrdinalIgnoreCase));

        [Test]
        public async Task Padroes_sao_neutros_sem_marca_keycloak_ou_tema_Mars()
        {
            var (app, document, text) = await GerarAsync();
            await using (app)
            using (document)
            {
                await Assert.That(text).DoesNotContain("Tudo em Código", StringComparison.OrdinalIgnoreCase);
                await Assert.That(text).DoesNotContain("Keycloak", StringComparison.OrdinalIgnoreCase);
                await Assert.That(text).DoesNotContain("Mars", StringComparison.OrdinalIgnoreCase);
                await Assert.That(string.IsNullOrWhiteSpace(document.RootElement.GetProperty("info").GetProperty("title").GetString())).IsFalse();
                await Assert.That(document.RootElement.GetProperty("info").TryGetProperty("description", out var d) && d.ValueKind == JsonValueKind.String && d.GetString()!.Length > 0).IsFalse();
            }
        }

        [Test]
        public async Task Interface_Scalar_padrao_nao_tem_marca_nem_tema_Mars()
        {
            var builder = WebApplication.CreateEmptyBuilder(new WebApplicationOptions { EnvironmentName = "Development" });
            builder.WebHost.UseTestServer();
            builder.Services.AddLogging();
            builder.Services.AddRouting();
            builder.Services.AddTecOpenApi();
            await using var app = builder.Build();
            app.UseRouting();
            app.MapTecScalar();
            await app.StartAsync();

            var html = await app.GetTestClient().GetStringAsync("/docs/v1");

            await Assert.That(html).DoesNotContain("Tudo em Código", StringComparison.OrdinalIgnoreCase);
            await Assert.That(html).DoesNotContain("mars", StringComparison.OrdinalIgnoreCase);
        }

        [Test]
        public async Task Titulo_padrao_vem_do_assembly_de_entrada_e_o_do_Scalar_segue_o_titulo()
        {
            var options = new TecOpenApiOptions();
            await Assert.That(options.Title).IsNotEmpty();
            await Assert.That(options.ScalarTitle).IsNull();
            await Assert.That(options.ScalarTheme).IsEqualTo(Scalar.AspNetCore.ScalarTheme.Default);
            await Assert.That(options.Description).IsNull();
        }

        [Test]
        public async Task Respostas_de_erro_sem_corpo_saem_como_problem_json_com_o_esquema_TecProblemDetails()
        {
            var (app, document, _) = await GerarAsync();
            await using (app)
            using (document)
            {
                var respostas = Operacao(document, "/pedidos", "post").GetProperty("responses");
                var erro400 = respostas.GetProperty("400").GetProperty("content").GetProperty("application/problem+json");
                await Assert.That(erro400.GetProperty("schema").GetProperty("$ref").GetString()).IsEqualTo("#/components/schemas/TecProblemDetails");
                // Sucesso não ganha corpo de erro
                await Assert.That(respostas.GetProperty("201").TryGetProperty("content", out _)).IsFalse();

                var schema = document.RootElement.GetProperty("components").GetProperty("schemas").GetProperty("TecProblemDetails");
                var propriedades = schema.GetProperty("properties");
                foreach (var nome in new[] { "type", "title", "status", "detail", "instance", "codigo", "erros", "traceId" })
                    await Assert.That(propriedades.TryGetProperty(nome, out _)).IsTrue();
                await Assert.That(propriedades.GetProperty("erros").GetProperty("items").GetProperty("properties").TryGetProperty("campo", out _)).IsTrue();
            }
        }

        [Test]
        public async Task Respostas_que_ja_tem_corpo_nao_sao_alteradas()
        {
            var (app, document, _) = await GerarAsync();
            await using (app)
            using (document)
            {
                var conteudo = Operacao(document, "/com-corpo", "get").GetProperty("responses").GetProperty("404").GetProperty("content");
                await Assert.That(conteudo.TryGetProperty("application/problem+json", out _)).IsFalse();

                var conteudoFramework = Operacao(document, "/com-problema", "get").GetProperty("responses").GetProperty("404").GetProperty("content");
                await Assert.That(conteudoFramework.TryGetProperty("application/problem+json", out var item)).IsTrue();
                await Assert.That(item.GetProperty("schema").GetProperty("$ref").GetString()).IsNotEqualTo("#/components/schemas/TecProblemDetails");
            }
        }

        [Test]
        public async Task DocumentProblemDetails_desligado_nao_adiciona_corpo_nem_esquema()
        {
            var (app, document, text) = await GerarAsync(o => o.DocumentProblemDetails = false);
            await using (app)
            using (document)
            {
                await Assert.That(text).DoesNotContain("TecProblemDetails");
                await Assert.That(Operacao(document, "/pedidos", "post").GetProperty("responses").GetProperty("400").TryGetProperty("content", out _)).IsFalse();
            }
        }

        [Test]
        [Arguments("put")]
        [Arguments("patch")]
        public async Task Escritas_PUT_e_PATCH_documentam_IfMatch_com_428_e_412_em_problem_json(string metodo)
        {
            var (app, document, _) = await GerarAsync();
            await using (app)
            using (document)
            {
                var operacao = Operacao(document, "/pedidos/{id}", metodo);
                var ifMatch = operacao.GetProperty("parameters").EnumerateArray().Single(p => p.GetProperty("name").GetString() == "If-Match");
                await Assert.That(ifMatch.GetProperty("in").GetString()).IsEqualTo("header");
                await Assert.That(ifMatch.GetProperty("required").GetBoolean()).IsTrue();

                var respostas = operacao.GetProperty("responses");
                foreach (var codigo in new[] { "428", "412" })
                {
                    await Assert.That(respostas.GetProperty(codigo).GetProperty("content").TryGetProperty("application/problem+json", out _)).IsTrue();
                }
                await Assert.That(respostas.TryGetProperty("409", out _)).IsFalse();
            }
        }

        [Test]
        public async Task IfMatch_so_em_PUT_e_PATCH_e_sem_duplicar_o_header_ja_declarado()
        {
            var (app, document, _) = await GerarAsync();
            await using (app)
            using (document)
            {
                await Assert.That(TemHeader(Operacao(document, "/pedidos/{id}", "get"), "If-Match")).IsFalse();
                await Assert.That(TemHeader(Operacao(document, "/pedidos", "post"), "If-Match")).IsFalse();

                var declarado = Operacao(document, "/ja-declarado/{id}", "put");
                var ifMatch = declarado.GetProperty("parameters").EnumerateArray()
                    .Count(p => p.GetProperty("in").GetString() == "header" && string.Equals(p.GetProperty("name").GetString(), "If-Match", StringComparison.OrdinalIgnoreCase));
                await Assert.That(ifMatch).IsEqualTo(1);
                await Assert.That(declarado.GetProperty("responses").TryGetProperty("428", out _)).IsFalse();
            }
        }

        [Test]
        public async Task DocumentIfMatch_desligado_nao_adiciona_header_nem_respostas()
        {
            var (app, document, _) = await GerarAsync(o => o.DocumentIfMatch = false);
            await using (app)
            using (document)
            {
                var operacao = Operacao(document, "/pedidos/{id}", "put");
                await Assert.That(TemHeader(operacao, "If-Match")).IsFalse();
                await Assert.That(operacao.GetProperty("responses").TryGetProperty("428", out _)).IsFalse();
            }
        }

        [Test]
        public async Task IdempotencyKey_so_no_POST_marcado_como_idempotente()
        {
            var (app, document, _) = await GerarAsync();
            await using (app)
            using (document)
            {
                var chave = Operacao(document, "/pedidos", "post").GetProperty("parameters").EnumerateArray().Single(p => p.GetProperty("name").GetString() == "Idempotency-Key");
                await Assert.That(chave.GetProperty("in").GetString()).IsEqualTo("header");
                await Assert.That(TemHeader(Operacao(document, "/outros", "post"), "Idempotency-Key")).IsFalse();
                await Assert.That(TemHeader(Operacao(document, "/pedidos/{id}", "put"), "Idempotency-Key")).IsFalse();
            }
        }

        [Test]
        public async Task IdempotencyKey_desligado_ou_sem_tipos_nao_documenta()
        {
            var (app, document, _) = await GerarAsync(o => o.DocumentIdempotencyKey = false);
            var (app2, document2, _) = await GerarAsync(o => o.IdempotencyMetadataTypeNames.Clear());
            await using (app)
            await using (app2)
            using (document)
            using (document2)
            {
                await Assert.That(TemHeader(Operacao(document, "/pedidos", "post"), "Idempotency-Key")).IsFalse();
                await Assert.That(TemHeader(Operacao(document2, "/pedidos", "post"), "Idempotency-Key")).IsFalse();
            }
        }

        [Test]
        public async Task ETag_e_opt_in_e_so_aparece_no_GET_por_id()
        {
            var (appPadrao, padrao, _) = await GerarAsync();
            var (app, document, _) = await GerarAsync(o => o.DocumentETagOnGetById = true);
            await using (appPadrao)
            await using (app)
            using (padrao)
            using (document)
            {
                await Assert.That(Operacao(padrao, "/pedidos/{id}", "get").GetProperty("responses").GetProperty("200").TryGetProperty("headers", out _)).IsFalse();

                var porId = Operacao(document, "/pedidos/{id}", "get").GetProperty("responses").GetProperty("200");
                await Assert.That(porId.GetProperty("headers").TryGetProperty("ETag", out _)).IsTrue();
                await Assert.That(Operacao(document, "/pedidos", "get").GetProperty("responses").GetProperty("200").TryGetProperty("headers", out _)).IsFalse();
            }
        }
    }
}
