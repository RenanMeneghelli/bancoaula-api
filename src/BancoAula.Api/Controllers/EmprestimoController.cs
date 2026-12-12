using BancoAula.Api.Dtos;
using BancoAula.Api.Services;
using BancoAula.Api.Models.Entities;
using Microsoft.AspNetCore.Mvc;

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
}