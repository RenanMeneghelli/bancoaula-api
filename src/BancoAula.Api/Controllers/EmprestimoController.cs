using BancoAula.Api.Dtos;
using BancoAula.Api.Services;
using BancoAula.Api.Models.Entities;
using Microsoft.AspNetCore.Mvc;
using BancoAula.Api.Models;

namespace BancoAula.Api.Controllers;

[ApiController]
[Route("api/emprestimos")]
public class EmprestimosController(IEmprestimoService service) : ControllerBase
{
    // RF12 - Solicitar empréstimo.
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Solicitar(
        [FromBody] SolicitarEmprestimoDto pedido)
    {
        var resultado = await service.SolicitarAsync(pedido);

        if (resultado.Analise == ResultadoAnaliseEmprestimo.ContaInvalida)
        {
            return Problem(
                detail: "A conta deve estar ativa e pertencer ao cliente informado.",
                statusCode: StatusCodes.Status422UnprocessableEntity);
        }

        if (resultado.EmprestimoId is not int id)
            throw new InvalidOperationException(
                "O pedido ficou sem ID após a solicitação.");

        var resposta = new
        {
            id,
            status = resultado.Analise == ResultadoAnaliseEmprestimo.Aprovado
                ? "Aprovado"
                : "Recusado",
            motivoRecusa = resultado.MotivoRecusa
        };

        return CreatedAtAction(nameof(BuscarPorId), new { id }, resposta);
    }

    // RF13 - Buscar empréstimo pelo ID.
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(EmprestimoDetalheDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EmprestimoDetalheDto>> BuscarPorId(int id)
    {
        var emprestimo = await service.BuscarPorIdAsync(id);

        if (emprestimo is null)
            return NotFound();

        return Ok(emprestimo);
    }

    // RF13 - Listar empréstimos com filtros.
    [HttpGet]
    [ProducesResponseType(typeof(List<EmprestimoResumoDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<List<EmprestimoResumoDto>>> Listar(
        [FromQuery] int? clienteId,
        [FromQuery] StatusEmprestimo? status)
    {
        var emprestimos = await service.ListarAsync(clienteId, status);

        return Ok(emprestimos);
    }

    // RF14 - Pagamento de parcela do empréstimo.
[HttpPost("{id:int}/parcelas/{numero:int}/pagamento")]
[ProducesResponseType(StatusCodes.Status204NoContent)]
[ProducesResponseType(StatusCodes.Status404NotFound)]
[ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
public async Task<IActionResult> PagarParcela(int id, int numero)
    {
    var resultado = await service.PagarParcelaAsync(id, numero);

    switch (resultado)
        {
        case ResultadoPagamentoParcela.Pago:
            return NoContent();

        case ResultadoPagamentoParcela.EmprestimoNaoEncontrado:
            return Problem(
                detail: "Empréstimo não encontrado.",
                statusCode: 404);

        case ResultadoPagamentoParcela.ParcelaNaoEncontrada:
            return Problem(
                detail: "Parcela não encontrada.",
                statusCode: 404);

        case ResultadoPagamentoParcela.EmprestimoNaoAprovado:
            return Problem(
                detail: "O empréstimo precisa estar aprovado e em aberto.",
                statusCode: 422);

        case ResultadoPagamentoParcela.ParcelaJaPaga:
            return Problem(
                detail: "Esta parcela já foi paga.",
                statusCode: 422);

        case ResultadoPagamentoParcela.ParcelaAnteriorPendente:
            return Problem(
                detail: "Existem parcelas anteriores pendentes.",
                statusCode: 422);

        case ResultadoPagamentoParcela.SaldoInsuficiente:
            return Problem(
                detail: "Saldo insuficiente para pagar a parcela.",
                statusCode: 422);

        case ResultadoPagamentoParcela.ContaInativa:
            return Problem(
                detail: "A conta vinculada está inativa ou indisponível.",
                statusCode: 422);

        default:
            throw new InvalidOperationException(
                "Resultado de pagamento desconhecido.");
        }
    }

}