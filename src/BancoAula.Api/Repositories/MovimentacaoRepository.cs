using BancoAula.Api.Data;
using BancoAula.Api.Models;
using BancoAula.Api.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace BancoAula.Api.Repositories;

public interface IMovimentacaoRepository
{
    Task<ResultadoDeposito> DepositarAsync(int contaId, decimal valor);
    Task<ResultadoSaque> SacarAsync(int contaId, decimal valor);
    Task<ResultadoTransferencia> TransferirAsync(
        int contaOrigemId, int contaDestinoId, decimal valor);
} // Aqui termina a interface.

public class MovimentacaoRepository(BancoContext context) : IMovimentacaoRepository
{ // Aqui começa a classe que contém os métodos.
    private const decimal SaldoMaximo = 9_999_999_999.99m;

        // NOVO: atualiza os dois saldos e grava os dois históricos juntos.
    public async Task<ResultadoTransferencia> TransferirAsync(
        int contaOrigemId, int contaDestinoId, decimal valor)
    {
        if (contaOrigemId == contaDestinoId)
        {
            throw new ArgumentException(
                "As contas de origem e destino devem ser diferentes.",
                nameof(contaDestinoId));
        }

        if (valor <= 0m || decimal.Round(valor, 2) != valor)
        {
            throw new ArgumentOutOfRangeException(
                nameof(valor),
                "A transferência exige um valor positivo com até duas casas decimais.");
        }

        await using var transacaoBanco = await context.Database.BeginTransactionAsync();

        // Reserva as contas para atualização, sempre do menor ID para o maior.
        var menorId = Math.Min(contaOrigemId, contaDestinoId);
        var maiorId = Math.Max(contaOrigemId, contaDestinoId);

        var primeiraConta = await BuscarContaParaAtualizarAsync(menorId);
        var segundaConta = await BuscarContaParaAtualizarAsync(maiorId);

        var origem = contaOrigemId == menorId ? primeiraConta : segundaConta;
        var destino = contaDestinoId == menorId ? primeiraConta : segundaConta;

        if (origem is null)
            return ResultadoTransferencia.ContaOrigemNaoEncontrada;

        if (destino is null)
            return ResultadoTransferencia.ContaDestinoNaoEncontrada;

        if (!origem.Ativa)
            return ResultadoTransferencia.ContaOrigemInativa;

        if (!destino.Ativa)
            return ResultadoTransferencia.ContaDestinoInativa;

        if (origem.Saldo < valor)
            return ResultadoTransferencia.SaldoInsuficiente;

        if (destino.Saldo > SaldoMaximo - valor)
            return ResultadoTransferencia.LimiteDeSaldoDestinoExcedido;

        await context.Contas
            .Where(conta => conta.Id == contaOrigemId)
            .ExecuteUpdateAsync(colunas => colunas
                .SetProperty(conta => conta.Saldo, conta => conta.Saldo - valor));

        await context.Contas
            .Where(conta => conta.Id == contaDestinoId)
            .ExecuteUpdateAsync(colunas => colunas
                .SetProperty(conta => conta.Saldo, conta => conta.Saldo + valor));

        var dataHora = DateTime.UtcNow;

        context.Transacoes.AddRange(
            new Transacao
            {
                ContaId = contaOrigemId,
                Descricao = $"Transferência enviada para a conta de ID {contaDestinoId}",
                Tipo = TipoTransacao.TransferenciaEnviada,
                Valor = valor,
                DataHora = dataHora
            },
            new Transacao
            {
                ContaId = contaDestinoId,
                Descricao = $"Transferência recebida da conta de ID {contaOrigemId}",
                Tipo = TipoTransacao.TransferenciaRecebida,
                Valor = valor,
                DataHora = dataHora
            });

        await context.SaveChangesAsync();
        await transacaoBanco.CommitAsync();

        return ResultadoTransferencia.Realizada;
    } // Fim de TransferirAsync.

    // O SQL Server mantém o bloqueio de atualização até o fim da transação.
    private Task<Conta?> BuscarContaParaAtualizarAsync(int contaId)
    {
        return context.Contas
            .FromSqlInterpolated(
                $"SELECT * FROM [Contas] WITH (UPDLOCK) WHERE [Id] = {contaId}")
            .AsNoTracking()
            .SingleOrDefaultAsync();
    }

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