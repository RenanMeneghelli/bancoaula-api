using BancoAula.Api.Data;
using BancoAula.Api.Models;
using BancoAula.Api.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace BancoAula.Api.Repositories;

public interface IMovimentacaoRepository
{
    Task<ResultadoDeposito> DepositarAsync(int contaId, decimal valor);

    // NOVO: permite solicitar um saque pelo ID da conta.
    Task<ResultadoSaque> SacarAsync(int contaId, decimal valor);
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

        var linhasAfetadas = await contaPorId
            .Where(conta => conta.Saldo <= SaldoMaximo - valor)
            .ExecuteUpdateAsync(colunas => colunas
                .SetProperty(conta => conta.Saldo, conta => conta.Saldo + valor));

        if (linhasAfetadas == 0)
        {
            return ResultadoDeposito.LimiteDeSaldoExcedido;
        }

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
    } // Fim de DepositarAsync.

    // NOVO: debita o saldo e registra o saque na mesma transação.
    public async Task<ResultadoSaque> SacarAsync(int contaId, decimal valor)
    {
        if (valor <= 0m || decimal.Round(valor, 2) != valor)
        {
            throw new ArgumentOutOfRangeException(
                nameof(valor), "O saque exige um valor positivo com até duas casas decimais.");
        }

        await using var transacaoBanco = await context.Database
            .BeginTransactionAsync(System.Data.IsolationLevel.Serializable);

        var contaPorId = context.Contas.Where(conta => conta.Id == contaId);
        var linhasAfetadas = 0;

        if (valor <= SaldoMaximo)
        {
            linhasAfetadas = await contaPorId
                .Where(conta => conta.Ativa && conta.Saldo >= valor)
                .ExecuteUpdateAsync(colunas => colunas
                    .SetProperty(conta => conta.Saldo, conta => conta.Saldo - valor));
        }

        if (linhasAfetadas == 0)
        {
            // Descobre por que o banco não efetuou o débito.
            var contaAtiva = await contaPorId
                .Select(conta => (bool?)conta.Ativa)
                .SingleOrDefaultAsync();

            return contaAtiva switch
            {
                null => ResultadoSaque.ContaNaoEncontrada,
                false => ResultadoSaque.ContaInativa,
                true => ResultadoSaque.SaldoInsuficiente
            };
        }

        context.Transacoes.Add(new Transacao
        {
            ContaId = contaId,
            Descricao = "Saque em conta",
            Tipo = TipoTransacao.Saque,
            Valor = valor,
            DataHora = DateTime.UtcNow
        });

        await context.SaveChangesAsync();
        await transacaoBanco.CommitAsync();

        return ResultadoSaque.Realizado;
    } // Fim de SacarAsync.
} // Fim de MovimentacaoRepository.