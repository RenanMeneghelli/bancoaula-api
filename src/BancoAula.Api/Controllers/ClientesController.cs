using BancoAula.Api.Dtos;
using BancoAula.Api.Models;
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

    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Atualizar(int id, SalvarClienteDto dados)
    {
        var resultado = await service.AtualizarAsync(id, dados);

        if (resultado == ResultadoAtualizacaoCliente.CpfDuplicado)
        {
            return Problem(
                statusCode: StatusCodes.Status409Conflict,
                detail: "Já existe outro cliente com esse CPF.");
        }

        return resultado == ResultadoAtualizacaoCliente.Atualizado
            ? NoContent()
            : NotFound();
    }

    // NOVO: DELETE /api/clientes/{id}
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Excluir(int id)
    {
        var resultado = await service.ExcluirAsync(id);

        return resultado switch
        {
            ResultadoExclusaoCliente.Excluido => NoContent(),
            ResultadoExclusaoCliente.NaoEncontrado => NotFound(),
            ResultadoExclusaoCliente.PossuiVinculos => Problem(
                statusCode: StatusCodes.Status409Conflict,
                detail: "O cliente possui vínculos que impedem a exclusão."),
            _ => throw new InvalidOperationException(
                $"Resultado de exclusão inesperado: {resultado}.")
        };
    } // Fim do método Excluir.
} // Fim da classe ClientesController.