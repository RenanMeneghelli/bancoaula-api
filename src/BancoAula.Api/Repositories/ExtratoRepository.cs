using BancoAula.Api.Data;
using BancoAula.Api.Dtos;
using BancoAula.Api.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace BancoAula.Api.Repositories;

public interface IExtratoRepository
{
    Task<ExtratoDto?> BuscarAsync(
        int contaId,
        DateTime? de,
        DateTime? ate,
        TipoTransacao? tipo);
}

public class ExtratoRepository(BancoContext context) : IExtratoRepository
{
    public async Task<ExtratoDto?> BuscarAsync(
        int contaId,
        DateTime? de,
        DateTime? ate,
        TipoTransacao? tipo)
    {
        // Começa pelas movimentações da conta escolhida.
        var movimentacoes = context.Transacoes
            .Where(t => t.ContaId == contaId);

        // Cada filtro só é aplicado quando recebe um valor.
        if (de.HasValue)
            movimentacoes = movimentacoes.Where(t => t.DataHora >= de.Value);

        if (ate.HasValue)
            movimentacoes = movimentacoes.Where(t => t.DataHora <= ate.Value);

        if (tipo.HasValue)
            movimentacoes = movimentacoes.Where(t => t.Tipo == tipo.Value);

        // Consulta o saldo atual e monta a lista da mais recente para a mais antiga.
        return await context.Contas
            .Where(c => c.Id == contaId)
            .Select(c => new ExtratoDto(
                c.Id,
                c.Saldo,
                movimentacoes
                    .Where(t => t.ContaId == c.Id)
                    .OrderByDescending(t => t.DataHora)
                    .ThenByDescending(t => t.Id)
                    .Select(t => new MovimentacaoExtratoDto(
                        t.Id,
                        t.DataHora,
                        t.Tipo,
                        t.Valor,
                        t.Descricao))
                    .ToList()))
            .SingleOrDefaultAsync();
    }
}
