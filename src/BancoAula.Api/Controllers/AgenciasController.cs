using BancoAula.Api.Dtos;
using BancoAula.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace BancoAula.Api.Controllers;

[ApiController]
[Route("api/agencias")]
public class AgenciasController(IAgenciaService service) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<AgenciaDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<AgenciaDto>> Criar(CriarAgenciaDto dados)
    {
        var agencia = await service.CriarAsync(dados);

        return CreatedAtAction(nameof(BuscarPorId), new { id = agencia.Id }, agencia);
    }

    [HttpGet]
    [ProducesResponseType<List<AgenciaDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<AgenciaDto>>> Listar()
    {
        var agencias = await service.ListarAsync();

        return Ok(agencias);
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType<AgenciaDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AgenciaDto>> BuscarPorId(int id)
    {
        var agencia = await service.BuscarPorIdAsync(id);

        if (agencia is null)
        {
            return NotFound();
        }

        return Ok(agencia);
    }
}