using BancoAula.Api.Dtos;
using BancoAula.Api.Models;
using BancoAula.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace BancoAula.Api.Controllers;

[ApiController]
[Route("api/contas")]
public class ContasController(IContaService service) : ControllerBase
{
    // NOVO: recebe o pedido de abertura de conta pelo POST /api/contas.
    [HttpPost]
    [ProducesResponseType<ContaDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ContaDto>> Criar(CriarContaDto dados)
    {
        var (resultado, conta) = await service.CriarAsync(dados);

        // Cada resultado do serviço vira uma resposta HTTP.
        return resultado switch
        {
            ResultadoCriacaoConta.Criada when conta is not null =>
                StatusCode(StatusCodes.Status201Created, conta),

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
        };
    } // Fim do método Criar.
} // Fim da classe ContasController.