using BancoAula.Api.Dtos;
using BancoAula.Api.Services;
using BancoAula.Api.Models.Entities;
using BancoAula.Api.Models;
using Microsoft.AspNetCore.Mvc;

namespace BancoAula.Api.Controllers;

[ApiController]
[Route("api/emprestimos")]
[ProducesResponseType(typeof(ProblemDetails),
    StatusCodes.Status500InternalServerError)]
public class EmprestimosController(
    IEmprestimoService service) : ControllerBase
{
    // RF12 - Solicitar empréstimo.
    [HttpPost]
    [ProducesResponseType(typeof(EmprestimoSolicitadoDto),
        StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails),
        StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails),
        StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<EmprestimoSolicitadoDto>> Solicitar(
        [FromBody] SolicitarEmprestimoDto pedido)
    {
        var resultado = await service.SolicitarAsync(pedido);

        if (resultado.Analise ==
            ResultadoAnaliseEmprestimo.ContaInvalida)
        {
            return Problem(
                detail: "A conta deve estar ativa e pertencer ao cliente informado.",
                statusCode: StatusCodes.Status422UnprocessableEntity);
        }

        if (resultado.EmprestimoId is not int id)
        {
            throw new InvalidOperationException(
                "O pedido ficou sem ID após a solicitação.");
        }

        // Prepara o DTO de resposta.
        var resposta = new EmprestimoSolicitadoDto(
            id,
            resultado.Analise ==
                ResultadoAnaliseEmprestimo.Aprovado
                    ? "Aprovado"
                    : "Recusado",
            resultado.MotivoRecusa
        );

        return CreatedAtAction(
            nameof(BuscarPorId),
            new { id },
            resposta);
    }

    // RF13 - Buscar empréstimo pelo ID.
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(EmprestimoDetalheDto),
        StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails),
        StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EmprestimoDetalheDto>> BuscarPorId(
        [FromRoute] int id)
    {
        var emprestimo = await service.BuscarPorIdAsync(id);

        if (emprestimo is null)
        {
            return Problem(
                detail: "Empréstimo não encontrado.",
                statusCode: StatusCodes.Status404NotFound);
        }

        return Ok(emprestimo);
    }

    // RF13 - Listar empréstimos com filtros.
    [HttpGet]
    [ProducesResponseType(typeof(List<EmprestimoResumoDto>),
        StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails),
        StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<List<EmprestimoResumoDto>>> Listar(
        [FromQuery] int? clienteId,
        [FromQuery] StatusEmprestimo? status)
    {
        var emprestimos = await service.ListarAsync(
            clienteId,
            status);

        return Ok(emprestimos);
    }

    // RF14 - Pagamento de parcela do empréstimo.
    [HttpPost("{id:int}/parcelas/{numero:int}/pagamento")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails),
        StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails),
        StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> PagarParcela(
        [FromRoute] int id,
        [FromRoute] int numero)
    {
        var resultado = await service.PagarParcelaAsync(
            id,
            numero);

        switch (resultado)
        {
            case ResultadoPagamentoParcela.Pago:
                return NoContent();

            case ResultadoPagamentoParcela.EmprestimoNaoEncontrado:
                return Problem(
                    detail: "Empréstimo não encontrado.",
                    statusCode: StatusCodes.Status404NotFound);

            case ResultadoPagamentoParcela.ParcelaNaoEncontrada:
                return Problem(
                    detail: "Parcela não encontrada.",
                    statusCode: StatusCodes.Status404NotFound);

            case ResultadoPagamentoParcela.EmprestimoNaoAprovado:
                return Problem(
                    detail: "O empréstimo precisa estar aprovado e em aberto.",
                    statusCode: StatusCodes.Status422UnprocessableEntity);

            case ResultadoPagamentoParcela.ParcelaJaPaga:
                return Problem(
                    detail: "Esta parcela já foi paga.",
                    statusCode: StatusCodes.Status422UnprocessableEntity);

            case ResultadoPagamentoParcela.ParcelaAnteriorPendente:
                return Problem(
                    detail: "Existem parcelas anteriores pendentes.",
                    statusCode: StatusCodes.Status422UnprocessableEntity);

            case ResultadoPagamentoParcela.SaldoInsuficiente:
                return Problem(
                    detail: "Saldo insuficiente para pagar a parcela.",
                    statusCode: StatusCodes.Status422UnprocessableEntity);

            case ResultadoPagamentoParcela.ContaInativa:
                return Problem(
                    detail: "A conta vinculada está inativa ou indisponível.",
                    statusCode: StatusCodes.Status422UnprocessableEntity);

            default:
                throw new InvalidOperationException(
                    "Resultado de pagamento desconhecido.");
        }
    }
}