using BancoAula.Api.Dtos;
using BancoAula.Api.Models;
using BancoAula.Api.Models.Entities; // NOVO: permite usar TipoConta no filtro.
using BancoAula.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace BancoAula.Api.Controllers;

[ApiController]
[Route("api/contas")]
public class ContasController(IContaService service) : ControllerBase
{
        // NOVO: PATCH /api/contas/{id}/encerrar
    [HttpPatch("{id:int}/encerrar")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Encerrar(int id)
    {
        var resultado = await service.EncerrarAsync(id);

        return resultado switch
        {
            ResultadoEncerramentoConta.Encerrada => NoContent(),

            ResultadoEncerramentoConta.NaoEncontrada => NotFound(),

            ResultadoEncerramentoConta.SaldoDiferenteDeZero => Problem(
                statusCode: StatusCodes.Status422UnprocessableEntity,
                detail: "O saldo da conta precisa ser zero para o encerramento."),

            ResultadoEncerramentoConta.EmprestimoAprovadoEmAberto => Problem(
                statusCode: StatusCodes.Status422UnprocessableEntity,
                detail: "A conta possui um empréstimo aprovado em aberto."),

            ResultadoEncerramentoConta.CartaoAtivoVinculado => Problem(
                statusCode: StatusCodes.Status422UnprocessableEntity,
                detail: "A conta possui um cartão ativo vinculado."),

            _ => throw new InvalidOperationException(
                $"Resultado inesperado ao encerrar a conta: {resultado}.")
        };
    }

        // NOVO: POST /api/contas/{id}/depositos
        // NOVO: POST /api/contas/{id}/saques
    [HttpPost("{id:int}/saques")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Sacar(
        int id,
        [FromBody] SaqueDto dados,
        [FromServices] IMovimentacaoService movimentacoes)
    {
        var resultado = await movimentacoes.SacarAsync(id, dados);

        return resultado switch
        {
            ResultadoSaque.Realizado => NoContent(),

            ResultadoSaque.ContaNaoEncontrada => NotFound(),

            ResultadoSaque.ContaInativa => Problem(
                statusCode: StatusCodes.Status422UnprocessableEntity,
                detail: "A conta está inativa e não permite saques."),

            ResultadoSaque.SaldoInsuficiente => Problem(
                statusCode: StatusCodes.Status422UnprocessableEntity,
                detail: "Saldo insuficiente."),

            _ => throw new InvalidOperationException(
                $"Resultado inesperado ao sacar: {resultado}.")
        };
    }

    
    
    [HttpPost("{id:int}/depositos")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Depositar(
        int id,
        [FromBody] DepositoDto dados,
        [FromServices] IMovimentacaoService movimentacoes)
    {
        var resultado = await movimentacoes.DepositarAsync(id, dados);

        return resultado switch
        {
            ResultadoDeposito.Realizado => NoContent(),

            ResultadoDeposito.ContaNaoEncontrada => NotFound(),

            ResultadoDeposito.ContaInativa => Problem(
                statusCode: StatusCodes.Status422UnprocessableEntity,
                detail: "A conta está inativa e não pode receber depósitos."),

            ResultadoDeposito.LimiteDeSaldoExcedido => Problem(
                statusCode: StatusCodes.Status422UnprocessableEntity,
                detail: "O depósito ultrapassa o saldo máximo permitido."),

            _ => throw new InvalidOperationException(
                $"Resultado inesperado ao depositar: {resultado}.")
        };
    }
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
        };
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType<ContaDetalheDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ContaDetalheDto>> BuscarPorId(int id)
    {
        var conta = await service.BuscarPorIdAsync(id);

        if (conta is null)
        {
            return NotFound();
        }

        return Ok(conta);
    }

    // NOVO: GET /api/contas aceita qualquer combinação dos quatro filtros.
    [HttpGet]
    [ProducesResponseType<List<ContaDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<List<ContaDto>>> Listar(
        [FromQuery] int? clienteId,
        [FromQuery] int? agenciaId,
        [FromQuery] TipoConta? tipo,
        [FromQuery] bool? ativa)
    {
        var contas = await service.ListarAsync(clienteId, agenciaId, tipo, ativa);
        return Ok(contas);
    } // Fim de Listar.
} // Fim de ContasController.