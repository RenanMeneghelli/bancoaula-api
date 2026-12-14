using BancoAula.Api.Dtos;
using BancoAula.Api.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace BancoAula.Api.Controllers;

[ApiController]
[Route("api/cartoes")]
public class FaturasController(IFaturaService service)
    : ControllerBase
{
    // ==========================================
    // RF18 - CONSULTAR FATURA MENSAL
    // ==========================================

    [HttpGet("{id:int}/fatura")]
    [ProducesResponseType(typeof(FaturaCartaoDto),
        StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails),
        StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails),
        StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails),
        StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ConsultarFatura(
        [FromRoute] int id,
        [FromQuery] int mes,
        [FromQuery] int ano)
    {
        // Solicita ao Service a consulta da fatura.
        var resultado = await service.ConsultarAsync(
            id,
            mes,
            ano);

        // Retorna a resposta conforme o resultado.
        return resultado.Situacao switch
        {
            SituacaoConsultaFatura.Consultada
                when resultado.Fatura is not null =>
                Ok(resultado.Fatura),

            SituacaoConsultaFatura.CartaoNaoEncontrado =>
                Problem(
                    statusCode: StatusCodes.Status404NotFound,
                    detail: "Cartão não encontrado."),

            SituacaoConsultaFatura.PeriodoInvalido =>
                Problem(
                    statusCode: StatusCodes.Status400BadRequest,
                    detail: "Informe um mês entre 1 e 12 e um ano válido."),

            _ => Problem(
                statusCode: StatusCodes.Status500InternalServerError,
                detail: "Erro inesperado ao consultar a fatura.")
        };
    }

    // ==========================================
    // RF19 - PAGAR FATURA MENSAL
    // ==========================================

    [HttpPost("{id:int}/faturas/pagamento")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails),
        StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails),
        StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails),
        StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails),
        StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType(typeof(ProblemDetails),
        StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> PagarFatura(
        [FromRoute] int id,
        [FromBody] PagarFaturaDto pedido)
    {
        // Solicita ao Service o pagamento da fatura.
        var resultado = await service.PagarAsync(
            id,
            pedido);

        // Retorna a resposta conforme o resultado.
        return resultado switch
        {
            // Pagamento realizado com sucesso.
            SituacaoPagamentoFatura.Paga =>
                NoContent(),

            // Cartão inexistente.
            SituacaoPagamentoFatura.CartaoNaoEncontrado =>
                Problem(
                    statusCode: StatusCodes.Status404NotFound,
                    detail: "Cartão não encontrado."),

            // Conta bancária inexistente.
            SituacaoPagamentoFatura.ContaNaoEncontrada =>
                Problem(
                    statusCode: StatusCodes.Status404NotFound,
                    detail: "Conta bancária não encontrada."),

            // Conta bancária inativa.
            SituacaoPagamentoFatura.ContaInativa =>
                Problem(
                    statusCode: StatusCodes.Status422UnprocessableEntity,
                    detail: "A conta bancária está inativa."),

            // Período inválido.
            SituacaoPagamentoFatura.PeriodoInvalido =>
                Problem(
                    statusCode: StatusCodes.Status400BadRequest,
                    detail: "Informe um mês entre 1 e 12 e um ano válido."),

            // Fatura já paga ou sem compras pendentes.
            SituacaoPagamentoFatura.SemValorEmAberto =>
                Problem(
                    statusCode: StatusCodes.Status422UnprocessableEntity,
                    detail: "Não existe valor em aberto nesta fatura."),

            // Saldo insuficiente.
            SituacaoPagamentoFatura.SaldoInsuficiente =>
                Problem(
                    statusCode: StatusCodes.Status422UnprocessableEntity,
                    detail: "Saldo insuficiente para pagar a fatura."),

            // Inconsistência no limite do cartão.
            SituacaoPagamentoFatura.LimiteInconsistente =>
                Problem(
                    statusCode: StatusCodes.Status409Conflict,
                    detail: "Inconsistência no limite disponível do cartão."),

            // Erro inesperado.
            _ => Problem(
                statusCode: StatusCodes.Status500InternalServerError,
                detail: "Erro inesperado ao realizar o pagamento da fatura.")
        };
    }
}