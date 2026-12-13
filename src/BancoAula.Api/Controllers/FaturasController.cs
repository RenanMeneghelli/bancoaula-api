using BancoAula.Api.Dtos;
using BancoAula.Api.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace BancoAula.Api.Controllers;

[ApiController]
[Route("api/cartoes")]
public class FaturasController(IFaturaService service)
    : ControllerBase
{
    // RF18 - Consultar a fatura mensal do cartão.
    [HttpGet("{id:int}/fatura")]
    [ProducesResponseType(typeof(FaturaCartaoDto),
        StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails),
        StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails),
        StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails),
        StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ConsultarFatura(
        [FromRoute] int id,
        [FromQuery] int mes,
        [FromQuery] int ano)
    {
        // Solicita ao Service a consulta da fatura.
        var resultado = await service.ConsultarAsync(
            id,
            mes,
            ano);

        // Retorna a resposta conforme o resultado.
        return resultado.Situacao switch
        {
            SituacaoConsultaFatura.Consultada
                when resultado.Fatura is not null =>
                Ok(resultado.Fatura),

            SituacaoConsultaFatura.CartaoNaoEncontrado =>
                Problem(
                    statusCode: StatusCodes.Status404NotFound,
                    detail: "Cartão não encontrado."),

            SituacaoConsultaFatura.PeriodoInvalido =>
                Problem(
                    statusCode: StatusCodes.Status400BadRequest,
                    detail: "Informe um mês entre 1 e 12 e um ano válido."),

            _ => Problem(
                statusCode: StatusCodes.Status500InternalServerError,
                detail: "Erro inesperado ao consultar a fatura.")
        };
    }
}