using BancoAula.Api.Dtos;
using BancoAula.Api.Models.Entities;
using BancoAula.Api.Repositories;
using Microsoft.AspNetCore.Mvc;

namespace BancoAula.Api.Controllers;

[ApiController]
[Route("api/contas/{id:int}/extrato")]
public class ExtratoController(IExtratoRepository repository) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(ExtratoDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ExtratoDto>> Buscar(
        [FromRoute] int id,
        [FromQuery] DateTime? de,
        [FromQuery] DateTime? ate,
        [FromQuery] TipoTransacao? tipo)
    {
        if (de.HasValue && ate.HasValue && de.Value > ate.Value)
        {
            return Problem(
                detail: "A data inicial deve ser anterior ou igual à data final.",
                statusCode: StatusCodes.Status400BadRequest);
        }

        var extrato = await repository.BuscarAsync(id, de, ate, tipo);

        if (extrato is null)
            return NotFound();

        return Ok(extrato);
    }
}