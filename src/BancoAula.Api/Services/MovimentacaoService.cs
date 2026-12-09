using BancoAula.Api.Dtos;
using BancoAula.Api.Models;
using BancoAula.Api.Repositories;

namespace BancoAula.Api.Services;

public interface IMovimentacaoService
{
    Task<ResultadoDeposito> DepositarAsync(int contaId, DepositoDto dados);
    Task<ResultadoSaque> SacarAsync(int contaId, SaqueDto dados);

    // NOVO: recebe as duas contas e o valor da transferência.
    Task<ResultadoTransferencia> TransferirAsync(TransferenciaDto dados);
}

public class MovimentacaoService(IMovimentacaoRepository repository)
    : IMovimentacaoService
{
    public Task<ResultadoDeposito> DepositarAsync(int contaId, DepositoDto dados)
    {
        return repository.DepositarAsync(contaId, dados.Valor);
    }

    public Task<ResultadoSaque> SacarAsync(int contaId, SaqueDto dados)
    {
        return repository.SacarAsync(contaId, dados.Valor);
    }

    // NOVO: chama o método que você acabou de compilar.
    public Task<ResultadoTransferencia> TransferirAsync(TransferenciaDto dados)
    {
        return repository.TransferirAsync(
            dados.ContaOrigemId,
            dados.ContaDestinoId,
            dados.Valor);
    }
}