using BancoAula.Api.Dtos;
using BancoAula.Api.Models;
using BancoAula.Api.Repositories;

namespace BancoAula.Api.Services;

public interface IMovimentacaoService
{
    Task<ResultadoDeposito> DepositarAsync(int contaId, DepositoDto dados);

    // NOVO: recebe o ID da conta e o valor do saque.
    Task<ResultadoSaque> SacarAsync(int contaId, SaqueDto dados);
}

public class MovimentacaoService(IMovimentacaoRepository repository)
    : IMovimentacaoService
{
    public Task<ResultadoDeposito> DepositarAsync(int contaId, DepositoDto dados)
    {
        return repository.DepositarAsync(contaId, dados.Valor);
    }

    // NOVO: encaminha o saque ao repositório.
    public Task<ResultadoSaque> SacarAsync(int contaId, SaqueDto dados)
    {
        return repository.SacarAsync(contaId, dados.Valor);
    }
}