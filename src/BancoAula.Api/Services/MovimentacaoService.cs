using BancoAula.Api.Dtos;
using BancoAula.Api.Models;
using BancoAula.Api.Repositories;

namespace BancoAula.Api.Services;

public interface IMovimentacaoService
{
    Task<ResultadoDeposito> DepositarAsync(int contaId, DepositoDto dados);
}

public class MovimentacaoService(IMovimentacaoRepository repository)
    : IMovimentacaoService
{
    public Task<ResultadoDeposito> DepositarAsync(int contaId, DepositoDto dados)
    {
        return repository.DepositarAsync(contaId, dados.Valor);
    }
}