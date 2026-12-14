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

     // NOVO: consultar empréstimo pelo ID.
    Task<EmprestimoDetalheDto?> BuscarPorIdAsync(int id);  
    Task<List<EmprestimoResumoDto>> ListarAsync(
    int? clienteId,
    StatusEmprestimo? status); 

    // RF14 - Consultas e gravação do pagamento.
Task<Emprestimo?> BuscarParaPagamentoAsync(int id);

Task<List<Parcela>> BuscarParcelasAsync(int emprestimoId);

Task<Conta?> BuscarContaParaPagamentoAsync(int contaId);

Task RegistrarPagamentoAsync(Transacao transacao);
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

    // NOVO: buscar empréstimo e suas parcelas.
public async Task<EmprestimoDetalheDto?> BuscarPorIdAsync(int id)
    {
    // Busca o empréstimo no banco.
    var emprestimo = await context.Set<Emprestimo>()
        .AsNoTracking()
        .SingleOrDefaultAsync(e => e.Id == id);

    // Verifica se o empréstimo existe.
    if (emprestimo is null)
        return null;

    // Busca as parcelas em ordem numérica.
    var parcelas = await context.Set<Parcela>()
        .AsNoTracking()
        .Where(p => p.EmprestimoId == id)
        .OrderBy(p => p.Numero)
        .Select(p => new ParcelaDto(
            p.Numero,
            p.Valor,
            p.DataVencimento,
            p.Status,
            p.DataPagamento
        ))
        .ToListAsync();

    // Soma o valor de todas as parcelas.
    var valorTotal = parcelas.Sum(p => p.Valor);

    // Monta a resposta completa.
    return new EmprestimoDetalheDto(
        emprestimo.Id,
        emprestimo.ClienteId,
        emprestimo.ContaId,
        emprestimo.ValorSolicitado,
        emprestimo.TaxaJurosMensal,
        emprestimo.QuantidadeParcelas,
        emprestimo.Status,
        emprestimo.MotivoRecusa,
        emprestimo.DataSolicitacao,
        valorTotal,
        parcelas
    );
    }
        // Lista empréstimos com filtros opcionais.
    public async Task<List<EmprestimoResumoDto>> ListarAsync(
        int? clienteId,
        StatusEmprestimo? status)
    {
        var consulta = context.Set<Emprestimo>()
        .AsNoTracking();

    // Filtra pelo cliente.
     if (clienteId.HasValue)
        consulta = consulta.Where(
            e => e.ClienteId == clienteId.Value);

    // Filtra pela situação do empréstimo.
        if (status.HasValue)
        consulta = consulta.Where(
            e => e.Status == status.Value);

    // Retorna os empréstimos mais recentes primeiro.
    return await consulta
        .OrderByDescending(e => e.DataSolicitacao)
        .ThenByDescending(e => e.Id)
        .Select(e => new EmprestimoResumoDto(
            e.Id,
            e.ClienteId,
            e.ContaId,
            e.ValorSolicitado,
            e.QuantidadeParcelas,
            e.Status,
            e.MotivoRecusa,
            e.DataSolicitacao
        ))
        .ToListAsync();
        }

        // RF14 - Buscar empréstimo para pagamento.
    public Task<Emprestimo?> BuscarParaPagamentoAsync(int id)
    {
    return context.Set<Emprestimo>()
        .SingleOrDefaultAsync(e => e.Id == id);
    }   

    // RF14 - Buscar todas as parcelas do empréstimo.
    public Task<List<Parcela>> BuscarParcelasAsync(int emprestimoId)
    {
        return context.Set<Parcela>()
        .Where(p => p.EmprestimoId == emprestimoId)
        .OrderBy(p => p.Numero)
        .ToListAsync();
    }

        // RF14 - Buscar a conta que será debitada.
    public Task<Conta?> BuscarContaParaPagamentoAsync(int contaId)
    {
        return context.Contas
        .SingleOrDefaultAsync(c => c.Id == contaId);
    }

// RF14 - Registrar a transação e salvar as alterações.
    public async Task RegistrarPagamentoAsync(Transacao transacao)
        {
            context.Transacoes.Add(transacao);

            await context.SaveChangesAsync();
        }
    
        

}