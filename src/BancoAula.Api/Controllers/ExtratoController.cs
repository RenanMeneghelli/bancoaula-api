using BancoAula.Api.Dtos;
using BancoAula.Api.Models.Entities;
using BancoAula.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace BancoAula.Api.Controllers;

[ApiController]
[Route("api/contas/{id:int}/extrato")]
public class ExtratoController(
    IExtratoService service) : ControllerBase
{
    // RF10 - Consultar extrato bancário com filtros.
    [HttpGet]
    [ProducesResponseType(typeof(ExtratoDto),
        StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails),
        StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails),
        StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails),
        StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<ExtratoDto>> Buscar(
        [FromRoute] int id,
        [FromQuery] DateTime? de,
        [FromQuery] DateTime? ate,
        [FromQuery] TipoTransacao? tipo)
    {
        // Solicita a consulta ao Service.
        var resultado = await service.BuscarAsync(
            id,
            de,
            ate,
            tipo);

        // Retorna a resposta HTTP correspondente.
        return resultado.Situacao switch
        {
            SituacaoConsultaExtrato.Consultado
                when resultado.Extrato is not null =>
                Ok(resultado.Extrato),

            SituacaoConsultaExtrato.PeriodoInvalido =>
                Problem(
                    statusCode: StatusCodes.Status400BadRequest,
                    detail: "A data inicial deve ser anterior ou igual à data final."),

            SituacaoConsultaExtrato.ContaNaoEncontrada =>
                Problem(
                    statusCode: StatusCodes.Status404NotFound,
                    detail: "Conta não encontrada."),

            _ => throw new InvalidOperationException(
                "Resultado de consulta de extrato desconhecido.")
        };
    }
}