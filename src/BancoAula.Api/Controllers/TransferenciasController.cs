using BancoAula.Api.Dtos;
using BancoAula.Api.Models;
using BancoAula.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace BancoAula.Api.Controllers;

[ApiController]
[Route("api/transferencias")]
public class TransferenciasController(IMovimentacaoService service) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Transferir(TransferenciaDto dados)
    {
        var resultado = await service.TransferirAsync(dados);

        return resultado switch
        {
            ResultadoTransferencia.Realizada => NoContent(),

            ResultadoTransferencia.ContaOrigemNaoEncontrada =>
                Problem(statusCode: StatusCodes.Status404NotFound,
                    detail: "Conta de origem não encontrada."),

            ResultadoTransferencia.ContaDestinoNaoEncontrada =>
                Problem(statusCode: StatusCodes.Status404NotFound,
                    detail: "Conta de destino não encontrada."),

            ResultadoTransferencia.ContaOrigemInativa =>
                Problem(statusCode: StatusCodes.Status422UnprocessableEntity,
                    detail: "A conta de origem está inativa."),

            ResultadoTransferencia.ContaDestinoInativa =>
                Problem(statusCode: StatusCodes.Status422UnprocessableEntity,
                    detail: "A conta de destino está inativa."),

            ResultadoTransferencia.SaldoInsuficiente =>
                Problem(statusCode: StatusCodes.Status422UnprocessableEntity,
                    detail: "Saldo insuficiente."),

            ResultadoTransferencia.LimiteDeSaldoDestinoExcedido =>
                Problem(statusCode: StatusCodes.Status422UnprocessableEntity,
                    detail: "A transferência ultrapassa o saldo máximo da conta de destino."),

            _ => throw new InvalidOperationException(
                $"Resultado inesperado ao transferir: {resultado}.")
        };
    }
}