using BancoAula.Api.Exceptions;

namespace BancoAula.Api.Middlewares;

public sealed class TratamentoErrosMiddleware(
    RequestDelegate proximo,
    ILogger<TratamentoErrosMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext contexto)
    {
        try
        {
            // Continua o processamento da requisição.
            await proximo(contexto);
        }
        catch (OperationCanceledException)
            when (contexto.RequestAborted.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception erro)
            when (!contexto.Response.HasStarted)
        {
            var (status, detalhe) = erro switch
            {
                CartaoNaoEncontradoException =>
                    (404, "Cartão não encontrado."),

                CartaoInativoException =>
                    (422, "O cartão não está ativo."),

                LimiteInsuficienteException =>
                    (422, "Limite insuficiente para realizar a compra."),

                _ =>
                    (500, "Ocorreu um erro interno ao processar a solicitação.")
            };

            // Registra o erro no servidor.
            if (status == 500)
            {
                logger.LogError(
                    erro,
                    "Erro interno. TraceId {TraceId}",
                    contexto.TraceIdentifier);
            }
            else
            {
                logger.LogInformation(
                    "Exceção de negócio {Tipo}. HTTP {Status}.",
                    erro.GetType().Name,
                    status);
            }

            // Limpa a resposta antes de devolver o erro.
            contexto.Response.Clear();

            // Retorna uma resposta JSON padronizada.
            await Results.Problem(
                statusCode: status,
                detail: detalhe,
                extensions: new Dictionary<string, object?>
                {
                    ["traceId"] = contexto.TraceIdentifier
                }
            ).ExecuteAsync(contexto);
        }
    }
}