using Dapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MySqlConnector;
using OpenAI;
using OpenAI.Chat;
using System.ClientModel;
using System.Security.Claims;
using System.Text.Json;

namespace ChatAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AssistenteController : ControllerBase
{
    private readonly OpenAIClientOptions _geminiOptions;
    private readonly ApiKeyCredential _credential;
    private readonly string _connectionString;
    private readonly string _model;

    public AssistenteController(IConfiguration configuration)
    {
        var uriBuilder = new UriBuilder
        {
            Scheme = "https",
            Host = string.Concat("generativelanguage", ".", "googleapis", ".", "com"),
            Path = "v1beta/openai/"
        };

        _geminiOptions = new OpenAIClientOptions
        {
            Endpoint = uriBuilder.Uri
        };

        string apiKey = configuration["Gemini:ApiKey"]
            ?? throw new InvalidOperationException("Chave Gemini:ApiKey não configurada.");

        _credential = new ApiKeyCredential(apiKey);
        _model = configuration["Gemini:Model"] ?? "gemini-2.5-flash";

        _connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("ConnectionStrings:DefaultConnection não configurada.");
    }

    public record PerguntaAssistenteRequest(string Pergunta);
    public record RespostaAssistenteResponse(string Resposta);

    [HttpPost("perguntar")]
    [AllowAnonymous]
    public async Task<ActionResult<RespostaAssistenteResponse>> Perguntar([FromBody] PerguntaAssistenteRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Pergunta))
            return BadRequest(new RespostaAssistenteResponse("Informe uma pergunta."));

        try
        {
            var claimId = User.FindFirst("Identificacao")?.Value
                          ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (!int.TryParse(claimId, out int idIdentificacao))
                idIdentificacao = 1;

            var client = new ChatClient(_model, _credential, _geminiOptions);

            var mensagens = new List<ChatMessage>
            {
                new SystemChatMessage(
                    $"Você é o assistente financeiro e operacional de um aplicativo para motoristas e entregadores. " +
                    $"Data atual: {DateTime.Now:yyyy-MM-dd}. " +
                    $"Responda de forma direta, curta e prática em português do Brasil (pt-BR), formatando valores em R$. " +
                    $"Sempre use as ferramentas disponíveis para consultar dados reais antes de responder."),
                new UserChatMessage(req.Pergunta)
            };

            var options = new ChatCompletionOptions
            {
                Temperature = 0.2f
            };

            options.Tools.Add(ChatTool.CreateFunctionTool(
                functionName: "consultar_revisoes_pendentes",
                functionDescription: "Consulta manutenções preventivas e revisões pendentes por veículo.",
                functionParameters: BinaryData.FromString("""
                {
                    "type": "object",
                    "properties": {
                        "nomeVeiculo": {
                            "type": "string",
                            "description": "Filtro opcional pelo nome ou modelo do veículo."
                        }
                    }
                }
                """)
            ));

            options.Tools.Add(ChatTool.CreateFunctionTool(
                functionName: "consultar_lucro_liquido_periodo",
                functionDescription: "Calcula faturamento bruto, custos e lucro líquido do motorista em um período.",
                functionParameters: BinaryData.FromString("""
                {
                    "type": "object",
                    "properties": {
                        "dataInicio": { "type": "string", "description": "Data inicial (yyyy-MM-dd)" },
                        "dataFim": { "type": "string", "description": "Data final (yyyy-MM-dd)" }
                    },
                    "required": ["dataInicio", "dataFim"]
                }
                """)
            ));

            ChatCompletion completion = await client.CompleteChatAsync(mensagens, options);

            int maxIteracoes = 5;
            while (completion.FinishReason == ChatFinishReason.ToolCalls && maxIteracoes-- > 0)
            {
                mensagens.Add(new AssistantChatMessage(completion));

                foreach (ChatToolCall toolCall in completion.ToolCalls)
                {
                    string resultadoJson = await ExecutarFerramentaAsync(
                        toolCall.FunctionName,
                        toolCall.FunctionArguments.ToString(),
                        idIdentificacao);

                    mensagens.Add(new ToolChatMessage(toolCall.Id, resultadoJson));
                }

                completion = await client.CompleteChatAsync(mensagens, options);
            }

            string resposta = completion.Content.Count > 0
                ? completion.Content[0].Text
                : "Não foi possível gerar uma resposta no momento.";

            return Ok(new RespostaAssistenteResponse(resposta));
        }
        catch (ClientResultException ex) when (ex.Status == 429)
        {
            return StatusCode(StatusCodes.Status429TooManyRequests, new RespostaAssistenteResponse(
                "O assistente está com muitos acessos agora. Aguarde cerca de 1 minuto e tente novamente."
            ));
        }
        catch (ClientResultException ex)
        {
            string detalheGoogle = ex.GetRawResponse()?.Content?.ToString() ?? ex.Message;
            return StatusCode(ex.Status, new RespostaAssistenteResponse(
                $"Erro Gemini ({ex.Status}): {detalheGoogle}"
            ));
        }
        catch (Exception ex)
        {
            return StatusCode(StatusCodes.Status500InternalServerError, new RespostaAssistenteResponse(
                $"Falha interna: {ex.Message}"
            ));
        }
    }

    private async Task<string> ExecutarFerramentaAsync(string nomeFuncao, string argumentosJson, int idIdentificacao)
    {
        using var doc = JsonDocument.Parse(string.IsNullOrWhiteSpace(argumentosJson) ? "{}" : argumentosJson);
        var root = doc.RootElement;

        if (nomeFuncao == "consultar_revisoes_pendentes")
        {
            string? nomeVeiculo = root.TryGetProperty("nomeVeiculo", out var propVeiculo)
                ? propVeiculo.GetString()
                : null;

            return JsonSerializer.Serialize(await ConsultarRevisoesPendentesAsync(idIdentificacao, nomeVeiculo));
        }

        if (nomeFuncao == "consultar_lucro_liquido_periodo")
        {
            string dataInicio = root.TryGetProperty("dataInicio", out var propIni)
                ? propIni.GetString() ?? DateTime.Today.AddDays(-7).ToString("yyyy-MM-dd")
                : DateTime.Today.AddDays(-7).ToString("yyyy-MM-dd");

            string dataFim = root.TryGetProperty("dataFim", out var propFim)
                ? propFim.GetString() ?? DateTime.Today.ToString("yyyy-MM-dd")
                : DateTime.Today.ToString("yyyy-MM-dd");

            return JsonSerializer.Serialize(await ConsultarLucroLiquidoPeriodoAsync(idIdentificacao, dataInicio, dataFim));
        }

        return JsonSerializer.Serialize(new { erro = $"Ferramenta desconhecida: {nomeFuncao}" });
    }

    private async Task<object> ConsultarRevisoesPendentesAsync(int idIdentificacao, string? nomeVeiculo)
    {
        try
        {
            using var conn = new MySqlConnection(_connectionString);

            const string sql = """
                SELECT 
                    v.NomeExibicao AS Veiculo,
                    mr.Descricao AS ServicoRevisao,
                    mr.KmProximaRevisao,
                    mr.DataPrevista,
                    mr.ValorEstimado
                FROM ManutencaoRevisao mr
                INNER JOIN Veiculo v ON v.IdVeiculo = mr.Veiculo
                WHERE v.Identificacao = @IdIdentificacao
                  AND mr.Concluida = 0
                  AND (@NomeVeiculo IS NULL OR @NomeVeiculo = '' OR v.NomeExibicao LIKE CONCAT('%', @NomeVeiculo, '%'))
                ORDER BY mr.KmProximaRevisao ASC
                LIMIT 10;
                """;

            var lista = (await conn.QueryAsync(sql, new
            {
                IdIdentificacao = idIdentificacao,
                NomeVeiculo = nomeVeiculo?.Trim()
            })).ToList();

            return lista.Count == 0
                ? new { mensagem = "Nenhuma revisão pendente encontrada." }
                : lista;
        }
        catch (Exception ex)
        {
            return new { erro_banco = ex.Message };
        }
    }

    private async Task<object> ConsultarLucroLiquidoPeriodoAsync(int idIdentificacao, string dataInicio, string dataFim)
    {
        try
        {
            if (!DateTime.TryParse(dataInicio, out var dtIni)) dtIni = DateTime.Today.AddDays(-7);
            if (!DateTime.TryParse(dataFim, out var dtFim)) dtFim = DateTime.Today;

            using var conn = new MySqlConnection(_connectionString);

            const string sql = """
                SELECT 
                    COUNT(*) AS TotalDiasTrabalhados,
                    COALESCE(SUM(KMsRodadosNoDia), 0) AS TotalKmRodados,
                    COALESCE(SUM(ValorTotalGeral), 0) AS FaturamentoBruto,
                    COALESCE(SUM(CustoTotalCombustivel), 0) AS CustoCombustivel,
                    COALESCE(SUM(ValorDesgate), 0) AS CustoDesgaste,
                    COALESCE(SUM(ValorManutencaoPreventiva), 0) AS ProvisaoManutencao,
                    COALESCE(SUM(LucroRealTotal), 0) AS LucroRealLiquido
                FROM Movimentacao
                WHERE Identificacao = @IdIdentificacao
                  AND DATE(DataInicio) BETWEEN @DataInicio AND @DataFim;
                """;

            var resumo = await conn.QueryFirstOrDefaultAsync(sql, new
            {
                IdIdentificacao = idIdentificacao,
                DataInicio = dtIni.Date,
                DataFim = dtFim.Date
            });

            return resumo ?? new { mensagem = "Sem movimentações registradas no período." };
        }
        catch (Exception ex)
        {
            return new { erro_banco = ex.Message };
        }
    }
}
