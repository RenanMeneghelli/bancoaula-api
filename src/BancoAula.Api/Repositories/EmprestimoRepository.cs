using System.Data;
using BancoAula.Api.Data;
using BancoAula.Api.Dtos;
using BancoAula.Api.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace BancoAula.Api.Repositories;

public interface IEmprestimoRepository
{
    Task<bool> ContaAtivaDoClienteAsync(int contaId, int clienteId);
    Task<decimal> SomarSaldosAtivosAsync(int clienteId);
    Task<int> RegistrarRecusaAsync(SolicitarEmprestimoDto pedido, string motivo);
    Task<IDbContextTransaction> IniciarTransacaoAsync();

    Task<int> RegistrarAprovacaoAsync(
        SolicitarEmprestimoDto pedido,
        decimal taxaMensal,
        decimal valorParcela);
}

public class EmprestimoRepository(BancoContext context) : IEmprestimoRepository
{
    public Task<bool> ContaAtivaDoClienteAsync(int contaId, int clienteId)
    {
        return context.Contas.AnyAsync(conta =>
            conta.Id == contaId &&
            conta.ClienteId == clienteId &&
            conta.Ativa);
    }

    public Task<decimal> SomarSaldosAtivosAsync(int clienteId)
    {
        return context.Contas
            .Where(conta => conta.ClienteId == clienteId && conta.Ativa)
            .SumAsync(conta => conta.Saldo);
    }

    public Task<IDbContextTransaction> IniciarTransacaoAsync()
    {
        return context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
    }

    public async Task<int> RegistrarRecusaAsync(
        SolicitarEmprestimoDto pedido,
        string motivo)
    {
        var emprestimo = new Emprestimo
        {
            ClienteId = pedido.ClienteId,
            ContaId = pedido.ContaId,
            ValorSolicitado = pedido.ValorSolicitado,
            TaxaJurosMensal = 0.02m,
            QuantidadeParcelas = pedido.QuantidadeParcelas,
            Status = StatusEmprestimo.Recusado,
            MotivoRecusa = motivo,
            DataSolicitacao = DateTime.UtcNow
        };

        context.Set<Emprestimo>().Add(emprestimo);
        await context.SaveChangesAsync();

        return emprestimo.Id;
    }

    public async Task<int> RegistrarAprovacaoAsync(
        SolicitarEmprestimoDto pedido,
        decimal taxaMensal,
        decimal valorParcela)
    {
        var agora = DateTime.UtcNow;

        var emprestimo = new Emprestimo
        {
            ClienteId = pedido.ClienteId,
            ContaId = pedido.ContaId,
            ValorSolicitado = pedido.ValorSolicitado,
            TaxaJurosMensal = taxaMensal,
            QuantidadeParcelas = pedido.QuantidadeParcelas,
            Status = StatusEmprestimo.Aprovado,
            DataSolicitacao = agora
        };

        // Obtém o ID do empréstimo para vincular as parcelas.
        context.Set<Emprestimo>().Add(emprestimo);
        await context.SaveChangesAsync();

        var conta = await context.Contas.SingleAsync(c => c.Id == pedido.ContaId);
        conta.Saldo += pedido.ValorSolicitado;

        context.Transacoes.Add(new Transacao
        {
            ContaId = conta.Id,
            Tipo = TipoTransacao.Emprestimo,
            Valor = pedido.ValorSolicitado,
            DataHora = agora,
            Descricao = $"Crédito do empréstimo {emprestimo.Id}"
        });

        for (var numero = 1; numero <= pedido.QuantidadeParcelas; numero++)
        {
            context.Set<Parcela>().Add(new Parcela
            {
                EmprestimoId = emprestimo.Id,
                Numero = numero,
                Valor = valorParcela,
                DataVencimento = agora.Date.AddMonths(numero),
                Status = StatusParcela.Pendente
            });
        }

        await context.SaveChangesAsync();
        return emprestimo.Id;
    }
}