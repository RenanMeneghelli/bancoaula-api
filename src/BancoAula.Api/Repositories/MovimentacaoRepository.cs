using BancoAula.Api.Data;
using BancoAula.Api.Models;
using BancoAula.Api.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace BancoAula.Api.Repositories;

public interface IMovimentacaoRepository
{
    Task<ResultadoDeposito> DepositarAsync(int contaId, decimal valor);
}

public class MovimentacaoRepository(BancoContext context) : IMovimentacaoRepository
{
    private const decimal SaldoMaximo = 9_999_999_999.99m;

    public async Task<ResultadoDeposito> DepositarAsync(int contaId, decimal valor)
    {
        await using var transacaoBanco = await context.Database
            .BeginTransactionAsync(System.Data.IsolationLevel.Serializable);

        var contaPorId = context.Contas.Where(conta => conta.Id == contaId);

        var contaAtiva = await contaPorId
            .Select(conta => (bool?)conta.Ativa)
            .SingleOrDefaultAsync();

        if (contaAtiva is null)
        {
            return ResultadoDeposito.ContaNaoEncontrada;
        }

        if (contaAtiva == false)
        {
            return ResultadoDeposito.ContaInativa;
        }

        if (valor > SaldoMaximo)
        {
            return ResultadoDeposito.LimiteDeSaldoExcedido;
        }

        // O banco soma o depósito ao saldo atual da conta.
        var linhasAfetadas = await contaPorId
            .Where(conta => conta.Saldo <= SaldoMaximo - valor)
            .ExecuteUpdateAsync(colunas => colunas
                .SetProperty(conta => conta.Saldo, conta => conta.Saldo + valor));

        if (linhasAfetadas == 0)
        {
            return ResultadoDeposito.LimiteDeSaldoExcedido;
        }

        // Registra a mesma quantia no histórico de movimentações.
        context.Transacoes.Add(new Transacao
        {
            ContaId = contaId,
            Descricao = "Depósito em conta",
            Tipo = TipoTransacao.Deposito,
            Valor = valor,
            DataHora = DateTime.UtcNow
        });

        await context.SaveChangesAsync();
        await transacaoBanco.CommitAsync();

        return ResultadoDeposito.Realizado;
    }
}