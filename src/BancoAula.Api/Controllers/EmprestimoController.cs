using BancoAula.Api.Dtos;
using BancoAula.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace BancoAula.Api.Controllers;

[ApiController]
[Route("api/emprestimos")]
public class EmprestimosController(IEmprestimoService service) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Solicitar([FromBody] SolicitarEmprestimoDto pedido)
    {
        var resultado = await service.SolicitarAsync(pedido);

        if (resultado.Analise == ResultadoAnaliseEmprestimo.ContaInvalida)
        {
            return Problem(
                detail: "A conta deve estar ativa e pertencer ao cliente informado.",
                statusCode: StatusCodes.Status422UnprocessableEntity);
        }

        if (resultado.EmprestimoId is not int id)
            throw new InvalidOperationException("O pedido ficou sem ID após a solicitação.");

        var resposta = new
        {
            id,
            status = resultado.Analise == ResultadoAnaliseEmprestimo.Aprovado
                ? "Aprovado"
                : "Recusado",
            motivoRecusa = resultado.MotivoRecusa
        };

        return Created($"/api/emprestimos/{id}", resposta);
    }
}