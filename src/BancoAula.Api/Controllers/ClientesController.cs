using BancoAula.Api.Dtos;
using BancoAula.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace BancoAula.Api.Controllers;

[ApiController]
[Route("api/clientes")]
public class ClientesController(IClienteService service) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<ClienteDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ClienteDto>> Criar(SalvarClienteDto dados)
    {
        var cliente = await service.CriarAsync(dados);

        if (cliente is null)
        {
            return Problem(
                statusCode: StatusCodes.Status409Conflict,
                detail: "Já existe um cliente com esse CPF.");
        }

        return CreatedAtAction(nameof(BuscarPorId), new { id = cliente.Id }, cliente);
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType<ClienteDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ClienteDto>> BuscarPorId(int id)
    {
        var cliente = await service.BuscarPorIdAsync(id);

        if (cliente is null)
        {
            return NotFound();
        }

        return Ok(cliente);
    }

    [HttpGet]
    [ProducesResponseType<List<ClienteDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<ClienteDto>>> Listar()
    {
    var clientes = await service.ListarAsync();

    return Ok(clientes);
    }
}