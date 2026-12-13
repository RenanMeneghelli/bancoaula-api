using BancoAula.Api.Data;
using BancoAula.Api.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace BancoAula.Api.Repositories;

// Interface do repositório de faturas.
public interface IFaturaRepository
{
    // Verifica se o cartão existe.
    Task<bool> CartaoExisteAsync(int cartaoId);

    // Consulta as compras de determinado período.
    Task<List<CompraCartao>> ListarComprasDoPeriodoAsync(
        int cartaoId,
        DateTime inicio,
        DateTime fimExclusivo);
}

// Implementação do repositório de faturas.
public class FaturaRepository(BancoContext context)
    : IFaturaRepository
{
    // Verifica a existência do cartão no banco.
    public async Task<bool> CartaoExisteAsync(int cartaoId)
    {
        return await context.Set<Cartao>()
            .AnyAsync(cartao => cartao.Id == cartaoId);
    }

    // Busca as compras realizadas no período informado.
    public async Task<List<CompraCartao>> ListarComprasDoPeriodoAsync(
        int cartaoId,
        DateTime inicio,
        DateTime fimExclusivo)
    {
        return await context.Set<CompraCartao>()

            // Consulta somente para leitura.
            .AsNoTracking()

            // Filtra pelo cartão e pelo período.
            .Where(compra =>
                compra.CartaoId == cartaoId &&
                compra.DataCompra >= inicio &&
                compra.DataCompra < fimExclusivo)

            // Organiza as compras em ordem cronológica.
            .OrderBy(compra => compra.DataCompra)

            // Desempata compras realizadas no mesmo instante.
            .ThenBy(compra => compra.Id)

            // Executa a consulta no banco de dados.
            .ToListAsync();
    }
}