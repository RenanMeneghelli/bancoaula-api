using BancoAula.Api.Dtos;
using BancoAula.Api.Models;
using BancoAula.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace BancoAula.Api.Controllers;

[ApiController]
[Route("api/contas")]
public class ContasController(IContaService service) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<ContaDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ContaDto>> Criar(CriarContaDto dados)
    {
        var (resultado, conta) = await service.CriarAsync(dados);

        return resultado switch
        {
            ResultadoCriacaoConta.Criada when conta is not null =>
                CreatedAtAction(nameof(BuscarPorId), new { id = conta.Id }, conta),

            ResultadoCriacaoConta.ClienteNaoEncontrado =>
                Problem(
                    statusCode: StatusCodes.Status404NotFound,
                    detail: "Cliente não encontrado."),

            ResultadoCriacaoConta.AgenciaNaoEncontrada =>
                Problem(
                    statusCode: StatusCodes.Status404NotFound,
                    detail: "Agência não encontrada."),

            ResultadoCriacaoConta.NumeroDuplicado =>
                Problem(
                    statusCode: StatusCodes.Status409Conflict,
                    detail: "Já existe uma conta com esse número."),

            _ => throw new InvalidOperationException(
                $"Resultado inesperado ao criar a conta: {resultado}.")
        }; // Fecha a expressão switch.
    } // Fecha o método Criar. A rota GET começa abaixo.

    [HttpGet("{id:int}")]
    [ProducesResponseType<ContaDetalheDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ContaDto>> BuscarPorId(int id)
    {
        var conta = await service.BuscarPorIdAsync(id);

        if (conta is null)
        {
            return NotFound();
        }

        return Ok(conta);
    } // Fecha BuscarPorId.
} 