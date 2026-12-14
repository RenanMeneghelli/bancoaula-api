using BancoAula.Api.Data;
using BancoAula.Api.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace BancoAula.Api.Repositories;

// Interface do repositório de faturas.
public interface IFaturaRepository
{
    // RF18 - Verifica se o cartão existe.
    Task<bool> CartaoExisteAsync(int cartaoId);

    // RF18 - Consulta todas as compras do período.
    Task<List<CompraCartao>> ListarComprasDoPeriodoAsync(
        int cartaoId,
        DateTime inicio,
        DateTime fimExclusivo);

    // RF19 - Inicia uma transação no banco de dados.
    Task<IDbContextTransaction> IniciarTransacaoAsync();

    // RF19 - Busca o cartão para pagamento.
    Task<Cartao?> BuscarCartaoParaPagamentoAsync(
        int cartaoId);

    // RF19 - Busca a conta vinculada ao cartão.
    Task<Conta?> BuscarContaParaPagamentoAsync(
        int contaId);

    // RF19 - Busca somente as compras não pagas.
    Task<List<CompraCartao>> ListarComprasPendentesAsync(
        int cartaoId,
        DateTime inicio,
        DateTime fimExclusivo);

    // RF19 - Salva o pagamento e a movimentação bancária.
    Task SalvarPagamentoAsync(Transacao pagamento);
}

// Implementação do repositório de faturas.
public class FaturaRepository(BancoContext context)
    : IFaturaRepository
{
    // ==========================================
    // RF18 - CONSULTA DE FATURA
    // ==========================================

    // Verifica se o cartão existe.
    public async Task<bool> CartaoExisteAsync(int cartaoId)
    {
        return await context.Set<Cartao>()
            .AnyAsync(cartao => cartao.Id == cartaoId);
    }

    // Consulta todas as compras do período.
    public async Task<List<CompraCartao>>
        ListarComprasDoPeriodoAsync(
            int cartaoId,
            DateTime inicio,
            DateTime fimExclusivo)
    {
        return await context.Set<CompraCartao>()
            .AsNoTracking()
            .Where(compra =>
                compra.CartaoId == cartaoId &&
                compra.DataCompra >= inicio &&
                compra.DataCompra < fimExclusivo)
            .OrderBy(compra => compra.DataCompra)
            .ThenBy(compra => compra.Id)
            .ToListAsync();
    }

    // ==========================================
    // RF19 - PAGAMENTO DE FATURA
    // ==========================================

    // Inicia uma transação no banco de dados.
    public async Task<IDbContextTransaction>
        IniciarTransacaoAsync()
    {
        return await context.Database
            .BeginTransactionAsync();
    }

    // Busca o cartão com bloqueio para atualização.
    public async Task<Cartao?> BuscarCartaoParaPagamentoAsync(
        int cartaoId)
    {
        return await context.Set<Cartao>()
            .FromSqlInterpolated(
                $"SELECT * FROM [Cartoes] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {cartaoId}")
            .AsTracking()
            .SingleOrDefaultAsync();
    }

    // Busca a conta vinculada com bloqueio para atualização.
    public async Task<Conta?> BuscarContaParaPagamentoAsync(
        int contaId)
    {
        return await context.Set<Conta>()
            .FromSqlInterpolated(
                $"SELECT * FROM [Contas] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {contaId}")
            .AsTracking()
            .SingleOrDefaultAsync();
    }

    // Busca somente as compras que ainda não foram pagas.
    public async Task<List<CompraCartao>>
        ListarComprasPendentesAsync(
            int cartaoId,
            DateTime inicio,
            DateTime fimExclusivo)
    {
        return await context.Set<CompraCartao>()
            .AsTracking()
            .Where(compra =>
                compra.CartaoId == cartaoId &&
                compra.DataCompra >= inicio &&
                compra.DataCompra < fimExclusivo &&
                !compra.Paga)
            .OrderBy(compra => compra.DataCompra)
            .ThenBy(compra => compra.Id)
            .ToListAsync();
    }

    // Registra a movimentação financeira e salva
    // as alterações realizadas nas entidades.
    public async Task SalvarPagamentoAsync(
        Transacao pagamento)
    {
        context.Set<Transacao>().Add(pagamento);

        await context.SaveChangesAsync();
    }
}