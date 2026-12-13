using BancoAula.Api.Dtos;
using BancoAula.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace BancoAula.Api.Controllers;

[ApiController]
[Route("api/cartoes")]
public class CartoesController(ICartaoService service) : ControllerBase
{
    // RF17 - Registrar uma compra no cartão de crédito.
    [HttpPost("{id:int}/compras")]
    [ProducesResponseType(typeof(CompraRegistradaDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> RegistrarCompra(
        [FromRoute] int id,
        [FromBody] RegistrarCompraDto pedido)
    {
        var resultado = await service.RegistrarCompraAsync(id, pedido);

        return resultado.Situacao switch
        {
            SituacaoCompraCartao.Registrada when resultado.Compra is not null =>
                StatusCode(StatusCodes.Status201Created, resultado.Compra),

            SituacaoCompraCartao.DadosInvalidos =>
                Problem(
                    statusCode: StatusCodes.Status400BadRequest,
                    detail: "Dados da compra inválidos."),
            SituacaoCompraCartao.CartaoNaoEncontrado =>
                Problem(
                    statusCode: StatusCodes.Status404NotFound,
                    detail: "Cartão não encontrado."),

            SituacaoCompraCartao.CartaoInativo =>
                Problem(
                    statusCode: StatusCodes.Status422UnprocessableEntity,
                    detail: "O cartão não está ativo."),

            SituacaoCompraCartao.LimiteInsuficiente =>
                Problem(
                    statusCode: StatusCodes.Status422UnprocessableEntity,
                    detail: "Limite insuficiente para realizar a compra."),

            _ => Problem(
                statusCode: StatusCodes.Status500InternalServerError,
                detail: "Erro inesperado ao registrar a compra.")
        };
    }

    // RF16 - Emitir cartão de crédito.
    [HttpPost]
    [ProducesResponseType(typeof(CartaoDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Emitir(
        [FromBody] EmitirCartaoDto pedido)
    {

    var resultado = await service.EmitirAsync(pedido);

        switch (resultado.Situacao)
        {
            case SituacaoEmissaoCartao.Emitido:
                return StatusCode(
                    StatusCodes.Status201Created,
                    resultado.Cartao);

            case SituacaoEmissaoCartao.ContaNaoEncontrada:
                return Problem(
                    detail: "Conta não encontrada.",
                    statusCode: 404);

            case SituacaoEmissaoCartao.ContaInativa:
                return Problem(
                    detail: "A conta está inativa.",
                    statusCode: 422);

            case SituacaoEmissaoCartao.ContaNaoCorrente:
                return Problem(
                    detail: "A emissão exige uma conta corrente.",
                    statusCode: 422);

            case SituacaoEmissaoCartao.CartaoAtivoExistente:
                return Problem(
                    detail: "Esta conta já possui um cartão ativo.",
                    statusCode: 409);

            case SituacaoEmissaoCartao.LimiteInvalido:
                return Problem(
                    detail: "O limite deve estar entre R$ 500,00 e R$ 20.000,00, com até duas casas decimais.",
                    statusCode: 400);

            case SituacaoEmissaoCartao.NomeInvalido:
                return Problem(
                    detail: "O nome impresso é obrigatório.",
                    statusCode: 400);

            case SituacaoEmissaoCartao.ConflitoDeEmissao:
                return Problem(
                    detail: "Conflito durante a emissão do cartão.",
                    statusCode: 409);

            default:
                throw new InvalidOperationException(
                    "Resultado de emissão desconhecido.");
        }
    }
}